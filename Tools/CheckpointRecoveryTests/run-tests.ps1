$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$output=Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Path $output -Force|Out-Null
$exe=Join-Path $output 'CheckpointRecoveryTests.exe'
$sources=@(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Assets\SecondPerson\Runtime\Domain') -Filter '*.cs'|Select-Object -ExpandProperty FullName)
$sources+=@('ReportWorkspaceState.cs','PortablePaths.cs','CheckpointStore.cs')|ForEach-Object {Join-Path $projectRoot ('Assets\SecondPerson\Runtime\'+$_)}
$sources+=@(Join-Path $PSScriptRoot 'CheckpointRecoveryTests.cs'),(Join-Path $PSScriptRoot 'UnitySerializationAdapter.cs')
& $compiler /nologo /target:exe /utf8output /codepage:65001 /define:CHECKPOINT_TEST_STANDALONE /r:System.Web.Extensions.dll "/out:$exe" $sources
if($LASTEXITCODE -ne 0){throw 'Checkpoint recovery test compilation failed.'}
$evidence=Join-Path $projectRoot ('Evidence\R10\standalone-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))
& $exe $evidence
if($LASTEXITCODE -ne 0){throw 'Checkpoint recovery test failed; fixtures have been retained.'}