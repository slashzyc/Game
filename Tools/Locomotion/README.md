# Real player-input driver

Use only on an exclusively owned, already-running Play session. This tool never starts Editor or Play, changes Phase/Model/position, invokes PlayerMotor.Tick, calls Button.onClick or ExecuteEvents. It queues real Input System device state and lets the existing player Update/UI module process it across frames.

```powershell
& .\Tools\Locomotion\Invoke-ChapterInput.ps1 -Operation snapshot
& .\Tools\Locomotion\Invoke-ChapterInput.ps1 -Operation key -Arguments '{"key":"Escape"}'
& .\Tools\Locomotion\Invoke-ChapterInput.ps1 -Operation hold -Arguments '{"keys":["W","LeftShift"],"frames":60,"settleFrames":24}'
& .\Tools\Locomotion\Invoke-ChapterInput.ps1 -Operation click-label -Arguments '{"label":"操作与设置"}'
& .\Tools\Locomotion\Invoke-ChapterInput.ps1 -Operation navigate-point -Arguments '{"x":-4.7,"z":7.1,"tolerance":0.23,"seconds":15}'
```

The external C# entry is `ChapterInputDriver.Run(string operation,string arguments)`, invoked through official Pipeline `script run`. The second argument is a JSON object serialized as a string. `snapshot` is read-only. `key` holds for 3 real frames by default; `hold` accepts key names, frames and settleFrames. `mouse-delta` accepts dx/dy and optional x/y. `scroll` uses x/y as the actual hover position and dy for wheel delta. `click-point` accepts x/y. `click-label` resolves a single active enabled TMP button, checks its visible viewport, then sends real mouse position/down/up; hidden buttons must be scrolled into view first.

`drag` accepts fromX/fromY/toX/toY/frames, e.g. 16. `pointer-sequence` accepts steps [{x,y,buttons:1,frames:2},...,{x,y,buttons:0,frames:3}]. Keep a complete gesture within one call: the finally block always releases devices. GameView coordinates use the bottom-left pixel origin. `snapshot.uiTargets` provides numeric rectangles for active drag/drop/click handlers; buttons are also listed. `navigate-point` steers with normal WASD relative to actual camera yaw; it returns arrived/blocked/timeout/phase_changed and never teleports. Use real door waypoints rather than asking it to pathfind through walls.

Input probes temporarily set AllDeviceInputAlwaysGoesToGameView / IgnoreFocus properties and restore them in finally; they do not replace the InputSettings object. Auto-refresh is temporarily inhibited during the cross-frame operation and always balanced afterward. Owner must enable Run In Background and normal auto-tick for the session. Input samples include actual displacement speed, animation Speed, feet, grounding, camera distance/obstruction, actions and footstep events. Each invocation is saved under Evidence/Locomotion/Input. New Game/Save/submit buttons are not automatically selected; route owners remain responsible for their intended actions and checkpoint backup policy.

Initial actual keyboard evidence: Evidence/Locomotion/keyboard-frame-probe.json. Old same-command down/up plus InputSystem.Update failed to affect LabSession's later WasPressedThisFrame; cross-frame events passed Escape, Tab, W, Shift+S, E, DownArrow and Enter. This is an Input System event-to-game test, not a claim of physical OS keyboard use. A first exploratory replacement of the default InputSettings caused an Editor lifecycle assertion; its cause is documented, and the project was restarted before the follow-up locomotion run. The final driver never replaces that object.
