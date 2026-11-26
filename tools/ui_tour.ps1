# 화면 둘러보기 캡처(docs/08-ui.md 9-2): 실행 파일을 만들고 -uiTour로 켜서 화면마다 그림을 남긴다.
# 사용법(Unity 에디터를 닫고): powershell -ExecutionPolicy Bypass -File tools\ui_tour.ps1 [-NoBuild] [-Large](글자 크게 켜고)
# 결과: Logs\ui-tour\<시각>\NN_<화면>.png (1920×1080), 저장 파일도 그 폴더 안 saves\에만 쓴다.
param(
  [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe",
  [switch]$NoBuild,
  [switch]$Large
)
$ErrorActionPreference = "Stop"
$proj = (Resolve-Path "$PSScriptRoot\..").Path
$exe = Join-Path $proj "Builds\Tour\MysteryShopHome.exe"
$suffix = ""
if ($Large) { $suffix = "-large" }
$out = Join-Path $proj ("Logs\ui-tour\" + (Get-Date -Format "yyyyMMdd-HHmmss") + $suffix)
New-Item -ItemType Directory -Force $out | Out-Null

if (-not $NoBuild) {
  Write-Output "[1/2] 실행 파일 만들기"
  $p = Start-Process -FilePath $Unity -ArgumentList @("-batchmode","-projectPath",$proj,"-executeMethod","MysteryShop.EditorTools.BuildTool.BuildFromCommandLine","-output",$exe,"-logFile","$out\build.log") -PassThru -Wait
  if ($p.ExitCode -ne 0) { Write-Output "빌드 실패 (build.log)"; exit 1 }
}
Write-Output "[2/2] 둘러보기"
$tourArgs = @("-uiTour",$out)
if ($Large) { $tourArgs += "-uiLarge" }
$tourArgs += @("-screen-width","1280","-screen-height","720","-screen-fullscreen","0","-logFile","$out\player.log")
$p = Start-Process -FilePath $exe -ArgumentList $tourArgs -PassThru
if (-not $p.WaitForExit(600000)) { $p.Kill(); Write-Output "10분 안에 끝나지 않아 멈춤" }
$count = (Get-ChildItem $out -Filter *.png).Count
Write-Output "그림 $count 장: $out"
