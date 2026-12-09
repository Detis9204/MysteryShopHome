# 36턴 자동 시뮬레이션(전략마다 시드 여러 개). Unity 에디터를 닫고 실행한다. 결과: Logs\sim\report.md
param(
  [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe",
  [int]$Seeds = 10,
  [string]$DataFolder = "data/full"
)
$proj = (Resolve-Path "$PSScriptRoot\..").Path
$out = Join-Path $proj "Logs\sim"
New-Item -ItemType Directory -Force $out | Out-Null
$p = Start-Process -FilePath $Unity -ArgumentList @("-batchmode","-projectPath",$proj,"-executeMethod","MysteryShop.EditorTools.SimulationTool.RunFromCommandLine","-seeds","$Seeds","-dataFolder",$DataFolder,"-reportFile","$out\report.md","-logFile","$out\sim.log") -Wait -PassThru -NoNewWindow
if ($p.ExitCode -ne 0) { Write-Output "RESULT: FAIL (exit $($p.ExitCode)) - Logs\sim\sim.log"; exit 1 }
Write-Output "RESULT: OK - Logs\sim\report.md"
