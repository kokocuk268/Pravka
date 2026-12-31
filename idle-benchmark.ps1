param([string]$Checkout = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $Checkout).ProviderPath
$folder = Join-Path $PSScriptRoot '.build\idle-bench-'
$folder = $folder + [Guid]::NewGuid().ToString('N')
New-Item -ItemType Directory -Force -Path $folder | Out-Null
$source = [IO.File]::ReadAllText((Join-Path $root 'src\Controller.cs'))
# The benchmark is fail-closed: do not run any real keyboard or mouse hooks.
$pattern = '   keyHook = Native\.SetWindowsHookEx[^\r\n]*\r?\n   mouseHook = Native\.SetWindowsHookEx[^\r\n]*\r?\n   focusHook = Native\.SetWinEventHook[^\r\n]*\r?\n   foregroundHook = Native\.SetWinEventHook[^\r\n]*\r?\n   if \(keyHook == IntPtr\.Zero \|\| mouseHook == IntPtr\.Zero\)\r?\n    throw new Exception[^\r\n]*\r?\n'
$source = [regex]::Replace($source,$pattern,'')
if($source -match 'Native\.SetWindowsHookEx|Native\.SetWinEventHook'){throw 'Cannot ensure hooks are disabled for this checkout.'}
$source = $source.Replace('  public volatile int Corrections;',("  public volatile int Corrections;" + [Environment]::NewLine + "  public int IdleBenchmarkProbes;"))
if($source.Contains('if (Interlocked.Exchange(ref probing, 1) != 0) return;')){
 $source = $source.Replace('if (Interlocked.Exchange(ref probing, 1) != 0) return;',("if (Interlocked.Exchange(ref probing, 1) != 0) return;" + [Environment]::NewLine + "   IdleBenchmarkProbes++;"))
} elseif($source.Contains('   probing = true;')){
 $source = $source.Replace('   probing = true;',("   probing = true;" + [Environment]::NewLine + "   IdleBenchmarkProbes++;"))
} else { throw 'Cannot instrument this version of Controller.' }
$controller = Join-Path $folder 'Controller.cs'
[IO.File]::WriteAllText($controller,$source,[Text.UTF8Encoding]::new($true))
$exe = Join-Path $folder 'IdleBenchmark.exe'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$files = Get-ChildItem (Join-Path $root 'src\*.cs') | Where-Object Name -ne 'Controller.cs' | ForEach-Object FullName
& (Join-Path $framework 'csc.exe') /nologo /target:exe /main:IdleBenchmark /platform:x64 /optimize+ "/out:$exe" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "/reference:$framework\WPF\UIAutomationClient.dll" "/reference:$framework\WPF\UIAutomationTypes.dll" "/reference:$framework\WPF\WindowsBase.dll" $files $controller (Join-Path $PSScriptRoot 'tools\IdleProbeBench.cs')
if($LASTEXITCODE -ne 0){throw 'Idle benchmark compilation failed.'}
& $exe $root
if($LASTEXITCODE -ne 0){throw 'Idle benchmark failed.'}
