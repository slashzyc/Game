$ErrorActionPreference = 'Stop'
$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$Compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $Compiler)) { throw 'Portable path tests require the Windows .NET Framework C# compiler.' }
$OutputDirectory = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$Executable = Join-Path $OutputDirectory 'PortablePathsTests.exe'
$Sources = @((Join-Path $ProjectRoot 'Assets\SecondPerson\Runtime\PortablePaths.cs'), (Join-Path $PSScriptRoot 'PortablePathsTests.cs'))
& $Compiler /nologo /target:exe /utf8output /codepage:65001 "/out:$Executable" $Sources
if ($LASTEXITCODE -ne 0) { throw "Portable path test compilation failed: $LASTEXITCODE" }
& $Executable 2>&1 | Tee-Object -FilePath (Join-Path $PSScriptRoot 'latest-results.txt')
if ($LASTEXITCODE -ne 0) { throw "Portable path tests failed: $LASTEXITCODE" }
