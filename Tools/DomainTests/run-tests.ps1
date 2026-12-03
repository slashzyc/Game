$ErrorActionPreference = 'Stop'
$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$DomainSource = Join-Path $ProjectRoot 'Assets\SecondPerson\Runtime\Domain'
$Compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $Compiler)) { throw 'The standalone tests need the Windows .NET Framework C# compiler. These tests do not use Unity.' }
$OutputDirectory = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$Executable = Join-Path $OutputDirectory 'DomainTests.exe'
$Sources = @(Get-ChildItem -LiteralPath $DomainSource -Filter '*.cs' | Select-Object -ExpandProperty FullName)
$Sources += (Join-Path $PSScriptRoot 'DomainTests.cs')
& $Compiler /nologo /target:exe /utf8output /codepage:65001 /r:System.Web.Extensions.dll "/out:$Executable" $Sources
if ($LASTEXITCODE -ne 0) { throw "Standalone C# compilation failed: $LASTEXITCODE" }
& $Executable 2>&1 | Tee-Object -FilePath (Join-Path $PSScriptRoot 'latest-results.txt')
if ($LASTEXITCODE -ne 0) { throw "Domain tests failed: $LASTEXITCODE" }
