param([string]$UnityRoot = 'D:\UNITY\Tools\UnityToolchain\6000.3.29f1')
$ErrorActionPreference = 'Stop'
$ProjectPath = Split-Path -Parent $PSScriptRoot
$UnityData = Join-Path $UnityRoot 'Editor\Data'
$CompilerHost = Join-Path $UnityData 'NetCoreRuntime\dotnet.exe'
$CompilerDll = Join-Path $UnityData 'DotNetSdkRoslyn\csc.dll'
$References = @(Get-ChildItem -LiteralPath (Join-Path $UnityData 'NetStandard\ref\2.1.0') -Filter '*.dll' | Select-Object -ExpandProperty FullName)
$References += @(Get-ChildItem -LiteralPath (Join-Path $UnityData 'Managed\UnityEngine') -Filter '*.dll' | Where-Object { $_.Name -ne 'UnityEditor.dll' } | Select-Object -ExpandProperty FullName)
$References += @('UnityEngine.UI.dll', 'Unity.InputSystem.dll', 'Unity.TextMeshPro.dll') | ForEach-Object { Join-Path $ProjectPath ('Library\ScriptAssemblies\' + $_) }
$Sources = @(Get-ChildItem -LiteralPath (Join-Path $ProjectPath 'Assets\SecondPerson\Runtime\Domain') -Filter '*.cs' | Select-Object -ExpandProperty FullName)
$Sources += @('Runtime\ReportWorkbench.cs', 'Runtime\EvidenceDragCard.cs', 'Runtime\ReportWorkspaceState.cs', 'Runtime\UiPalette.cs', 'Runtime\UiTypeSize.cs', 'Runtime\UiButtonFeedback.cs', 'Editor\ReportWorkbenchUI.cs', 'Editor\UiAssetFactory.cs') | ForEach-Object { Join-Path $ProjectPath ('Assets\SecondPerson\' + $_) }
$EvidenceDirectory = Join-Path $ProjectPath 'Evidence'
New-Item -ItemType Directory -Path $EvidenceDirectory -Force | Out-Null
$ResponsePath = Join-Path $EvidenceDirectory 'report-workbench-compile.rsp'
$LibraryPath = Join-Path $EvidenceDirectory 'ReportWorkbenchCheck.dll'
$Arguments = @('-nostdlib+', '-target:library', '-langversion:9.0', '-define:UNITY_EDITOR', '-utf8output', '-deterministic+', ('-out:"' + $LibraryPath + '"'))
$Arguments += @($References | ForEach-Object { '-reference:"' + $_ + '"' })
$Arguments += @($Sources | ForEach-Object { '"' + $_ + '"' })
[IO.File]::WriteAllLines($ResponsePath, $Arguments, [Text.UTF8Encoding]::new($true))
$CompilerOutput = & $CompilerHost $CompilerDll '-noconfig' ('@' + $ResponsePath) 2>&1
$CompilerExit = $LASTEXITCODE
$CompilerOutput | Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'report-workbench-compile.log') -Encoding utf8
[PSCustomObject]@{
    checked_at_utc = [DateTime]::UtcNow.ToString('O')
    exit_code = $CompilerExit
    source_count = $Sources.Count
    sources = @($Sources | ForEach-Object { [PSCustomObject]@{ path = $_.Substring($ProjectPath.Length + 1); sha256 = (Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash } })
    scope = 'Offline compilation against actual Unity 6000.3.29f1, uGUI 2.0.0, TextMesh Pro, Input System 1.20.1 and modular UnityEditor assemblies; not Editor import, Play Mode, UI layout, drag/drop, or chapter-route verification.'
} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $EvidenceDirectory 'report-workbench-compile.json') -Encoding utf8
$CompilerOutput | Write-Output
Write-Output "Compiler exit code: $CompilerExit"
if ($CompilerExit -ne 0) { throw 'Report workbench compilation failed.' }
