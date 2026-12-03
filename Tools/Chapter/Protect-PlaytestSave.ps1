param(
    [Parameter(Mandatory = $true)][ValidateSet('Capture','Restore')][string]$Action,
    [Parameter(Mandatory = $true)][ValidatePattern('^[A-Za-z0-9][A-Za-z0-9_-]{0,63}$')][string]$RunId
)
$ErrorActionPreference = 'Stop'
$ProjectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$SaveRoot = [IO.Path]::GetFullPath((Join-Path $ProjectRoot 'UserData\Saves'))
$RunRoot = [IO.Path]::GetFullPath((Join-Path $ProjectRoot ('Evidence\ChapterTests\' + $RunId)))
foreach ($target in @($SaveRoot,$RunRoot)) {
    if (!$target.StartsWith($ProjectRoot.TrimEnd('\') + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Resolved path escaped the Unity project.' }
}
$OriginalRoot = Join-Path $RunRoot 'original-save'
$ResultRoot = Join-Path $RunRoot 'test-result-save'
$ManifestPath = Join-Path $RunRoot 'save-protection.json'
$Names = @('chapter1-checkpoint.json','chapter1-checkpoint.json.backup','chapter1-checkpoint.json.pending')
if ($Action -eq 'Capture') {
    if (Test-Path -LiteralPath $ManifestPath) { throw 'This RunId already protects a save. Use a new RunId; never overwrite the original backup.' }
    New-Item -ItemType Directory -Path $OriginalRoot -Force | Out-Null
    $files = foreach ($name in $Names) {
        $source = Join-Path $SaveRoot $name
        $exists = Test-Path -LiteralPath $source
        $sha = $null
        if ($exists) {
            $sha = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
            $backup = Join-Path $OriginalRoot $name
            Copy-Item -LiteralPath $source -Destination $backup
            if ((Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash -ne $sha) { throw 'Original save backup verification failed.' }
        }
        [PSCustomObject]@{ name=$name; existed=$exists; sha256=$sha }
    }
    [PSCustomObject]@{ status='captured'; captured_utc=[DateTime]::UtcNow.ToString('O'); project=$ProjectRoot; files=@($files) } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $ManifestPath -Encoding utf8
    Write-Output ('Protected original save at ' + $OriginalRoot)
    exit 0
}
# Run Restore only after the owner has exited Play Mode; an active game may autosave over restored files.
if (!(Test-Path -LiteralPath $ManifestPath)) { throw 'No protected original save exists for this RunId.' }
$manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
if ($manifest.status -ne 'captured') { throw 'The original save has already been restored or this manifest is invalid.' }
if ($manifest.project -ne $ProjectRoot) { throw 'Save protection belongs to a different project.' }
foreach ($name in $Names) {
    $entry = @($manifest.files | Where-Object name -EQ $name)
    if ($entry.Count -ne 1) { throw 'Invalid protected save inventory.' }
    if ($entry[0].existed) {
        $backup = Join-Path $OriginalRoot $name
        if (!(Test-Path -LiteralPath $backup) -or (Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash -ne $entry[0].sha256) { throw 'Protected original save is missing or changed. No restore has occurred.' }
    }
}
New-Item -ItemType Directory -Path $ResultRoot -Force | Out-Null
New-Item -ItemType Directory -Path $SaveRoot -Force | Out-Null
foreach ($name in $Names) {
    $target = Join-Path $SaveRoot $name
    if (Test-Path -LiteralPath $target) { Copy-Item -LiteralPath $target -Destination (Join-Path $ResultRoot $name) -Force }
    $entry = @($manifest.files | Where-Object name -EQ $name)[0]
    if ($entry.existed) {
        Copy-Item -LiteralPath (Join-Path $OriginalRoot $name) -Destination $target -Force
        if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne $entry.sha256) { throw 'Restored original failed its SHA256 check.' }
    } elseif (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target
    }
}
$manifest.status = 'restored'
$manifest | Add-Member -NotePropertyName restored_utc -NotePropertyValue ([DateTime]::UtcNow.ToString('O')) -Force
$manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $ManifestPath -Encoding utf8
Write-Output ('Restored original save; test-produced save retained at ' + $ResultRoot)
