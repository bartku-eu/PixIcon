[CmdletBinding()]
param(
    [string]$Phase = 'RC',
    [string]$Configuration = 'Release',
    [string]$BuildId = ''
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Push-Location $root
$resolvedId = $null
$resultRecorded = $false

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

    Write-Host "Build ID: $resolvedId (phase $Phase)"
    & dotnet build (Join-Path $root 'Pixicon.sln') -c $Configuration "/p:BuildId=$resolvedId" "/p:Phase=$Phase"
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

    Update-BuildStateResult $python 'success' $resolvedId
    $resultRecorded = $true
    Write-BuildLog 'success'
    Write-Host "Build succeeded: $Phase Build $resolvedId"
} catch {
    if (-not $resultRecorded -and -not [string]::IsNullOrWhiteSpace($resolvedId)) {
        Update-BuildStateResult $python 'failed' $resolvedId
        Write-BuildLog 'failed'
    }
    throw
} finally {
    Pop-Location
}
