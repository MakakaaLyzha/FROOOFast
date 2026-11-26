[CmdletBinding()]
param([string]$UnityEditor)
$ErrorActionPreference = 'Stop'
$projectPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$requiredVersion = '6000.3.29f1'
if (-not $UnityEditor) { $UnityEditor = "C:\Program Files\Unity\Hub\Editor\$requiredVersion\Editor\Unity.exe" }
if (-not (Test-Path -LiteralPath $UnityEditor -PathType Leaf)) {
    throw "Unity Editor not found: $UnityEditor. Follow docs/INSTALL-RU.md or pass -UnityEditor with its actual path."
}
if (Test-Path -LiteralPath (Join-Path $projectPath 'Temp\UnityLockfile')) {
    throw 'Close this project in Unity before running the batch build.'
}
$logDir = Join-Path $projectPath 'Logs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$logPath = Join-Path $logDir 'build-windows.log'
$unityArgs = @('-batchmode', '-quit', '-projectPath', $projectPath, '-buildTarget', 'Win64',
    '-executeMethod', 'FroooFast.Editor.ProjectBootstrap.BuildWindows', '-logFile', $logPath)
& $UnityEditor @unityArgs
if ($LASTEXITCODE -ne 0) { throw "Unity exited with code $LASTEXITCODE. Log: $logPath" }
$exePath = Join-Path $projectPath 'Builds\Windows-x64\FROOOFast.exe'
$summaryPath = Join-Path $projectPath 'BuildReports\build-summary.txt'
if (-not (Test-Path -LiteralPath $exePath)) { throw 'Unity did not create the expected executable.' }
if (-not (Test-Path -LiteralPath $summaryPath) -or (Get-Content -LiteralPath $summaryPath -Raw) -notmatch 'Result=Succeeded') {
    throw 'No successful build report was found. Do not treat this as a completed build.'
}
Write-Output "Build created: $exePath"
Write-Output 'Next: run tools/Test-Player.ps1 and also check Play Mode in the Editor.'
