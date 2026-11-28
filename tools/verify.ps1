# Full check after any change: data check (Python) -> play scene -> EditMode tests -> text run.
# Close the Unity editor first (batch mode cannot open a project that is already open).
# Usage (from the project folder):  powershell -ExecutionPolicy Bypass -File tools\verify.ps1
# Results go to Logs\verify\ (edit.xml = test results, run.txt = text run, *.log = Unity logs).
# Keep this file ASCII only: Windows PowerShell 5.1 misreads non-ASCII text in a file without BOM.
param(
  [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe",
  [int]$Seed = 42
)
$proj = Split-Path -Parent $PSScriptRoot
$out = Join-Path $proj "Logs\verify"
New-Item -ItemType Directory -Force $out | Out-Null
Remove-Item "$out\edit.xml","$out\run.txt" -ErrorAction SilentlyContinue
$failed = $false

function RunUnity([string[]]$arguments) {
  $p = Start-Process -FilePath $Unity -ArgumentList $arguments -Wait -PassThru
  return $p.ExitCode
}

"[1/5] data check (python)"
foreach ($set in @("prototype", "full")) {
  $folder = Join-Path $proj "data\$set"
  if (-not (Test-Path $folder)) { continue }
  "  [$set]"
  & python (Join-Path $proj "tools\validate_data.py") $folder | Select-Object -Last 1
  if ($LASTEXITCODE -ne 0) { $failed = $true }
}

"[2/5] play scene"
$code = RunUnity @("-batchmode","-projectPath",$proj,"-executeMethod","MysteryShop.EditorTools.SceneSetupTool.BuildFromCommandLine","-logFile","$out\scene.log")
"  exit $code"
if ($code -ne 0) { $failed = $true; Select-String -Path "$out\scene.log" -Pattern "error CS" | Select-Object -First 20 | ForEach-Object { "  " + $_.Line } }

"[3/5] EditMode tests"
$code = RunUnity @("-batchmode","-projectPath",$proj,"-runTests","-testPlatform","EditMode","-testResults","$out\edit.xml","-logFile","$out\tests.log")
if (Test-Path "$out\edit.xml") {
  [xml]$x = Get-Content "$out\edit.xml" -Encoding UTF8
  $r = $x.'test-run'
  "  total $($r.total) passed $($r.passed) failed $($r.failed)"
  foreach ($t in $x.SelectNodes("//test-case[@result='Failed']")) { "  FAIL " + $t.name; "    " + $t.failure.message.'#cdata-section' }
  if ([int]$r.failed -gt 0) { $failed = $true }
} else {
  $failed = $true
  "  no test result (compile error?)"
  Select-String -Path "$out\tests.log" -Pattern "error CS" | Select-Object -First 20 | ForEach-Object { "  " + $_.Line }
}

"[4/5] text run (seed $Seed, prototype)"
$code = RunUnity @("-batchmode","-projectPath",$proj,"-executeMethod","MysteryShop.EditorTools.TextRunTool.RunFromCommandLine","-seed","$Seed","-reportFile","$out\run.txt","-logFile","$out\run.log")
"  exit $code  (report: Logs\verify\run.txt)"
if ($code -ne 0) { $failed = $true }

"[5/5] text run (seed $Seed, full 36 turns)"
Remove-Item "$out\run_full.txt" -ErrorAction SilentlyContinue
$code = RunUnity @("-batchmode","-projectPath",$proj,"-executeMethod","MysteryShop.EditorTools.TextRunTool.RunFromCommandLine","-seed","$Seed","-dataFolder","data/full","-reportFile","$out\run_full.txt","-logFile","$out\run_full.log")
"  exit $code  (report: Logs\verify\run_full.txt)"
if ($code -ne 0) { $failed = $true; if ($code -eq 2) { "  did not reach the ending" } }

if ($failed) { "RESULT: FAILED"; exit 1 } else { "RESULT: OK"; exit 0 }
