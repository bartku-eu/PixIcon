[CmdletBinding()]
param(
    [string]$Phase = 'RC',
    [string]$Configuration = 'Release',
    [string]$BuildId = '',
    [switch]$SelfContained
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Push-Location $root
$resolvedId = $null
$resultRecorded = $false
$output = $null
$outputCreatedByThisRun = $false

function Resolve-Python {
    $candidate = if ($env:OS -eq 'Windows_NT') { 'python' } else { 'python3' }
    if (Get-Command $candidate -ErrorAction SilentlyContinue) { return $candidate }
    $alternative = if ($candidate -eq 'python') { 'python3' } else { 'python' }
    if (Get-Command $alternative -ErrorAction SilentlyContinue) { return $alternative }
    throw 'Python 3 is required to allocate and record Build IDs.'
}

function Update-BuildStateResult([string]$python, [string]$result, [string]$id) {
    $code = @'
import json, os, sys, tempfile
path = "build-state.json"
if not os.path.exists(path):
    sys.exit(2)
with open(path, "r", encoding="utf-8") as f:
    data = json.load(f)
if data.get("buildId") != sys.argv[2]:
    sys.exit(0)
data["lastResult"] = sys.argv[1]
fd, tmp = tempfile.mkstemp(prefix=".build-state-", dir=".")
try:
    with os.fdopen(fd, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2, ensure_ascii=False)
        f.write("\n")
        f.flush()
        os.fsync(f.fileno())
    os.replace(tmp, path)
finally:
    if os.path.exists(tmp):
        os.unlink(tmp)
'@
    & $python -c $code $result $id
    if ($LASTEXITCODE -ne 0) { Write-Warning 'Could not record build result in build-state.json.' }
}

function Write-BuildLog([string]$result, [string]$artifactPath = '') {
    $artifacts = Join-Path $root 'artifacts'
    New-Item -ItemType Directory -Path $artifacts -Force | Out-Null
    $line = '{0} buildId={1} phase={2} result={3} path={4}' -f (Get-Date).ToString('s'), $resolvedId, $Phase, $result, $artifactPath
    Add-Content -Path (Join-Path $artifacts 'build-log.txt') -Value $line -Encoding utf8
}

try {
    $python = Resolve-Python
    if ([string]::IsNullOrWhiteSpace($BuildId)) {
        $output = & $python (Join-Path $PSScriptRoot 'allocate_build_id.py') --phase $Phase
        if ($LASTEXITCODE -ne 0) { throw 'Could not allocate Build ID (build-state.json).' }
        $resolvedId = ($output | Out-String).Trim()
    } else {
        $resolvedId = $BuildId.Trim()
    }
    if ($resolvedId -notmatch '^\d{9}$') { throw "Invalid Build ID: $resolvedId" }

    $suffix = if ($SelfContained) { '-self-contained' } else { '' }
    $output = Join-Path $root "artifacts/Pixicon-$Phase-${resolvedId}${suffix}"
    if (Test-Path -LiteralPath $output) {
        throw "Artifact already exists and must not be overwritten: $output"
    }
    $outputCreatedByThisRun = $true

    $deploymentMode = if ($SelfContained) { 'true' } else { 'false' }
    Write-Host "Publishing $Phase Build $resolvedId ($(if ($SelfContained) { 'self-contained' } else { 'framework-dependent' })) to $output"
    & dotnet publish (Join-Path $root 'src/Pixicon.Desktop/Pixicon.Desktop.csproj') -c $Configuration -r win-x64 --self-contained $deploymentMode -p:ApplicationIcon=pixicon.ico "/p:BuildId=$resolvedId" "/p:Phase=$Phase" -o $output
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

    Get-ChildItem -LiteralPath $output -Filter '*.pdb' -File -Recurse | Remove-Item -Force
    foreach ($required in @('Pixicon.Desktop.exe', 'Pixicon.Desktop.dll', 'Pixicon.Desktop.deps.json', 'Pixicon.Desktop.runtimeconfig.json', 'lang/en-US.json', 'lang/pl-PL.json')) {
        if (-not (Test-Path -LiteralPath (Join-Path $output $required) -PathType Leaf)) {
            throw "Missing required file in artifact: $required"
        }
    }
    if (Test-Path -LiteralPath (Join-Path $output 'App')) {
        throw 'The package must not contain an extra App folder.'
    }

    Update-BuildStateResult $python 'success' $resolvedId
    $resultRecorded = $true
    Write-BuildLog 'success' $output
    Write-Host "Published artifact: $output"

    try {
        & $python (Join-Path $PSScriptRoot 'rotate_artifacts.py') --root $root --keep 3 --protect $resolvedId
        if ($LASTEXITCODE -ne 0) {
            Write-Warning 'Artifact rotation failed; keeping published artifacts intact.'
        }
    } catch {
        Write-Warning "Artifact rotation failed: $($_.Exception.Message)"
    }
} catch {
    if ($outputCreatedByThisRun -and $null -ne $output -and (Test-Path -LiteralPath $output)) {
        Remove-Item -LiteralPath $output -Recurse -Force
    }
    if (-not $resultRecorded -and -not [string]::IsNullOrWhiteSpace($resolvedId)) {
        Update-BuildStateResult $python 'failed' $resolvedId
        Write-BuildLog 'failed' ($output ?? '')
    }
    throw
} finally {
    Pop-Location
}
