param([string]$EditorPath = 'D:\UNITY\Tools\UnityToolchain\6000.3.29f1\Editor\Unity.exe', [switch]$CheckOpening)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSCommandPath
if (-not (Test-Path -LiteralPath $EditorPath)) {
    throw '找不到 Unity 6000.3.29f1。请用 -EditorPath 指定实际 Unity.exe，或在 Unity Hub 添加此工程。'
}
$storageRoot = Split-Path -Parent $projectRoot
$tempRoot = Join-Path $storageRoot 'Temp'
$packageCache = Join-Path $storageRoot 'Cache\upm'
$giCache = Join-Path $storageRoot 'Cache\gi'
foreach ($directory in @($tempRoot, $packageCache, $giCache, (Join-Path $projectRoot 'Evidence'))) {
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
}
# These environment values apply to this launcher and its Editor child only.
$env:TEMP = $tempRoot
$env:TMP = $tempRoot
$env:UPM_CACHE_ROOT = $packageCache
$logPath = Join-Path $projectRoot 'Evidence\unity-interactive.log'
$entryMethod = if ($CheckOpening) { 'SecondPerson.EditorTools.PlayModeSmoke.Begin' } else { 'SecondPerson.EditorTools.ChapterWorldBuilder.Build' }
$editorArguments = @('-projectPath', ('"' + $projectRoot + '"'), '-logFile', ('"' + $logPath + '"'), '-giCustomCacheLocation', ('"' + $giCache + '"'), '-executeMethod', $entryMethod)
Start-Process -FilePath $EditorPath -ArgumentList $editorArguments

