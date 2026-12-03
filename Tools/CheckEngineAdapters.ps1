param(
    [string]$UnityRoot = 'D:\UNITY\Tools\UnityToolchain\6000.3.29f1'
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$unityData = Join-Path $UnityRoot 'Editor\Data'
$runtime = Join-Path $unityData 'NetCoreRuntime\dotnet.exe'
$compiler = Join-Path $unityData 'DotNetSdkRoslyn\csc.dll'
$framework = Join-Path $unityData 'NetStandard\ref\2.1.0'
$engine = Join-Path $unityData 'Managed\UnityEngine'
foreach ($required in @($runtime, $compiler, $framework, $engine)) {
    if (!(Test-Path -LiteralPath $required)) { throw "Missing actual Unity toolchain path: $required" }
}
$evidence = Join-Path $projectRoot 'Evidence'
New-Item -ItemType Directory -Path $evidence -Force | Out-Null
$runtimeRoot = Join-Path $projectRoot 'Assets\SecondPerson\Runtime'
$sources = @(Get-ChildItem -LiteralPath $runtimeRoot -Recurse -File -Filter '*.cs' | ForEach-Object { $_.FullName })
$references = @(Get-ChildItem -LiteralPath $framework -File -Filter '*.dll' | ForEach-Object { $_.FullName })
$references += @(Get-ChildItem -LiteralPath $engine -File -Filter 'UnityEngine.*.dll' | ForEach-Object { $_.FullName })
$packageReferences = @('UnityEngine.UI.dll', 'Unity.InputSystem.dll', 'Unity.TextMeshPro.dll', 'Unity.RenderPipelines.Core.Runtime.dll', 'Unity.RenderPipelines.Universal.Runtime.dll') | ForEach-Object { Join-Path $projectRoot ('Library\ScriptAssemblies\' + $_) }
foreach ($package in $packageReferences) {
    if (!(Test-Path -LiteralPath $package)) { throw "Import the project with Unity first; missing package assembly: $package" }
}
$references += @($packageReferences)
$dll = Join-Path $evidence 'EngineAdapterCheck.dll'
$response = Join-Path $evidence 'engine-adapter-check.rsp'
$compilerArguments = @('-nostdlib+', '-target:library', '-langversion:9.0', '-utf8output', '-deterministic+', '-optimize+', ('-out:"' + $dll + '"'))
$compilerArguments += @($references | ForEach-Object { '-reference:"' + $_ + '"' })
$compilerArguments += @($sources | ForEach-Object { '"' + $_ + '"' })
[System.IO.File]::WriteAllLines($response, $compilerArguments, [System.Text.UTF8Encoding]::new($true))
$output = & $runtime $compiler '-noconfig' ('@' + $response) 2>&1
$compilerExit = $LASTEXITCODE
$output | Out-File -LiteralPath (Join-Path $evidence 'engine-adapter-compile.log') -Encoding utf8
$sourceEvidence = @($sources | ForEach-Object {
    [PSCustomObject]@{ path = $_.Substring($projectRoot.Length + 1).Replace('\','/'); sha256 = (Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash }
})
[PSCustomObject]@{
    checked_at_utc = [DateTime]::UtcNow.ToString('O')
    unity_root = $UnityRoot
    compiler = $compiler
    framework_reference_path = $framework
    engine_reference_path = $engine
    exit_code = $compilerExit
    source_count = $sources.Count
    reference_count = $references.Count
    sources = $sourceEvidence
    scope = 'Offline C# compilation of all runtime sources against real Unity 6000.3.29f1, uGUI, Input System and TextMesh Pro assemblies. No stubs. Not Unity Editor import, Play Mode, native engine execution, or Windows build.'
} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $evidence 'engine-adapter-compile.json') -Encoding utf8
$output | Write-Output
Write-Output ('Compiler exit code: ' + $compilerExit)
if ($compilerExit -ne 0) { throw 'Engine adapter offline compile failed; see Evidence/engine-adapter-compile.log' }
