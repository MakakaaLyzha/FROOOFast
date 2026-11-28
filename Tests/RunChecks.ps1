$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$output = Join-Path $env:TEMP ('FroooFastCampaignChecks-' + [guid]::NewGuid().ToString('N') + '.exe')
try {
    & $compiler /nologo "/out:$output" (Join-Path $PSScriptRoot 'CampaignChecks.cs') (Join-Path $project 'Assets\FROOOFast\Runtime\Track.cs') (Join-Path $project 'Assets\FROOOFast\Runtime\Race.cs') (Join-Path $project 'Assets\FROOOFast\Runtime\CampaignProgress.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
    & $output
    if ($LASTEXITCODE -ne 0) { throw 'Campaign checks failed' }
} finally {
    if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output }
}
