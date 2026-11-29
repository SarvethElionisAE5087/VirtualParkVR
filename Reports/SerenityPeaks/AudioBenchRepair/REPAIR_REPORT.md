# Audio and bench repair — 4 November 2026

Project: VirtualParkVR, Unity 6000.5.10f1, URP 17.5.0, XR Interaction Toolkit 3.5.1.
Main scene: `Assets/VirtualPark_Main.unity`.

## Findings and changes applied

- **Confirmed audio fault:** Unity Editor's global audio mute was enabled. The project audio system, player listener and existing clips were present. Disabled Editor mute. Measured listener output changed from effectively zero to a nonzero audio signal. This is DSP measurement, not confirmation of sound from the computer's physical speakers.
- **Confirmed input configuration defect:** the Park interaction asset was enabled only partially by the interaction coordinator. Its custom simulator Height and StopManipulation actions were disabled at runtime. Added the existing `ParkInteractions.inputactions` asset to the existing XR Origin's `InputActionManager`. Removed the coordinator's separate action-map enable/disable ownership. The input manager now owns the asset for the rig's lifetime, including sitting and coordinator disable/re-enable.
- No rigs, scenes, AudioSources, clips, packages, mixer assets, environment assets, seating geometry or locomotion providers were added or replaced. The existing welcome-chime script adds its own source at runtime: 16 saved sources become 17 during Play Mode. Exactly one active listener remains on the existing XR camera.
- **Bench diagnosis remains qualified:** the original intermittent exploration failure was not reproduced conclusively. Five unoccupied benches passed the baseline repeated-input test before changes. The configuration defect above is repaired; the final focused-input regression passed. This does not establish that the input ownership defect caused the user's original bench symptom.

## Changed project files

1. `Assets/Scripts/Interaction/ParkInteractionCoordinator.cs` — input lifetime ownership moved to the existing manager; interaction cleanup preserved.
2. `Assets/VirtualPark_Main.unity` — one added reference in the existing InputActionManager's action asset list (now two assets).
3. Editor audio mute set to false (an Editor setting, not an added runtime unmute script).

New diagnostic scripts are under `Tools/AudioBench*.cs` and `Tools/BenchGazeDiagnosis.cs`, outside Assets. They are not part of a player build. Diagnostic results are in this report's directory.

## Verification actually performed

| Check | Result and scope |
|---|---|
| Unity compilation | Completed without C# errors after project changes. |
| Missing scripts/references | 0 missing script components and 0 detectable broken serialized references in the active main scene, checked in Edit and Play modes. Optional null references are not classified as broken assets. |
| XR/listener preservation | One XR Origin; one active AudioListener on its camera. Listener also checked while seated. |
| Baseline bench test | 31/31 checks; five free benches, two sit/stand cycles each, plus disabled-seat cleanup. |
| Post-exploration bench test | Final focused-input run: 35/35 checks, including ten sit/stand cycles, disabled-seat cleanup, coordinator disable/re-enable, another sit/stand and listener continuity. Uses queued E key events, not direct calls to TrySit. Tracking was temporarily disabled for deterministic bench viewpoint placement and restored. |
| Simulator exploration | 185.9 seconds, about 453.9 metres across 15 forward/back entrance-trail laps; 554 footstep triggers. Existing XR simulator and movement provider, tracking enabled; local head translation unchanged and no fall observed. This samples the entrance route, not every park path. |
| Environmental audio | 8/8 isolated near/far listener-output checks: pine wind, fountain, south river, bridge river, two bird emitters, garden conversations and waterfall. All generated nonzero near output and zero measured distant output. Intermittent calls were made due for testing; existing playback code performed them. |
| Action audio | Ball collision sounds and swing-motion creaks generated output nearby and attenuated at distance. Moving child produced reused footfall audio. One listener throughout. |
| Final Console | No reported runtime errors or compilation errors. Simulator haptic-capability warning remains; no physical controller is attached. |
| Scene restoration | Exited Play Mode. TrackedPoseDriver and simulator restored enabled. Saved scene and a fresh serialized copy of the live Edit Mode scene were byte-equivalent apart from no differences (text comparison: zero diff lines). |

Some diagnostic attempts were **not passes**: the first exploration run had no movement while Game view lacked focus (`exploration-unfocused.json`). A later bench attempt missed five queued E presses (`input-afterwalk-attempt.json`); the actions produced no performed events for those presses. Explicit Game view focus before each test key resolved that test-delivery failure (`input-qa.json`). Native automated keyboard injection also failed to produce an action event (`native-sit.json`), so it is not counted as a manual keyboard pass. These results are retained rather than hidden. The earlier `Reports/SerenityPeaks/Stabilization/simulator-walking.json` was rerun during diagnosis and now contains that failed unfocused attempt; use this directory's focused `exploration.json` for the new movement evidence.

## Run and check on your computer

1. Open `Assets/VirtualPark_Main.unity` and enter Play Mode. Click inside **Game view** so keyboard input goes to the game. Ensure the Game view speaker/mute control is unmuted.
2. Use the existing controller/thumbstick simulation workflow: select the left controller with **T** and use **WASD** with Primary 2D Axis selected. T is a toggle; avoid repeatedly toggling it. The simulator UI shows the selected device. U returns to body/FPS manipulation; it is a different mode from controller locomotion.
3. Approach an unoccupied bench within its interaction range, face it and wait for the prompt. Press/release **E** to sit; after the smooth transition, press/release **E** again or **Esc** to stand. Repeat at another bench after walking. Two benches are occupied by NPCs and intentionally unavailable.
4. If keys do nothing, click Game view again. If the prompt is absent, check that the bench is free, nearby and in view. Report the bench name and whether movement still works if failure persists.
5. Listen near the river, fountain, trees and garden conversations, then move away. Walk on a path; approach the playground and listen for ball impacts/footfalls. Speaker audibility, output-device routing and subjective mixing still need your listening check.

## Assets and remaining limitations

Existing river, wind, bird, conversation, gravel/timber footfall, ball impact, swing creak and UI-feedback clips were preserved. Fountain/waterfall currently reuse the river clip. No mixer asset exists. Dedicated animal barks/calls and recorded character greeting/dialogue voices are not present in the inspected configuration; unmuting cannot restore recordings that were never assigned. No clips were downloaded or invented as completed assets.

No physical VR headset/controller, built-player, full-park traversal, or hardware performance test was performed. UI click/welcome-chime assignments were audited but were not included in the isolated playback measurements above. Native keyboard and physical-speaker confirmation remain manual checks. The original intermittent bench complaint remains unconfirmed beyond the successful focused regression; do not label it definitively resolved without reproducing the user's workflow successfully.

## Backup

Recoverable pre-change archive: `Backups/SerenityPeaks-20261104-AudioBench/before.zip` (68 entries; ZIP integrity verified).
SHA-256: `B33D184C7BFEBD98A230425A1324D9A3EF97CC152F3ACDB6E68F3F31FB1E6EA0`.
`restore-map.json` next to the archive maps ZIP entries to their original project paths. Inspect and restore selected files with Unity closed if rollback is needed; preserve newer work. No Git repository was available.

Next priority: confirm actual speaker sound and repeated E sit/stand after your normal simulated-thumbstick exploration. If it fails, capture the affected bench name, Game view focus, whether E works elsewhere and whether the bench says Occupied, so the remaining fault can be isolated without rebuilding the project.
