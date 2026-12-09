<#
.SYNOPSIS
Baut "PoV Gem Rows" 2.2.1 fuer Path of Valheiman 7.5.1 aus src-2.2.1\ nach dist-2.2.1\ und prueft es auf Wunsch offline.

.DESCRIPTION
Kopie von Build-PoVGemRows-2.2.0.ps1 (09.12.2026, Gem Rows 2.2.1 = 2.2.0 mit Layout-Korrektur und Eitr-Anzeige, Paket 3.0.0).
src-2.2.0 und dist-2.2.0 (2.2.0, 2A5B66FA...) bleiben unberuehrt, ebenso alle aelteren Staende.
- Quelle src-2.2.1\, Tests test-2.2.1\, Ergebnis dist-2.2.1\Senfdeckel-PoVGemRows\PoVGemRows.dll und
  dist-2.2.1\Senfdeckel-PoVGemRows.sha256.txt.
- -Gegenprobe220: die neuen 2.2.1-Tests (TaskV221, Umgebung GEMROWS_ONLY=221) zusaetzlich gegen die DLL aus dist-2.2.0;
  sie muessen dort rot werden (Exit ungleich 0), sonst bricht der Bau ab.
- Referenzen wie im Original: BepInEx.dll/0Harmony.dll aus dem BepInExPack (Tools\mods.json), Jotunn, Valheim-DLLs aus
  server-pov750\valheim_server_Data\Managed (nur gelesen; dasselbe Valheim). PoV wird nicht referenziert.
- -Test: baut test-2.2.0\*.cs nach test-2.2.0\bin\GemRowsTest.exe und ruft es gegen die PoV-DLL auf (Standard: PoV 7.5.1 aus
  downloads\, SHA256 2EF884F8...5CD3, nur geladen wie bisher in den Offline-Tests; Pflicht: Exit 0, 0 FALSCH). Volle Ausgabe in
  .sdd-2.2.0\test-last-<Stand>.txt; angezeigt werden nur FALSCH-Zeilen und die Summe.
- -AlsoPov750: zusaetzlich gegen PoV 7.5.0 (_vorabpruefung\pov750), nur als Kontrolle: Abweichungen werden gezeigt, brechen aber
  nicht ab (2.2.0 ist nur fuer 7.5.1; erwartet sind die FALSCH-Zeilen, die die Fassung 7.5.1 voraussetzen).
- -Gegenprobe: zusaetzlich gegen PoV 6.0.16 (server\) und eine Nicht-PoV-DLL (Jotunn aus client-pov750); beide muessen rot werden
  (Exit ungleich 0), sonst bricht der Bau ab.

.EXAMPLE
.\Tools\PoVGemRows\Build-PoVGemRows-2.2.1.ps1 -Test -AlsoPov750 -Gegenprobe -Gegenprobe220
#>
[CmdletBinding()]
param([switch]$Test, [switch]$AlsoPov750, [switch]$Gegenprobe, [switch]$Gegenprobe220, [string]$PovDll)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = Split-Path -Parent (Split-Path -Parent $here)
$src = Join-Path $here 'src-2.2.1'
$distRoot = Join-Path $here 'dist-2.2.1'
$out = Join-Path $distRoot 'Senfdeckel-PoVGemRows'
if (-not $PovDll) { $PovDll = Join-Path $root 'downloads\treextr-PathOfValheiman-7.5.1\extracted\plugins\PathOfValheiman\PathOfValheiman.dll' }
$pov751Sha = '2EF884F814D6D5448C479836C5427A43EF18C468F37780BC8A2BD07861CC5CD3'
$pov750 = Join-Path $root '_vorabpruefung\pov750\plugins\PathOfValheiman\PathOfValheiman.dll'
$pov6016 = Join-Path $root 'server\BepInEx\plugins\treextr-PathOfValheiman\PathOfValheiman\PathOfValheiman.dll'
$nonPov = Join-Path $root 'client-pov750\BepInEx\plugins\ValheimModding-Jotunn\Jotunn.dll'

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
$managed = Join-Path $root 'server-pov750\valheim_server_Data\Managed'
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
Write-Host "Gebaut: $out (gegen BepInEx $($bep.version), Valheim aus server-pov750\)"

if ($Test) {
    $bin = Join-Path $here 'test-2.2.1\bin'
    New-Item -ItemType Directory -Force $bin | Out-Null
    $exe = Join-Path $bin 'GemRowsTest.exe'
    $testFiles = @(Get-ChildItem (Join-Path $here 'test-2.2.1') -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
    & $csc /nologo /target:exe /platform:x64 /codepage:65001 ("/out:" + $exe) @refArgs ("/r:" + $dll) ("/r:" + (Join-Path $core 'Mono.Cecil.dll')) @testFiles
    if ($LASTEXITCODE -ne 0) { throw 'Test kompilieren fehlgeschlagen.' }
    '<?xml version="1.0"?><configuration><runtime><loadFromRemoteSources enabled="true"/></runtime></configuration>' |
        Set-Content ($exe + '.config') -Encoding ASCII
    $sdd = Join-Path $here '.sdd-2.2.1'
    New-Item -ItemType Directory -Force $sdd | Out-Null
    # Kind: Pflicht (Exit 0), Kontrolle (nur zeigen), Rot (Exit muss ungleich 0 sein)
    $runs = @(@{ Name = '751'; Pov = $PovDll; Kind = 'Pflicht' })
    if ($AlsoPov750) { $runs += @{ Name = '750'; Pov = $pov750; Kind = 'Kontrolle' } }
    if ($Gegenprobe) { $runs += @{ Name = '6016'; Pov = $pov6016; Kind = 'Rot' }; $runs += @{ Name = 'nichtpov'; Pov = $nonPov; Kind = 'Rot' } }
    # 2.2.1: nur die neuen Tests (TaskV221) gegen Gem Rows 2.2.0 und PoV 7.5.1: muss rot sein
    if ($Gegenprobe220) { $runs += @{ Name = '220-nur221'; Pov = $PovDll; Kind = 'Rot'; Dll = (Join-Path $here 'dist-2.2.0\Senfdeckel-PoVGemRows\PoVGemRows.dll'); Only = '221' } }
    if ((Get-FileHash $PovDll -Algorithm SHA256).Hash -ne $pov751Sha) { throw "PoV-DLL fuer den Pflichtlauf ist nicht PoV 7.5.1 (SHA256 weicht ab): $PovDll" }
    $failed = @()
    foreach ($r in $runs) {
        if (-not (Test-Path $r.Pov)) { throw "PoV-DLL fehlt: $($r.Pov)" }
        $log = Join-Path $sdd ("test-last-{0}.txt" -f $r.Name)
        $useDll = if ($r.Dll) { $r.Dll } else { $dll }
        if (-not (Test-Path $useDll)) { throw "Gem-Rows-DLL fehlt: $useDll" }
        $env:GEMROWS_ONLY = if ($r.Only) { $r.Only } else { $null }
        & $exe $useDll $r.Pov $core $managed (Split-Path $r.Pov) *> $log
        $env:GEMROWS_ONLY = $null
        $code = $LASTEXITCODE
        Write-Host ("== PoV {0} ({1}): {2}{3}" -f $r.Name, $r.Kind, $r.Pov, $(if ($r.Dll) { " mit " + $r.Dll } else { "" }))
        Get-Content $log | Where-Object { $_ -match 'FALSCH|Faelle|^Aufgabe Pov7|Ausnahme|\[log (Error|Warning)\] (Reihen-Zellen|Skill-Buttons|DPS)' } | ForEach-Object { Write-Host $_ }
        if ($r.Kind -eq 'Pflicht' -and $code -ne 0) { $failed += "$($r.Name) (Exit $code, $log)" }
        if ($r.Kind -eq 'Rot' -and $code -eq 0) { $failed += "$($r.Name) (Gegenprobe gruen statt rot, $log)" }
        if ($r.Kind -eq 'Kontrolle') { Write-Host ("   Kontrolle {0}: Exit {1} (nur gezeigt)" -f $r.Name, $code) }
    }
    if ($failed.Count -gt 0) { throw ("Offline-Test: Fehler bei " + ($failed -join '; ')) }
    Write-Host "Offline-Test bestanden ($sdd)"
}
