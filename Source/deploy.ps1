$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$deployDir = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\get-the-fuck-out-of-my-house'

if (Test-Path $deployDir) {
    Remove-Item -Path $deployDir -Recurse -Force
}
New-Item -ItemType Directory -Path $deployDir -Force | Out-Null

$itemsToCopy = @('About', 'Common', '1.6', '1.7', 'LoadFolders.xml', 'LICENSE', 'README.md')
foreach ($item in $itemsToCopy) {
    $srcPath = Join-Path $root $item
    if (Test-Path $srcPath) {
        Copy-Item -Path $srcPath -Destination (Join-Path $deployDir $item) -Recurse -Force
    }
}

Write-Host "Clean mod deployed to $deployDir"
Get-ChildItem -Path $deployDir | ForEach-Object { Write-Host "  - $($_.Name)" }
