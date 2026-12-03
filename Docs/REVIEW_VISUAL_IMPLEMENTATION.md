# R03 / R05 / R06 / R14 implementation and Windows r4 visual verification

Current status: Windows candidate review-20261203-r4 has been visually reviewed using six actual office quality/resolution frames and twelve A/B/C projection frames. The office two-line card and all seven projection lines are readable at 720p/1080p, including 50% low-resolution mode, in the cited normally reachable views. See [the complete scoped image record](D:/UNITY/SecondPersonUnity/Docs/REVIEW_OFFICE_COMPARISON.md) for every screenshot and the preserved earlier failures. This is visual evidence, not a blanket six-room score or native-keyboard claim.

## Preserved direction

The existing six-zone research institution keeps its cool gray structure, restrained blue-green instruments and warmer office task light. The existing low-resolution render options remain in place. No character designs, narrative conditions, interaction anchors, collision, saved state, camera controls or import source textures are changed by this migration.

## Changes and rationale

| Review item | Existing source evidence | Implemented change | Required runtime verification |
| --- | --- | --- | --- |
| R03 office board | Four long lines shared a 0.74 x 0.55 m space on cork, with light text and nearby notes | A central 0.80 x 0.70 m paper card occupies the gap between existing notes. The Windows r1 720p/50% capture showed the three-line version was still too small. The final migration uses only two large lines, 第三步 / 待复核, fitted to the same card; r4 all six office captures pass short-title readability. Original manuscript and inspection text are retained | Normal third-person view, low/native at 720p/1080p; verify no pinboard memo or light occludes the card |
| R03 signs | Code plus long room names competed for a 0.93 x 0.20 m area | The existing plates retain room code but use shorter names, centered high-contrast text with a 0.96 x 0.21 m fit | Approach each door from normal corridor distance; no close diagnostic camera |
| R03 other boards | Maintenance/archive boards used four lines in central strips | AllRooms uses short two-line labels (维护记录 / S-17; 范围边界 / 待核对). The detailed zero offset, correction and temperature range remain in their existing inspection UI. Dynamic notices remain unchanged. Projection typography is handled separately in the R14 revision below | Verify plate fit/notes/readability; complete information remains in interaction UI |
| R05 grounding | Light bias was written on Light, while UniversalAdditionalLightData defaults to pipeline settings; pipeline normal bias is 1 | Shadow lights explicitly use their local bias: depth 0.025 and normal 0.10 (task light 0.06), with 512-pixel shadow tier | Normal views of shoes/table/chair legs; check for acne and excessive detachment |
| R05 office layers | Two 3.6-intensity ceiling spots, 6-intensity window spot, 1.5-intensity unshadowed point task light | Office ceiling reduced to 2.6 and less yellow; window 6.4; task lamp becomes a 2.1 spot aimed at the manuscript surface; restrained door-side fill helps faces | Paper must retain texture; faces remain readable on both sides; no whole-frame brightness solution |
| R05 whole scene | Renderer had no ambient-occlusion feature | AllRooms adds existing URP SSAO with intensity 0.70, radius 0.20 m, 8 samples, full resolution and bilateral blur; room fills and slightly lower hemispheric fill | Actual frame-time A/B and normal camera contact shadows; build shader support |
| R06 wood | CH_Oak has high-amplitude warped grain and normal map | Persistent variants use a constant BaseColor with no main BaseMap, and existing SP_Wood as a restrained URP detail-albedo layer (_DETAIL_SCALED): floor strength 0.18, furniture 0.26. Furniture/floor keep distinct UV scale and roughness; mismatched grain normals are removed. The intermediate direct-texture replacement still produced distracting repeats and is not the final material solution | Normal low/native desk and floor views: texture does not dominate paper or cause distracting repetition |
| R06 other surfaces | Similar bump strength was applied across plaster, carpet, fabric and terrazzo | Scene variants reduce bump and define distinct roughness; terrazzo uses wider texture repeat | Surface distinction and moire in movement; no import recipes changed |


## Camera and prompt coordination

The separate camera/UI revision now uses shoulderOffset 1.0 m, pivotHeight 1.42 m, distance 3.05 m and defaultPitch 20 degrees. Its look point moves laterally with the shoulder; R explicitly restores the authored view, while UI return keeps the selected orientation. The selected manuscript has a paper-linked diamond and the action label `E 查看手写推导`.

The normal-view office comparison found the 0.55 m shoulder variant still hid almost all of the manuscript and placed the diamond on the player's back. The 1.0 m / 20-degree view reveals most of the paper and associates the marker with it. This observation covers the cited standing office views only. The final r4 office frames confirm this marker association and two-line board readability at 720p/1080p in all three quality presets. Dynamic collision, marker switching and attachment motion use their own acceptance evidence.
## Running the migration

The root developer owns Unity execution. Compile `Assets/SecondPerson/Editor/ChapterReviewVisualPolish.cs`, then run the external script `Tools/Art/PolishReviewOffice.cs` against the existing ChapterOne scene in edit mode:

- `Ready()` explains scope.
- `Run("OfficeOnly")` applies the representative office pass without global render changes.
- `Run("AllRooms")` extends the same vocabulary and adds global contact occlusion.
- `Inspect()` lists card counts, text positions/bounds and light parameters. It is structural evidence only.

Each invocation stores previous Scene/Prefab/Renderer/Volume and existing Review materials under `Evidence/ReviewVisual/<UTC>-<mode>/Before`, then writes a `visual-migration.json` before/after report. Saving the prefab first prevents duplicate newly inherited cards or fills in the scene. Repeated runs use stable object names and shared material asset paths.

`ChapterWorldBuilder` and its source backup call the same implementation before saving, preserving the result on a future rebuild. No full scene rebuild is needed for this revision.

## Ownership

- Added `Assets/SecondPerson/Editor/ChapterReviewVisualPolish.cs` and `.meta`.
- Added `Tools/Art/PolishReviewOffice.cs`.
- Added one shared-call line in `Assets/SecondPerson/Editor/ChapterWorldBuilder.cs` and `Tools/Art/ChapterWorldBuilder.body.cs`.
- The edit-mode migration creates `Assets/SecondPerson/Generated/Materials/Review/*.mat`, scene paper cards/fill lights, and (AllRooms only) one renderer SSAO feature.

## Technical sources checked

- Local URP 17.3 implementation: `Runtime/UniversalAdditionalLightData.cs`, `Runtime/RendererFeatures/ScreenSpaceAmbientOcclusion.cs`, `Runtime/ScriptableRendererData.cs`.
- Unity 6000.3 Light.shadowNormalBias documentation: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/light/shadownormalbias
- Existing `ChapterWorldBuilder`, `LaboratoryWorldUiPolish`, `ArchitecturalMesh`, material texture generators and material source manifest.
- Existing `Docs/VISUAL_REVIEW.md` and `Docs/MOVEMENT_AND_VISUAL_DIRECTION.md` establish the project's palette, low-resolution realism and historical evidence boundaries.

The source review confirms parameter names and asset references. The linked record now includes the r4 Windows frames actually reviewed, while preserving Editor history. Independent operation, continuous movement, timing, memory and audio are recorded in [the final acceptance report](D:/UNITY/SecondPersonUnity/Docs/REVIEW_FINAL_ACCEPTANCE.md). No screenshot is used as performance or audio evidence.

## R14 final projection typography and evidence

The state-aware world slide remains seven lines: report version, two short claim/scope lines, actual support count, actual limitation count, responsibility, and the review-terminal entry for the complete report. A discloses system-provided derivation and delegated responsibility; B names the calibrated repeated experiment and limits responsibility to this run; C preserves reservations, original materials and delayed personal signature. The full report and eligibility rules are unchanged.

Shorter wording alone did not enlarge the text: the r3 fit remained characterSize 0.01459 because seven-line height was the limiting dimension. Windows r3 720p/50% still failed reliable responsibility-line reading. The final projection-only setting is FontStyle.Bold and lineSpacing 0.75, with matching Bold atlas requests. In the unchanged 2.56 x 1.42 m box, the recorded scene and prefab characterSize becomes 0.01857, approximately 27.3% larger. Normal player mouse rotation from the reachable side position keeps the shoulder outside the text; no HUD/character hiding or diagnostic camera is involved.

[Actual migration report](D:/UNITY/SecondPersonUnity/Evidence/ReviewVisual/20261203-095637-836-AllRooms/visual-migration.json) records the before/after size. [All twelve r4 A/B/C screenshots](D:/UNITY/SecondPersonUnity/Docs/REVIEW_OFFICE_COMPARISON.md) were opened and visually checked. At 720p/50% and the other three combinations, all seven lines can be read and remain unobscured. Route A shows revision 10, support 2/limitations 2; B revision 10, support 1/limitations 3; C revision 6, support 0/limitations 1. The route driver separately compares these values against the actual submitted state.

`ChapterFlow.ProjectionSummary` and `ProjectionFitSample` own the short state-aware content. `ChapterReviewVisualPolish.PolishProjection` supplies the typography for existing scene/prefab migration and future generator runs; both generator sources already reference the shared fit sample and call Apply. The legacy projection-only `Tools/Art/PolishProjectionText.cs` also uses Bold/.75 and refreshes the font atlas material, so it cannot restore the earlier thin seven-line layout accidentally.

## Final visual scope

- Office: six actual r4 720p/1080p x 50/75/100 frames were reviewed. Two-line board, manuscript-linked marker, restrained wood/floor texture and the warm task-light focus pass in those normal views.
- Projection: all twelve r4 A/B/C x 720p/1080p x low/native frames pass readability in the recorded normal views.
- People: r4 normal director/assistant/reviewer dialogue and frontal player exploration frames show visible eyes, attached eyewear/badges and readable faces without the other character's shoulder covering them. Director remains softly shadowed; this is not a claim that static frames validate moving attachments or speech/listening animation.
- Signature: both r4 A/B 1080p native peak frames show the hand/fingers on the paper within its bounds and no visible hand-through-table. The fine pen grip/tip is not clearly distinguishable and is not certified from these frames.
- Other-room overall ratings, all-sign distance matrices, performance and sound are outside this image review. See the final acceptance report for separately observed results and remaining limits.

The reviewed r4 Assembly-CSharp.dll SHA-256 is `0342A0D7BD5ACF1351DC70E0F5E2C4A99B3B79C6007E7BD800E0F9F47E7B7B29`.