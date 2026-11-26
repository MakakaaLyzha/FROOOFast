[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$projectPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$exePath = Join-Path $projectPath 'Builds\Windows-x64\FROOOFast.exe'
$reportDir = Join-Path $projectPath 'BuildReports'
New-Item -ItemType Directory -Force -Path $reportDir | Out-Null
$reportPath = Join-Path $reportDir ('player-smoke-' + [guid]::NewGuid().ToString('N') + '.json')
$logPath = Join-Path $reportDir 'player-smoke.log'
if (-not (Test-Path -LiteralPath $exePath)) { throw 'Build the Windows Player first.' }
$startInfo = New-Object System.Diagnostics.ProcessStartInfo
$startInfo.FileName = $exePath
$startInfo.WorkingDirectory = Split-Path $exePath
$startInfo.UseShellExecute = $false
$startInfo.Arguments = '--frooo-smoke-test --frooo-smoke-output "' + $reportPath + '" -logFile "' + $logPath + '"'
# An actual visible game window is intentional: task 01 requires opening and closing it.
$player = [Diagnostics.Process]::Start($startInfo)
$sawWindow = $false
$deadline = [DateTime]::UtcNow.AddSeconds(45)
while (-not $player.HasExited -and [DateTime]::UtcNow -lt $deadline) {
    $player.Refresh()
    if ($player.MainWindowHandle -ne [IntPtr]::Zero) { $sawWindow = $true }
    Start-Sleep -Milliseconds 100
}
if (-not $player.HasExited) {
    $null = $player.CloseMainWindow()
    throw "Player did not finish within 45 seconds. Inspect the window and $logPath. No pass recorded."
}
$player.WaitForExit()
if (-not (Test-Path -LiteralPath $reportPath)) { throw "Player wrote no report. Log: $logPath" }
$report = Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json
if ($player.ExitCode -ne 0 -or -not $report.passed -or -not $sawWindow) {
    throw "Startup check failed: exit=$($player.ExitCode), windowObserved=$sawWindow. Report: $reportPath"
}
$report | Add-Member -NotePropertyName observedWindow -NotePropertyValue $sawWindow
$report | Add-Member -NotePropertyName exitCode -NotePropertyValue $player.ExitCode
$report | ConvertTo-Json | Set-Content -LiteralPath $reportPath -Encoding UTF8
Write-Output "PLAYER STARTUP CHECK PASSED. Evidence: $reportPath"
Write-Output 'This verifies only startup, rendering frames and automatic exit; inspect visuals and the Exit button manually.'
