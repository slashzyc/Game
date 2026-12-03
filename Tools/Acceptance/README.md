# Windows standalone acceptance

This module is dormant during ordinary startup. It creates virtual keyboard/mouse devices only when all three explicit arguments are supplied and both profile IDs begin with `acceptance-`:

```
SecondPerson.exe -chapter-acceptance A -save-profile acceptance-final-a -settings-profile acceptance-final-a
SecondPerson.exe -chapter-acceptance B -save-profile acceptance-final-b -settings-profile acceptance-final-b
SecondPerson.exe -chapter-acceptance CPrepare -save-profile acceptance-final-c -settings-profile acceptance-final-c
SecondPerson.exe -chapter-acceptance CFinish -save-profile acceptance-final-c -settings-profile acceptance-final-c
SecondPerson.exe -chapter-acceptance Office -save-profile acceptance-final-office -settings-profile acceptance-final-office
```

Run these as separate foreground Windows processes from the same final build. CPrepare exits after saving a partly arranged report. CFinish must launch the same executable again with the same profile pair. The module does not launch other processes or expose a network service.

SettingsPrepare / SettingsFinish / SettingsVerifyOn and RecoveryPrepare / RecoveryFinish are implemented by AcceptanceSettings. Their profile pair must similarly be kept across actual process restarts.

Output: `<build folder>/Evidence/Acceptance/<save profile>/<UTC>-<mode>/`. Main files are `acceptance-summary.json`, route `result.json`, `frame-times.json`, `memory-samples.json` and actual composed screenshots. `Resume/` holds only cross-process test comparisons. Product checkpoints and preferences resolve through their existing profile-aware APIs.

## Evidence boundaries

- This is **engine virtual input**, not native Windows or physical-keyboard verification.
- UI interactions use virtual MouseState/KeyboardState events, frame boundaries, existing UI raycasts and the normal player loop. No button callback invocation, Model mutation, Phase assignment or player teleportation is used.
- Collision navigation only reads physical colliders to plan waypoints. The existing controller still walks every route segment via WASD. Unreachable points, wrong phases and stalled movement fail; success thresholds are not silently widened.
- Timings use elapsed wall-clock time between actual Player Update frames. Video frame rate is not a performance metric. CPU/GPU timing is auxiliary; zero means the platform did not supply it. Screenshot/planning instrumentation is marked separately. Memory samples include Unity allocation/reservation, managed usage and process working set.
- A/B verify their respective signature contact frame and one ending commit. C verifies no signature-contact phase, no contact peak, a blank signature line and one Reserved ending commit.
- B deliberately keeps one biased single scan before calibration, then performs a calibrated repeated scan. It verifies repeated confirmations, calibration without a second charge, preserved historical conditions and insufficient-resource feedback through actual UI.
- All three report routes test invalid overclaim, explicit responsibility, card placement by click/drag, submission, draft invalidation, resubmission and cancellation of the final confirmation before the actual ending.
- Screenshots and recorded hand joints are evidence for a human visual review; neither alone certifies natural movement, finger contact quality, readability or audio listening.

Failures release/remove test devices, write the observed state and exit with code 1. Invalid startup arguments reject the test before creating devices (code 2). Ordinary user files are read only for before/after integrity hashes. Never claim passed before the final build actually executes the route and its evidence is reviewed.

The root developer owns Unity compilation and execution. No acceptance test was run merely by installing these files.