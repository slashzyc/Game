param([string]$UnityRoot='D:\UNITY\Tools\UnityToolchain\6000.3.29f1')
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$unityData=Join-Path $UnityRoot 'Editor\Data'
$evidence=Join-Path $projectRoot 'Evidence'
$env:TEMP='D:\UNITY\Temp';$env:TMP='D:\UNITY\Temp'
$references=@(Get-ChildItem -LiteralPath (Join-Path $unityData 'NetStandard\ref\2.1.0') -File -Filter '*.dll'|Select-Object -ExpandProperty FullName)
$references+=@(Get-ChildItem -LiteralPath (Join-Path $unityData 'Managed\UnityEngine') -File -Filter '*.dll'|Where-Object {$_.Name -ne 'UnityEditor.dll'}|Select-Object -ExpandProperty FullName)
$references+=@(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Library\ScriptAssemblies') -File -Filter '*.dll'|Where-Object {$_.Name -notlike 'Assembly-CSharp*'}|Select-Object -ExpandProperty FullName)
$references+=Join-Path $evidence 'EngineAdapterCheck.dll'
$references+=Join-Path $unityData 'NetStandard\compat\2.1.0\shims\netfx\mscorlib.dll'
$sources=@(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Assets\SecondPerson\Editor') -File -Filter '*.cs'|Select-Object -ExpandProperty FullName)
$response=Join-Path $evidence 'editor-sources-compile.rsp'
$arguments=@('-nostdlib+','-target:library','-langversion:9.0','-define:UNITY_EDITOR','-utf8output','-deterministic+',('-out:"'+(Join-Path $evidence 'EditorSourcesCheck.dll')+'"'))
$arguments+=@($references|ForEach-Object {'-reference:"'+$_+'"'})
$arguments+=@($sources|ForEach-Object {'"'+$_+'"'})
[IO.File]::WriteAllLines($response,$arguments,[Text.UTF8Encoding]::new($true))
$output=& (Join-Path $unityData 'NetCoreRuntime\dotnet.exe') (Join-Path $unityData 'DotNetSdkRoslyn\csc.dll') '-noconfig' ('@'+$response) 2>&1
$result=$LASTEXITCODE
$output|Set-Content -LiteralPath (Join-Path $evidence 'editor-sources-compile.log') -Encoding utf8
[pscustomobject]@{checkedUtc=[DateTime]::UtcNow.ToString('O');exitCode=$result;sources=$sources;runtimeReferenceSha256=(Get-FileHash -LiteralPath (Join-Path $evidence 'EngineAdapterCheck.dll')).Hash;scope='Offline all Editor C# sources against actual Unity/package assemblies and the current offline runtime assembly; not native Unity import/build/play proof.'}|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $evidence 'editor-sources-compile.json') -Encoding utf8
$output|Write-Output
if($result -ne 0){throw 'Editor source compilation failed.'}

