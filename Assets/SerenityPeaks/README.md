# Serenity Peaks — Virtual Mountain Park

Phase 3 interactions are saved in `Assets/VirtualPark_Main.unity`: a guide and guest using the two existing stand-ins, four information points, and two bench rest interactions. The Phase 2 landscape and original XR rig remain. Sixty-two automated interaction checks and fourteen collision-probe routes passed in a background Unity Editor. The normal desktop Editor stalled during the latest checks; manual simulator testing and physical headset testing remain unverified. Realistic humanoid models and animation clips are still missing, so Phase 3 is partially complete.

Read the current [Phase 3 report and testing instructions](../../Reports/SerenityPeaks/PHASE3_REPORT.md) and [humanoid import guide](../../Reports/SerenityPeaks/PHASE3_CHARACTER_IMPORT.md). The [Phase 2 report](../../Reports/SerenityPeaks/PHASE2_REPORT.md) records the environment work; earlier reports describe historical states. The pre-Phase-3 authoring backup is `Backups/SerenityPeaks-20261013-Phase3/authoring-before.zip`.

Open `Assets/VirtualPark_Main.unity` alone, then run **VirtualParkVR > Validation > Audit Phase 2 Imported Geometry** before entering Play Mode. This validator has executed successfully. The scene is already saved; do not run the original environment builder or Python construction script to apply it. `VirtualPark_Main` remains the enabled build scene; other scenes are preserved.

## Laptop testing with the existing XR Device Simulator

The XRI 3.5.1 simulator prefab is already in the scene. Click the Game view after entering Play Mode so it receives keyboard and mouse input.

- Hold the **right mouse button** and move the mouse to manipulate the HMD. Press **R** to switch mouse translation/rotation mode; use the scroll wheel for depth. **W/A/S/D** translate the selected device when position targeting is enabled; **Page Down/Page Up** move it down/up. The scene's simulator override frees E for interactions.
- Press **Tab** to cycle the selected simulated device. Hold **Left Shift** to manipulate the left controller or **Space** for the right controller; **T** and **Y** toggle left/right manipulation.
- To walk with smooth locomotion, select the left controller, press **1** to route **W/A/S/D** to its primary thumbstick, then use those keys to move. The left thumbstick drives the installed XRI continuous-move provider. If the same keys also reposition the controller, press **3** to toggle device-position keyboard input off.
- To test controller interactions, point the simulated controller at an interactable and use **Left Mouse** for trigger and **G** for grip/select. **B/N** simulate the primary/secondary buttons. **Backquote (`)** stops manipulation and **V** resets the selected device's current pose mode.
- Approach and look at a selected visitor, sign, board or bench within about 3.2 metres. **E** opens its panel; **Enter** advances; **Escape** closes. Mouse buttons and existing XR UI selection are connected. Benches offer a quiet rest panel without moving the tracked camera; no seated-camera interaction is claimed.
- Teleport areas are assigned to the existing XRI teleportation provider. Use the simulated controller's configured **Teleport Mode** thumbstick sector while aiming at a trail surface; use grip to cancel. If needed, inspect the `XRI Default Input Actions` asset alongside the simulator's on-screen controls.

## Project content notes

The park extends the existing ground, crossing paths, pond, XR Origin, Camera Offset, camera, and simulator. The former pond is now the lake. Added content includes an entrance, connected trails, mountain backdrop, forest, waterfall/stream, bridge, overlook, and resting garden. Waterfall ambience is a generated loop with distance-based volume; the welcome board has a small XR interaction response.

No Mixamo FBX characters, animation clips, or recorded nature audio were added. The two park visitors remain procedural stand-ins. Import profiles and a controller-generation tool are ready, but animated walking/sitting/waving cannot be verified until real compatible assets are assigned. Automated keyboard, mouse/UI and XRI select-callback checks passed; manual controller aiming, audible listening and headset verification were not performed. Temporary diagnostic scripts and test input devices are not part of the saved scene.
