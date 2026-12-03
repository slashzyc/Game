# Windows r2 acceptance follow-up

## B report shelf wheel overshoot

Evidence: `Builds/ReviewRelease/review-20261203-r2/Evidence/Acceptance/acceptance-r2-b/20261203-093954-451-B/Reports/report-20261203-094217-895/result.json`, plus `02-failure.png` in that directory.

B reached the report workspace through the ordinary route. Its draft contained derivation_gap, operation_trace, local_trial and boundary_limit; the next requested card was sensor_error. The report had not submitted and outcome was None. Its isolated resources were 2 time slots and 1 sample.

The acceptance driver sent alternating raw wheel deltas down to its old hard minimum of +/-4, then repeated those directions until its 40-attempt limit. The normal UI did scroll: the screenshot shows a different portion of the acquired-material shelf. This is an automation reachability failure, not evidence that the game cannot scroll to the card.

The installed Input System normalizes a default wheel tick to 1, and InputSystemUIInputModule converts to its 6-unit uGUI tick convention. The authored report ScrollRect sensitivity is 36. In this configuration, a minimum raw delta of 4 requests approximately 864 canvas units, exceeding the observed 654.7-pixel shelf viewport. That explains the alternating overshoot. The old Win32-style 120 starting value was inappropriate for these engine virtual events. The old evidence did not record each target rectangle, so the unit calculation is a source-supported diagnosis; the new run records geometry to verify the actual response.

The acceptance-only correction starts at a raw delta of 1 and permits halving to .015625 after a reversal. It observes .12 seconds after a wheel event, then records the viewport, target before/after bounds, raw delta, ScrollRect sensitivity and normalized position. It still requires the target center inside every containing viewport and still performs an ordinary pointer click or drag. No scroll property, callback, Model, Phase or transform is written by the driver. The same failed run remains preserved. r3 runtime retest is required.

## A normal-view visual observations

r2 A passed engine-virtual input and reached DelegatedSignature at 09:37:58 UTC. This does not verify native physical keyboard input or close the visual checks below.

- Director and player face one another in the 1080p normal dialogue shot. Director facial detail is too dark under the existing 50% reading shade. The parent is applying a Dialogue-only shade adjustment; global lighting stays unchanged.
- The 1080p signing peak shows the hand over and in contact with the paper, without the previous hand-outside-paper pose. Fine pen grip/tip detail is not resolved enough to claim a refined pen-tip acceptance.
- The four projection settings were actually captured. At all four settings, the player still covers the lower three lines. At 720p/50%, the long upper claim is also too coarse to read reliably. The successful route assertions do not make these visual checks pass.

The next candidate keeps the normally reachable side position and turns the actual mouse view 25 degrees left of the projection target. The world summary remains seven lines: report version, two short claim/scope lines, actual support count, actual limitation count, responsibility and the full-report entry. The complete report and responsibility definitions remain in the existing clear UI. The scene/prefab migration re-fits the short summary to the same 2.56 x 1.42 m screen and records the old/new character size. New Windows screenshots are required before readability is marked passed.