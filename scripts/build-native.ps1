$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'native\PetStock.cs'
$output = Join-Path $root 'native\PetStock.exe'
$framework = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
  throw "C# compiler not found: $compiler"
}
& $compiler /nologo /target:winexe /optimize+ /out:$output `
  /reference:"$(Join-Path $framework 'WPF\PresentationFramework.dll')" `
  /reference:"$(Join-Path $framework 'WPF\PresentationCore.dll')" `
  /reference:"$(Join-Path $framework 'WPF\WindowsBase.dll')" `
  /reference:"$(Join-Path $framework 'System.Xaml.dll')" `
  /reference:"$(Join-Path $framework 'System.dll')" `
  /reference:"$(Join-Path $framework 'System.Core.dll')" `
  $source
if ($LASTEXITCODE -ne 0) { throw "Native build failed with exit code $LASTEXITCODE" }
Write-Host "Built: $output"
