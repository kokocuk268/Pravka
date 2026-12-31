$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$exe=Join-Path $root 'Pravka.exe'
if(-not (Test-Path -LiteralPath $exe)){throw 'Build Pravka first.'}
if(Test-Path -LiteralPath (Join-Path $root 'exceptions.txt')){throw 'Use a clean checkout without local exceptions.'}
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$benchmark=Join-Path $root 'Pravka.PerformanceBench.exe'
& (Join-Path $framework 'csc.exe') /nologo /target:exe /platform:x64 /optimize+ "/out:$benchmark" "/reference:$exe" (Join-Path $root 'tools\PerformanceBench.cs')
if($LASTEXITCODE -ne 0){throw 'Benchmark compilation failed.'}
& $benchmark
if($LASTEXITCODE -ne 0){throw 'Benchmark failed.'}
