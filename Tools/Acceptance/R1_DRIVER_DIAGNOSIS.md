# Windows r1 acceptance driver corrections

Source build: `Builds/ReviewRelease/review-20261203-r1`. These findings distinguish a test-driver mistake from a confirmed product fault. The corrected routes have not passed a new Windows run merely because this document exists.

## Office: the held key ended before the turn could finish

Evidence: `Evidence/Acceptance/acceptance-r1-office/20261203-090205-188-Office/result.json` beneath the r1 build.

The 24 W samples occupied 0.139345 seconds at about 165 fps (sample dt approximately 0.00605454 s). All 24 samples reported TurningInPlace. Body yaw moved from 221.22 to 194.16 degrees while the desired camera-relative direction was 95.83 degrees. The existing player controller has a 0.26-second minimum planted turn and continues turning until its support/heading condition is met. The input action received W, the phase stayed Explore and every collision flag was Below, with no side collision. The test released W before the supported turn could complete; displacement was only 0.000734 m.

The preceding navigation also returned while actual planar speed was still 0.4815 m/s. Its 10-frame stop interval was only about 0.061 s at this frame rate.

Fix: movement probes use an explicit two-second real-time hold. Neutral settling now requires actual speed below 0.025 m/s and no turn-in-place state for 0.12 continuous seconds, with a 2.5-second failure timeout. Navigation retains the existing destination tolerance. W/A/D/S probe the same clear office aisle through real camera-relative mouse/keyboard input. The existing displacement threshold (>0.10 m) and fast-versus-slow threshold (>0.10 m/s) remain unchanged. The test changes no product controller parameter or state.

Camera aim now allows 0.5 real seconds for the existing follow camera to settle. Dialogue screenshots wait 1.5 real seconds for the authored character turn. UI press/release frame barriers remain frame-based because they test event processing, not a physical action duration. Screenshot waits already check file completion against an eight-second deadline. Fixed 300-frame performance samples remain explicit sample counts, not claims about wall duration.

## B: the visible default was repeated sampling

Evidence: `Evidence/Acceptance/acceptance-r1-b/20261203-092227-390-B/result.json` and that profile's checkpoint beneath the same r1 build.

The configuration page explicitly showed core range, repeated scanning (3 repeats), and a cost of 2 research slots / 2 samples. The first confirmation changed resources from 6/4 to 4/2 and created one experiment. A second pointer click left resources at 4/2 and did not create another experiment. The saved record has Sampling=Repeated, TimeCost=2, SampleCost=2, Repeats=3 and WasCalibrated=false. The product did not charge twice. The driver incorrectly expected a single scan costing 1/1; the source default is SamplingPlan.Repeated.

Fix: before the first run, the driver uses visible UI buttons to explicitly choose core + single and verifies the resulting displayed choice. After calibration it explicitly chooses core + repeated. It retains the intended resource-count assertions and old-bias preservation checks. No sampling field or model state is assigned by the driver.

## Additional normal-input coverage

- B visits the assistant through E, captures the ordinary conversation and third-step subpage, then exits through the visible button; this conversation must consume no research resources.
- A starts the actual signing Action, presses Escape before commit, verifies Pause + no outcome + a blank signature, resumes and reopens the table/report, then performs the one actual committed signature.
- The submitted projection is captured through the normal settings UI at 720p/1080p and low/native presets. A/B character and signature images use 1080p native via the same UI. The current isolated profile remains independent of user preferences.

Offline compilation of the corrected runtime/acceptance sources succeeds with the existing Newtonsoft/netstandard compatibility warning. Unity scene migration, a fresh build and the actual Windows reruns are still required. Old r1 failures remain preserved as evidence.