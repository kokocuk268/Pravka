$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot 'Pravka.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw 'Run build.ps1 first.' }
$folder = Join-Path $PSScriptRoot '.build'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
$report = Join-Path $folder 'localization-tests.txt'
$process = Start-Process -FilePath $exe -ArgumentList '--localization-test', ('"{0}"' -f $report) -WindowStyle Hidden -Wait -PassThru
if (-not (Test-Path -LiteralPath $report)) { throw 'The localization test did not write a report.' }
Get-Content -LiteralPath $report -Encoding UTF8
if ($process.ExitCode -ne 0) { throw "Localization tests failed (exit $($process.ExitCode))." }
