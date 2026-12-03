param([string]$UnityRoot = 'D:\UNITY\Tools\UnityToolchain\6000.3.29f1')
$ErrorActionPreference = 'Stop'
$ProjectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$Data = Join-Path $UnityRoot 'Editor\Data'
$Evidence = Join-Path $ProjectRoot 'Evidence\ChapterTests'
New-Item -ItemType Directory -Path $Evidence -Force | Out-Null
$References = @(Get-ChildItem -LiteralPath (Join-Path $Data 'NetStandard\ref\2.1.0') -Filter '*.dll' -File | ForEach-Object FullName)
$References += @(Get-ChildItem -LiteralPath (Join-Path $Data 'Managed\UnityEngine') -Filter '*.dll' -File | Where-Object Name -NE 'UnityEditor.dll' | ForEach-Object FullName)
$References += @(Join-Path $Data 'Managed\Newtonsoft.Json.dll')
$References += @('UnityEngine.UI.dll','Unity.InputSystem.dll','Unity.TextMeshPro.dll','Unity.RenderPipelines.Core.Runtime.dll','Unity.RenderPipelines.Universal.Runtime.dll') | ForEach-Object { Join-Path $ProjectRoot ('Library\ScriptAssemblies\' + $_) }
foreach ($reference in $References) { if (!(Test-Path -LiteralPath $reference)) { throw ('Missing actual Unity assembly: ' + $reference) } }
$Sources = @(Get-ChildItem -LiteralPath (Join-Path $ProjectRoot 'Assets\SecondPerson\Runtime') -Filter '*.cs' -File -Recurse | ForEach-Object FullName)
$Sources += @(Join-Path $PSScriptRoot 'ReportUiDriver.cs')
$Arguments = @('-nostdlib+','-target:library','-langversion:9.0','-utf8output','-deterministic+','-optimize+',('-out:"' + (Join-Path $Evidence 'ReportUiDriverOffline.dll') + '"'))
$Arguments += @($References | Sort-Object -Unique | ForEach-Object { '-reference:"' + $_ + '"' })
$Arguments += @($Sources | ForEach-Object { '"' + $_ + '"' })
$Response = Join-Path $Evidence 'report-ui-offline.rsp'
[IO.File]::WriteAllLines($Response,$Arguments,[Text.UTF8Encoding]::new($true))
$Output = & (Join-Path $Data 'NetCoreRuntime\dotnet.exe') (Join-Path $Data 'DotNetSdkRoslyn\csc.dll') '-noconfig' ('@' + $Response) 2>&1
$CompilerExit = $LASTEXITCODE
$Output | Set-Content -LiteralPath (Join-Path $Evidence 'report-ui-offline.log') -Encoding utf8
$Hashes = @($Sources | ForEach-Object { [PSCustomObject]@{ path=$_.Substring($ProjectRoot.Length+1).Replace('\','/');sha256=(Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash } })
[PSCustomObject]@{ checked_utc=[DateTime]::UtcNow.ToString('O');exit_code=$CompilerExit;source_count=$Sources.Count;sources=$Hashes;scope='Offline compilation of report input probe and current runtime against actual Unity and package assemblies. Does not start Editor or validate Play Mode interactions.' } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $Evidence 'report-ui-offline.json') -Encoding utf8
$Output | Write-Output
if ($CompilerExit -ne 0) { throw 'Report probe offline compile failed.' }
Write-Output 'Report input probe offline compile passed.'
