# Real Unity UI validation tools

All tools and evidence stay under D:\UNITY. Nothing here is imported into Assets or built into the game.

Run-UiValidation.ps1 defaults to preparation only. After the owner starts Play on the target project, at Title, use:

```powershell
& 'D:\UNITY\SecondPersonUnity\Tools\UiValidation\Run-UiValidation.ps1' -Run -FirstScreens
# Full non-destructive route, when explicitly handed the Editor:
& 'D:\UNITY\SecondPersonUnity\Tools\UiValidation\Run-UiValidation.ps1' -Run
```

Prerequisites: official CLI wrapper configured, Pipeline 1.0.1 imported, ready Editor, root-owned unpaused Play, active player loop, existing checkpoint. This script never launches/stops Editor or Play. It asserts Title and a real save. The owner enables temporary auto-tick / Run In Background before calling it and restores them after.

The C# helper is compiled in memory with `script run`, scoped to the Editor. It uses Unity 6.3 public PlayModeWindow.SetCustomRenderingResolution, then waits for at least three player frames and measures both GameView resolution and Screen dimensions. Screenshots use Pipeline `capture game_view --source screen`, reading the actual composited GameView texture without changing keyboard focus. Capture dimensions alone are not used as proof of layout resolution.

FirstScreens covers Title, Settings, settings scroll, large text and Return in 1920x1080 and 1280x720. Full route also uses the actual Continue and Load callbacks, Input System Escape for Pause and Tab for Journal, and returns to Title. It never clicks New Game, Save, Exit, research actions or doors. It checks the checkpoint SHA256 after the suite. Font is toggled twice and restored normally; if interrupted during the temporary large-text step, restore the original setting before handing back the Editor.

Button validation invokes the real active/interactable uGUI Button.onClick; it verifies callback/state behavior, not pointer hit testing. Keyboard scroll is separately injected through the installed Input System API. The helper's optional pause-setup operation is a labeled reflection-based state setup fallback, not keyboard-input evidence. No narrative or NPC state is fabricated. Available legal interactions at the player's real position are recorded to support later input-driven Inspect/Dialogue checks.

Every capture has JSON metrics: phase, frame count, actual sizes, TMP text boxes, preferred size, isTextOverflowing / isTextTruncated, scroll viewport/content dimensions and active button bounds. Preferred-size warnings require visual review; scroll content outside its viewport is expected when it can be scrolled. Measurements cannot establish visual quality on their own. The tool keeps a console cursor and reads new errors, never clears Console. All CLI results and stderr are preserved in a timestamped Evidence/UI folder.

## Executed so far (2026-12-01)

- External helper compiled in the live Editor via script run --dry-run, no diagnostics.
- FirstScreens completed at Evidence/UI/20261201-140743. Eight original PNGs (both resolutions), actual layout sizes matched, real settings/large-text/return callbacks worked. No new console errors, no save-content change.
- Review found off-screen title footer on the first layout and text-box height warnings. Root is fixing them. This first set is baseline evidence, not a final acceptance claim.
- A full follow-up was stopped at root's request during settings, before Continue. It is incomplete. Play was stopped, standard text restored, Run In Background restored to project false, and temporary auto-tick disabled. The prepared keyboard-scroll addition has not run yet.

Docs used: official unity-cli SKILL.md; references/integration-advanced.md, playmode-verification-loop.md; Pipeline 1.0.1 Documentation~/commands/scripts.md, capture.md, editor-lifecycle-and-observability.md, runtime.md. CLI command schema was also read from the live Pipeline. Script eval/run timeout units are seconds.

Second-round scope: root additionally authorized explicit Dialogue() and OpenObject(sensor_rack/calibration_station) state setup for UI validation. Capture filenames identify this setup; these checks do not prove walking or spatial interaction. Long text is the game's existing “谈谈第三步推导” callback, no fabricated narrative. Inspection checks use existing 768x768 render textures and persistent ResetPreview binding; a deliberate preview rotation is followed by the real Reset button and an angle assertion. No research action or checkpoint save is invoked.

## Final executed result — 2026-12-01

Authoritative report: `../../Evidence/UI/ui-validation-summary.json`.

The selected final set contains 12 PNGs with actual GameView = Screen = PNG dimensions, measured frame advancement, and zero measured layout issues. The wider callback/state route produced 32 earlier captures, followed by targeted fixes. Final native sizes are 1920x1080 and 1280x720. The checkpoint SHA256 is unchanged. Console error count is zero. Editor is left ready/stopped, scene saved (sceneDirty=false), standard text restored, temporary background/auto-tick disabled.

CLI `runtime simulate_key press` did not advance the game's keyboard behavior in this session. The old Run-UiValidation.ps1 keyboard route is retained as a diagnostic artifact; do not treat its keyboard step as passed. The completed flow used Continue-UiValidation.ps1 plus Final-UiValidation.ps1, Paper-UiValidation.ps1 and Toast-UiValidation.ps1 with root-authorized, explicitly named state setup. These retained scripts document the actual sequence; Continue-UiValidation.ps1 and Final-CoverCapture.ps1 point at historical evidence directories and should not be blindly rerun over the preserved evidence. Use the reusable SecondPersonUiProbe.cs entry points with a new evidence directory for future work.

Final screenshots: `Evidence/UI/20261201-142652` contains the latest title and well-lit paper/calibration previews; `Evidence/UI/20261201-142312` contains the other final menu/HUD/dialogue views; `Evidence/UI/20261201-143035` proves the real Continue toast, clearing it when opening Inspect, and an explicitly labeled UI-only Notify positioned above all action buttons. No checkpoint save was invoked. Original and corrected page text each fit within the measured 0.252 x 0.36m safe region and sit 1mm above the paper. The corrected page was temporarily activated only for geometry measurement and restored afterward.
