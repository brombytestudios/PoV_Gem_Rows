<#
.SYNOPSIS
Baut "PoV Gem Rows" fuer Path of Valheiman 7.2.1 aus src-2.1.3\ nach dist-2.1.3\ und prueft es auf Wunsch offline.

.DESCRIPTION
Kopie von Build-PoVGemRows-2.1.2.ps1 (07.12.2026, Auftrag Hotbar-Sockel-Befund: Hinweistexte und Sockel-Meldung, Gem Rows 2.1.3). src-2.1.2 und dist-2.1.2 (2.1.2, live in Version 2.0.0) sowie alle aelteren Staende bleiben unberuehrt.src\, src-pov712\, test-pov712\, dist\ und
dist-pov712\ bleiben unberuehrt; andere Sitzungen bauen daraus weiter.
- Quelle src-2.1.3\, Tests test-2.1.3\, Ergebnis dist-2.1.3\Senfdeckel-PoVGemRows\PoVGemRows.dll und
  dist-2.1.3\Senfdeckel-PoVGemRows.sha256.txt.
- Referenzen wie im Original: BepInEx.dll/0Harmony.dll aus dem BepInExPack (Tools\mods.json), Jotunn, Valheim-DLLs aus
  server-pov712\valheim_server_Data\Managed (nur gelesen; dasselbe Valheim). PoV wird nicht referenziert.
- -Test: baut test-2.1.3\*.cs nach test-2.1.3\bin\GemRowsTest.exe und ruft es gegen die PoV-DLL auf (Standard: 7.2.1 aus
  downloads\, nur geladen wie bisher in den Offline-Tests). -AlsoPov702: zusaetzlich gegen 7.0.2 (server-baur).
  -AlsoPov712: zusaetzlich gegen 7.1.2 (downloads\). -AlsoPov730: zusaetzlich gegen 7.3.0 (downloads\). Volle Ausgabe in .sdd-2.1.3\test-last-<Stand>.txt; angezeigt werden
  nur FALSCH-Zeilen und die Summe.

.EXAMPLE
.\Tools\PoVGemRows\Build-PoVGemRows-2.1.3.ps1 -Test -AlsoPov702 -AlsoPov712 -AlsoPov730
#>
[CmdletBinding()]
param([switch]$Test, [switch]$AlsoPov702, [switch]$AlsoPov712, [switch]$AlsoPov730, [string]$PovDll)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = Split-Path -Parent (Split-Path -Parent $here)
$src = Join-Path $here 'src-2.1.3'
$distRoot = Join-Path $here 'dist-2.1.3'
$out = Join-Path $distRoot 'Senfdeckel-PoVGemRows'
if (-not $PovDll) { $PovDll = Join-Path $root 'downloads\treextr-PathOfValheiman-7.2.1\extracted\plugins\PathOfValheiman\PathOfValheiman.dll' }
$pov702 = Join-Path $root 'server-baur\BepInEx\plugins\treextr-PathOfValheiman\PathOfValheiman\PathOfValheiman.dll'
$pov712 = Join-Path $root 'downloads\treextr-PathOfValheiman-7.1.2\extracted\plugins\PathOfValheiman\PathOfValheiman.dll'
$pov730 = Join-Path $root 'downloads\treextr-PathOfValheiman-7.3.0\extracted\plugins\PathOfValheiman\PathOfValheiman.dll'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4) nicht gefunden.' }

$mods = Get-Content (Join-Path $root 'Tools\mods.json') -Raw | ConvertFrom-Json
$bep = $mods.packages | Where-Object { $_.kind -eq 'bepinex' } | Select-Object -First 1
$core = Join-Path $root ("downloads\{0}-{1}-{2}\extracted\BepInExPack_Valheim\BepInEx\core" -f $bep.namespace, $bep.name, $bep.version)
foreach ($n in 'BepInEx.dll', '0Harmony.dll') { if (-not (Test-Path (Join-Path $core $n))) { throw "$n fehlt in $core." } }
$jot = $mods.packages | Where-Object { $_.name -eq 'Jotunn' } | Select-Object -First 1
$jotunn = Join-Path $root ("downloads\{0}-{1}-{2}\extracted\plugins\Jotunn.dll" -f $jot.namespace, $jot.name, $jot.version)
if (-not (Test-Path $jotunn)) { throw "Jotunn.dll fehlt: $jotunn." }
$managed = Join-Path $root 'server-pov712\valheim_server_Data\Managed'
$gameNames = 'assembly_valheim.dll', 'assembly_guiutils.dll', 'assembly_utils.dll', 'UnityEngine.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.UI.dll',
             'UnityEngine.UIModule.dll', 'UnityEngine.TextRenderingModule.dll', 'Unity.TextMeshPro.dll', 'UnityEngine.PhysicsModule.dll', 'UnityEngine.InputLegacyModule.dll', 'netstandard.dll'
$gameRefs = $gameNames | ForEach-Object { Join-Path $managed $_ } | Where-Object { Test-Path $_ }
foreach ($n in 'assembly_valheim.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.UI.dll', 'Unity.TextMeshPro.dll') {
    if (-not ($gameRefs | Where-Object { $_ -like "*\$n" })) { throw "$n fehlt in $managed." } }

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force $out | Out-Null

$dll = Join-Path $out 'PoVGemRows.dll'
$refArgs = @(("/r:" + (Join-Path $core 'BepInEx.dll')), ("/r:" + (Join-Path $core '0Harmony.dll')), ("/r:" + $jotunn), '/r:System.dll', '/r:System.Core.dll') +
           ($gameRefs | ForEach-Object { "/r:$_" })
$srcFiles = @(Get-ChildItem $src -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
& $csc /nologo /target:library /platform:anycpu /optimize+ /codepage:65001 /warnaserror+ ("/out:" + $dll) @refArgs @srcFiles
if ($LASTEXITCODE -ne 0) { throw 'Kompilieren fehlgeschlagen.' }

$lines = foreach ($f in Get-ChildItem $out -File) { '{0}  {1}  {2} Byte' -f (Get-FileHash $f.FullName -Algorithm SHA256).Hash, $f.Name, $f.Length }
$lines | Set-Content (Join-Path $distRoot 'Senfdeckel-PoVGemRows.sha256.txt') -Encoding ASCII
$lines | ForEach-Object { Write-Host $_ }
Write-Host "Gebaut: $out (gegen BepInEx $($bep.version), Valheim aus server-pov712\)"

if ($Test) {
    $bin = Join-Path $here 'test-2.1.3\bin'
    New-Item -ItemType Directory -Force $bin | Out-Null
    $exe = Join-Path $bin 'GemRowsTest.exe'
    $testFiles = @(Get-ChildItem (Join-Path $here 'test-2.1.3') -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
    & $csc /nologo /target:exe /platform:x64 /codepage:65001 ("/out:" + $exe) @refArgs ("/r:" + $dll) ("/r:" + (Join-Path $core 'Mono.Cecil.dll')) @testFiles
    if ($LASTEXITCODE -ne 0) { throw 'Test kompilieren fehlgeschlagen.' }
    '<?xml version="1.0"?><configuration><runtime><loadFromRemoteSources enabled="true"/></runtime></configuration>' |
        Set-Content ($exe + '.config') -Encoding ASCII
    $sdd = Join-Path $here '.sdd-2.1.3'
    New-Item -ItemType Directory -Force $sdd | Out-Null
    $runs = @(@{ Name = '721'; Pov = $PovDll })
    if ($AlsoPov712) { $runs += @{ Name = '712'; Pov = $pov712 } }
    if ($AlsoPov702) { $runs += @{ Name = '702'; Pov = $pov702 } }
    if ($AlsoPov730) { $runs += @{ Name = '730'; Pov = $pov730 } }
    $failed = @()
    foreach ($r in $runs) {
        if (-not (Test-Path $r.Pov)) { throw "PoV-DLL fehlt: $($r.Pov)" }
        $log = Join-Path $sdd ("test-last-{0}.txt" -f $r.Name)
        & $exe $dll $r.Pov $core $managed (Split-Path $r.Pov) *> $log
        $code = $LASTEXITCODE
        Write-Host ("== PoV {0}: {1}" -f $r.Name, $r.Pov)
        Get-Content $log | Where-Object { $_ -match 'FALSCH|Faelle|^Aufgabe Pov7|Ausnahme|\[log (Error|Warning)\] (Reihen-Zellen|Hotbar|DPS)' } | ForEach-Object { Write-Host $_ }
        if ($code -ne 0) { $failed += "$($r.Name) (Exit $code, $log)" }
    }
    if ($failed.Count -gt 0) { throw ("Offline-Test: Fehler bei " + ($failed -join '; ')) }
    Write-Host "Offline-Test bestanden ($sdd)"
}
