param([Parameter(Mandatory=$true)][string]$Path)
$bytes = [System.IO.File]::ReadAllBytes($Path)
$count = [BitConverter]::ToUInt16($bytes, 4)
Write-Host "$Path : $count entries"
for ($i = 0; $i -lt $count; $i++) {
    $at = 6 + $i * 16
    $w = $bytes[$at]; if ($w -eq 0) { $w = 256 }
    $h = $bytes[$at + 1]; if ($h -eq 0) { $h = 256 }
    $len = [BitConverter]::ToUInt32($bytes, $at + 8)
    Write-Host "  $w x $h  ($len bytes)"
}
