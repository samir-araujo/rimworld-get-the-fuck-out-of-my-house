param(
    [switch]$SkipDeploy
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$csc = 'C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe'
$rimworldDir = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$workshopHarmony17 = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll'
$nuget = Join-Path $env:USERPROFILE '.nuget\packages'
$deployDir = Join-Path $rimworldDir 'Mods\get-the-fuck-out-of-my-house'

if (-not (Test-Path $csc)) {
    throw "Roslyn csc.exe not found at $csc"
}

$sources = Get-ChildItem -Path $PSScriptRoot -Recurse -Filter '*.cs' |
    Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' } |
    ForEach-Object { $_.FullName }

function Build-Version {
    param(
        [string]$Version,
        [string[]]$RefDlls,
        [string]$OutDll
    )

    $outDir = Split-Path -Parent $OutDll
    if (-not (Test-Path $outDir)) {
        New-Item -ItemType Directory -Path $outDir -Force | Out-Null
    }

    $rspPath = Join-Path $env:TEMP "gtfo_build_$Version.rsp"
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('/nologo')
    $lines.Add('/target:library')
    $lines.Add('/optimize+')
    $lines.Add('/langversion:latest')
    $lines.Add('/nostdlib+')
    $lines.Add("/out:`"$OutDll`"")

    foreach ($dll in ($RefDlls | Select-Object -Unique)) {
        $lines.Add("/r:`"$dll`"")
    }
    foreach ($src in $sources) {
        $lines.Add("`"$src`"")
    }

    Set-Content -Path $rspPath -Value $lines -Encoding UTF8
    Write-Host "Building RimWorld $Version -> $OutDll ..."
    & $csc /noconfig "@$rspPath"
    $code = $LASTEXITCODE
    Remove-Item $rspPath -ErrorAction SilentlyContinue
    if ($code -ne 0) {
        throw "Compilation failed for RimWorld $Version (exit code $code)"
    }
    Write-Host "Built RimWorld $Version successfully."
}

# --- Build 1.6 (net472 + krafs.rimworld.ref 1.6.4633 + Lib.Harmony 2.4.3) ---
$net472Dir = Join-Path $nuget 'microsoft.netframework.referenceassemblies.net472\1.0.3\build\.NETFramework\v4.7.2'
$rw16Dir = Join-Path $nuget 'krafs.rimworld.ref\1.6.4633\ref\net472'
$harmony16 = Join-Path $nuget 'lib.harmony\2.4.3\lib\net472\0Harmony.dll'

$refs16 = @(
    (Join-Path $net472Dir 'mscorlib.dll'),
    (Join-Path $net472Dir 'System.dll'),
    (Join-Path $net472Dir 'System.Core.dll'),
    (Join-Path $net472Dir 'System.Xml.dll'),
    (Join-Path $net472Dir 'System.Xml.Linq.dll'),
    (Join-Path $net472Dir 'Facades\netstandard.dll'),
    $harmony16
) + (Get-ChildItem -Path $rw16Dir -Filter '*.dll' | ForEach-Object { $_.FullName })

Build-Version -Version '1.6' -RefDlls $refs16 -OutDll (Join-Path $root '1.6\Assemblies\GetTheFuckOutOfMyHouse.dll')

# --- Build 1.7 (RimWorld 1.7 live .NET 10 runtime + Assembly-CSharp + UnityStubs + Harmony 1.7) ---
$refs17 = @(
    (Join-Path $rimworldDir 'System.Private.CoreLib.dll'),
    (Join-Path $rimworldDir 'System.Runtime.dll'),
    (Join-Path $rimworldDir 'System.Collections.dll'),
    (Join-Path $rimworldDir 'System.Linq.dll'),
    (Join-Path $rimworldDir 'System.Console.dll'),
    (Join-Path $rimworldDir 'netstandard.dll'),
    (Join-Path $rimworldDir 'Assembly-CSharp.dll'),
    (Join-Path $rimworldDir 'UnityStubs.dll'),
    $workshopHarmony17
)

Build-Version -Version '1.7' -RefDlls $refs17 -OutDll (Join-Path $root '1.7\Assemblies\GetTheFuckOutOfMyHouse.dll')

if (-not $SkipDeploy) {
    Write-Host "Deploying clean mod to $deployDir ..."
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
    Write-Host "Clean mod deployed to $deployDir."
}
