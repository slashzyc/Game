# 2026-12-03 review completion — active execution record

> 2026-12-03 更新：下文保留较早阶段的实际记录；本轮 R01–R15 修改、最终 Windows 包和验收边界以 [REVIEW_FINAL_ACCEPTANCE.md](REVIEW_FINAL_ACCEPTANCE.md) 为准。旧记录中的“待验”或“未实现”不代表此后的最终状态。

Scope: all R01–R15 from the user review, on branch `codex/chapter1-review-completion`, baseline `b89941b1cadd72bd661d73634a088a03073c4328`.
All new assets, temporary files and evidence remain under D:/UNITY. User saves were copied and hashed at `Evidence/ReviewCompletion/20261203-080246/protected-saves.json`. Testing uses explicit named save and settings profiles. No direct story callbacks, state edits, position changes or diagnostic close cameras count as normal gameplay proof.

## R01 native input
Previous task established user-reported physical keyboard response and same-process physical Tab/S diagnostic events. CUA keyboard events did not reach Unity while physical input did. Product bindings remain intact. This does not establish every key/focus combination in the final package.

## R02–R09 office and controls
Implemented: explained direct quality choices, separate persisted settings, sensitivity/Y inversion/R or middle-click reset, separate audio values, window/display controls, shadow preference applied to URP, target marker and verb prompts, office short paper card/signs/material/light migration.
Baseline captures from normal keyboard navigation and mouse look: `Evidence/ReviewCompletion/20261203-080246/Baseline/office-{50,75,100}.png`.
OfficeOnly first comparison: same folder `OfficeOnly/`. Scene position differs by about 0.12m after normal stopping; camera yaw=0, pitch=12, output1920x1080. This limitation is recorded rather than calling them pixel-exact.
The first wood replacement still appeared too strong; subsequent material adjustment uses the existing URP scaled detail-albedo layer to lower grain contrast without replacing source texture pixels. Final captures pending.

## R10 checkpoint recovery
Implemented explicit, validated backup recovery with original damaged bytes preserved; no silent reset/new-game. Actual Unity JsonUtility/filesystem test: 11 cases,65 assertions,0 failures, `Evidence/R10/unity-20261203-0822`. UI/restart acceptance pending.

## R11–R14 characters, actions and projection
Actual normal-input 20-second Editor recording before new support solver: `Evidence/Recordings/SecondPerson_GameView_20261203_082225_480.mp4`. Fixed30fps recording, not performance data. Short directional input still showed center-based turning; foot-only support solver now being integrated, using actual shoe mesh sole calibration. Current signing/projection/attachment changes still require final normal view and route checks.

## R15 final package
Building an explicit opt-in local acceptance harness to run normal virtual InputSystem keys/mouse through the final Windows package, with isolated profiles, actual frame-time and memory collection, screenshots and actual process restarts. This is engine virtual input, never reported as native OS keyboard testing. It cannot write user profiles. Final build/routes/performance/audio results pending; historical pass is not transferred.