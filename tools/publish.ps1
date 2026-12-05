$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$csproj = "$root/src/Pixicon.Desktop/Pixicon.Desktop.csproj"
[xml]$xml = Get-Content $csproj
$version = $xml.Project.PropertyGroup.Version
$output = "$root/Releases/Pixicon-$version"
if (Test-Path $output) { Remove-Item $output -Recurse -Force }
dotnet publish $csproj -c Release -r win-x64 --self-contained false -p:ApplicationIcon=pixicon.ico -o $output
Remove-Item "$output/*.pdb" -ErrorAction SilentlyContinue
Write-Host "Published to $output"
