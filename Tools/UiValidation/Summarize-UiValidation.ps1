param([string]$PaperEvidenceFolder='', [string]$ToastEvidenceFolder='')
$ErrorActionPreference='Stop'
$project='D:\UNITY\SecondPersonUnity'
$evidence=Join-Path $project 'Evidence\UI'
$final=Join-Path $evidence '20261201-142312'
$full=Join-Path $evidence '20261201-141633'
$metricFiles=@(Get-ChildItem -LiteralPath $final -Filter '*.metrics.json')
if($PaperEvidenceFolder) {
  $updated=@(Get-ChildItem -LiteralPath $PaperEvidenceFolder -Filter '*.metrics.json')
  $names=@($updated|ForEach-Object Name)
  $metricFiles=@($metricFiles|Where-Object {$_.Name -notin $names})+$updated
}
if($ToastEvidenceFolder) { $metricFiles+=@(Get-ChildItem -LiteralPath $ToastEvidenceFolder -Filter '*.metrics.json') }
$captures=foreach($file in $metricFiles) {
  $d=Get-Content -LiteralPath $file.FullName -Raw|ConvertFrom-Json
  $p=$file.FullName.Replace('.metrics.json','.png');$bytes=[IO.File]::ReadAllBytes($p)
  if($bytes[0] -ne 137 -or $bytes[1] -ne 80 -or $bytes[2] -ne 78 -or $bytes[3] -ne 71){throw "Not a PNG: $p"}
  $w=[int]$bytes[16]*16777216+[int]$bytes[17]*65536+[int]$bytes[18]*256+[int]$bytes[19]
  $h=[int]$bytes[20]*16777216+[int]$bytes[21]*65536+[int]$bytes[22]*256+[int]$bytes[23]
  [pscustomobject]@{png=$p;metrics=$file.FullName;phase=$d.snapshot.phase;pngWidth=$w;pngHeight=$h;
    gameViewWidth=$d.snapshot.gameViewWidth;gameViewHeight=$d.snapshot.gameViewHeight;
    screenWidth=$d.snapshot.screenWidth;screenHeight=$d.snapshot.screenHeight;
    nativeDimensionsMatch=($w -eq $d.snapshot.gameViewWidth -and $h -eq $d.snapshot.gameViewHeight -and $w -eq $d.snapshot.screenWidth -and $h -eq $d.snapshot.screenHeight);
    firstFrame=$d.firstFrame;lastFrame=$d.lastFrame;frameDelta=($d.lastFrame-$d.firstFrame);
    layoutIssueCount=@($d.snapshot.issues).Count;layoutIssues=$d.snapshot.issues;surfaceAlpha=$d.snapshot.surfaceAlpha}
}
$fullMetrics=@(Get-ChildItem -LiteralPath $full -Filter '*.metrics.json'|ForEach-Object {Get-Content -LiteralPath $_.FullName -Raw|ConvertFrom-Json})
$journalTop=Get-Content -LiteralPath (Join-Path $full 'journal-with-real-evidence-1920x1080.metrics.json') -Raw|ConvertFrom-Json
$journalBottom=Get-Content -LiteralPath (Join-Path $full 'journal-real-evidence-bottom-1920x1080.metrics.json') -Raw|ConvertFrom-Json
$font=Get-Content -LiteralPath (Join-Path $evidence 'final-editor-settings.json') -Raw|ConvertFrom-Json
$editor=Get-Content -LiteralPath (Join-Path $evidence 'final-editor-status.json') -Raw|ConvertFrom-Json
$console=Get-Content -LiteralPath (Join-Path $evidence 'final-console-status.json') -Raw|ConvertFrom-Json
$hash=Get-Content -LiteralPath (Join-Path $final 'checkpoint-after.json') -Raw|ConvertFrom-Json
$corrected=Get-Content -LiteralPath (Join-Path $final 'corrected-manuscript-measured.json') -Raw|ConvertFrom-Json
$original=(Get-Content -LiteralPath (Join-Path $final 'final-title-1920x1080.metrics.json') -Raw|ConvertFrom-Json).snapshot.manuscript.original
$result=[ordered]@{
  schemaVersion=1;generatedUtc=[DateTime]::UtcNow.ToString('o');project=$project;unity='6000.3.29f1';cli='1.1.0';pipeline='1.0.1';
  status='completed_ui_callback_and_layout_validation';captureSource='Pipeline capture game_view source=screen; actual composited GameView including Overlay UI';
  resolutions=@(@{width=1920;height=1080},@{width=1280;height=720});
  finalCaptureCount=$captures.Count;allNativeDimensionsMatched=(@($captures|Where-Object {-not $_.nativeDimensionsMatch}).Count -eq 0);
  allCaptureFramesAdvanced=(@($captures|Where-Object {$_.frameDelta -lt 3}).Count -eq 0);
  finalZeroLayoutIssueCaptureCount=@($captures|Where-Object {$_.layoutIssueCount -eq 0}).Count;
  finalLayoutIssueCount=($captures|Measure-Object layoutIssueCount -Sum).Sum;captures=@($captures);
  priorFullRoute=@{directory=$full;captureCount=$fullMetrics.Count;zeroLayoutIssueCaptureCount=@($fullMetrics|Where-Object {$_.snapshot.issues.Count -eq 0}).Count;
    supersededVisualFindings=@('Panel transparency','Paper preview initial angle/contrast','Long dialogue column width')};
  callbacksVerified=@('Continue existing checkpoint','Load checkpoint from Pause','Settings and Return','Large text toggle and restore','Talk about third derivation step','End dialogue','Inspection Return','Persistent ResetPreview callback with actual initial-rotation baseline');
  explicitStateSetup=@('Pause()','OpenJournal()','Dialogue()','OpenObject(sensor_rack)','OpenObject(calibration_station)','OpenObject(handwritten_derivation)');
  keyboardSimulation=@{passed=$false;status='not_verified';observed='Pipeline simulate_key press returned success but Escape did not change Explore to Pause and DownArrow did not move the selection.';interpretation='Not evidence that the real user keyboard is broken; this route validates UI callbacks/state and layout, not hardware input or walking interaction.';failureEvidence=(Join-Path $full '037-response.json')};
  journal=@{source='Existing game evidence acquired by the authorized OpenObject UI-state setup; no synthetic text and no checkpoint save';
    contentHeight=$journalTop.snapshot.scrolls[0].contentHeight;viewportHeight=$journalTop.snapshot.scrolls[0].viewportLocalHeight;
    normalizedTop=$journalTop.snapshot.scrolls[0].position;normalizedBottom=$journalBottom.snapshot.scrolls[0].position;
    topImage=(Join-Path $full 'journal-with-real-evidence-1920x1080.png');bottomImage=(Join-Path $full 'journal-real-evidence-bottom-1920x1080.png')};
  manuscript=@{original=$original;corrected=$corrected.corrected;correctedMeasurementScope=$corrected.scope;correctedActiveRestored=$true};
  checkpoint=@{path=(Join-Path $project 'UserData\Saves\chapter1-checkpoint.json');sha256Before=$hash.sha256Before;sha256After=$hash.sha256After;unchanged=$hash.unchanged;neverClickedSave=$true};
  finalConsole=$console;finalEditorState=$editor;restoredSettings=$font;
  toastRegression=@{directory=$ToastEvidenceFolder;test='Real Continue creates restore toast; Present clears it; explicit view.Notify UI test in Inspect moves the toast above all active buttons.';
    evidence=@(if($ToastEvidenceFolder){Get-ChildItem -LiteralPath $ToastEvidenceFolder -Filter '*.png'|ForEach-Object FullName});
    noCheckpointSaveInvoked=$true;oldToastClearProof=if($ToastEvidenceFolder){Join-Path $ToastEvidenceFolder 'present-cleared-old-toast.json'}else{$null}}
  visualReview=@{paperContrastFixed=[bool]$PaperEvidenceFolder;notes='Final PNGs inspected in the tool viewer; root also reviewed the title/settings/HUD and inspection images. Measurements complement visual review.'}
}
$result|ConvertTo-Json -Depth 30|Set-Content -LiteralPath (Join-Path $evidence 'ui-validation-summary.json') -Encoding utf8
Get-Item -LiteralPath (Join-Path $evidence 'ui-validation-summary.json')|Select-Object FullName,Length

