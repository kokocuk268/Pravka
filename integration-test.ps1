$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot 'Pravka.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw 'Run build.ps1 first.' }
$folder = Join-Path $PSScriptRoot '.build'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
$report = Join-Path $folder 'integration-tests.txt'
# A running installed Pravka already ignores mintty. Use an isolated copy with
# that process name so it cannot change the synthetic input in this test window.
$testFolder = Join-Path $folder 'integration-harness'
New-Item -ItemType Directory -Force -Path $testFolder | Out-Null
$testExe = Join-Path $testFolder 'mintty.exe'
Copy-Item -LiteralPath $exe -Destination $testExe -Force
$process = Start-Process -FilePath $testExe -ArgumentList '--integration-test', ('"{0}"' -f $report), ('"{0}"' -f $PSScriptRoot) -Wait -PassThru
if (-not (Test-Path -LiteralPath $report)) { throw 'The integration test did not write a report.' }
Get-Content -LiteralPath $report -Encoding UTF8
if ($process.ExitCode -ne 0) { throw "Integration tests failed (exit $($process.ExitCode))." }
