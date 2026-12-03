$ErrorActionPreference = 'Stop'
$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$Compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$OutputDirectory = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$Executable = Join-Path $OutputDirectory 'WorkspaceTests.exe'
$Sources = @(Get-ChildItem -LiteralPath (Join-Path $ProjectRoot 'Assets\SecondPerson\Runtime\Domain') -Filter '*.cs' | Select-Object -ExpandProperty FullName)
$Sources += (Join-Path $ProjectRoot 'Assets\SecondPerson\Runtime\ReportWorkspaceState.cs')
$Sources += (Join-Path $PSScriptRoot 'WorkspaceTests.cs')
& $Compiler /nologo /target:exe /utf8output /codepage:65001 /r:System.Web.Extensions.dll "/out:$Executable" $Sources
if ($LASTEXITCODE -ne 0) { throw "Workspace check compilation failed: $LASTEXITCODE" }
& $Executable 2>&1 | Tee-Object -FilePath (Join-Path $PSScriptRoot 'latest-results.txt')
if ($LASTEXITCODE -ne 0) { throw "Workspace checks failed: $LASTEXITCODE" }
