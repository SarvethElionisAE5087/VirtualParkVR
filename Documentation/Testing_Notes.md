# Testing Notes

These notes summarize existing project evidence and state what remains unverified. They do not claim a completed standalone build or headset test.

## Recorded Unity Editor checks

- Phase 6 report documents selected environment-route collision probes, dialogue/journal/fountain input and UI checks, butterfly behaviour, integration and action-audio checks, plus saved-scene review. See `Reports/SerenityPeaks/PHASE6_REPORT.md` for individual counts, evidence files, corrected test-harness issues, and limitations.
- Final stabilization reports gravity/grounding, movement, bench, ball, swing, weather, signs, audio and integrity checks. It records zero missing scripts and broken serialized references in the audited saved scene. See `Reports/SerenityPeaks/FINAL_STABILIZATION_REPORT.md`.
- The November 2026 repair session inspected the active main scene, confirmed the single XR Origin and camera listener, and passed focused queued-input bench checks, near/far ambience output checks, and ball/swing/footstep audio checks. It also records failed unfocused-input attempts and the exact bounds of the checks. See `Reports/SerenityPeaks/AudioBenchRepair/REPAIR_REPORT.md` and adjacent JSON evidence.

These are Editor-driven tests of selected systems; their details and timestamps remain in the source reports. Some checks temporarily positioned the existing Origin or isolated existing sources and restored scene state afterward. A simulated test is not a manual controller or headset rehearsal.

## Not verified

- Standalone player build.
- Physical OpenXR headset/controllers or comfort/performance on a target VR platform.
- Formal minimum hardware or stable headset frame rate.
- Full manual route coverage through every park area.
- Physical speaker audibility/output routing on another computer.
- Long-duration soak testing beyond the stated report windows.

## Reproducing basic desktop checks

Open `Assets/VirtualPark_Main.unity`, enter Play Mode, click Game view, use the XR Device Simulator overlay to target the left controller's Primary 2D Axis, then walk with WASD. Approach an unoccupied bench and use E to sit/stand. Listen near and far from water, wind, bird, and garden ambience emitters. Record Unity version, simulator mode, focus state, input, location, and whether each action produces a prompt/result if a failure occurs.