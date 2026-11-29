# Controls

Click the Unity **Game view** after entering Play Mode. The XR Device Simulator overlay identifies its current selected device and input targets. The same keys can manipulate a simulated device or move the player depending on the selected target/mode.

## Desktop simulator locomotion

1. Focus Game view.
2. Press **T** once to select/toggle the left simulated controller.
3. Set the simulator's 2D keyboard target to **Primary 2D Axis**. The keyboard-to-thumbstick mapping is **W/A/S/D**.
4. Walk with WASD. Use the existing movement provider. Press T again only when you intend to change selection.
5. If WASD moves the controller pose instead of walking, use the simulator overlay to switch keyboard targeting from device position to Primary 2D Axis. Do not move the HMD with the mouse while diagnosing controller locomotion.

The focused simulator movement and bench regression were exercised through Unity's existing input system. This does not validate a physical controller.

## Park interactions

- **E:** open a nearby available interaction; at a free bench, start sitting; while seated, start standing.
- **Esc:** close an interaction or stand from a bench.
- **Enter:** advance a dialogue/journal panel where offered.
- **Mouse/controller pointing and select:** select supported XR interactables and UI controls.

A bench prompt appears only when the bench is available, in range, visible and faced by the player. Scene-visitor-occupied benches remain unavailable.

## Device simulator modes

- **T:** toggle the left controller as the manipulated device (selection toggle).
- **Y:** toggle the right controller.
- **Tab:** cycle the selected device in the sample simulator bindings.
- **U:** return to body/FPS manipulation mode.
- **Left Shift / Space:** hold to manipulate the left / right controller using the simulator's pose input.
- **Right mouse + mouse movement:** manipulate the simulated HMD; **R** changes the mouse pose mode; scroll wheel changes simulated device depth.
- **G:** simulate grip/select where the sample controller binding uses it; **left mouse button:** controller trigger/select in the simulator sample.
- **Backquote (`):** stop manipulation. **V:** reset the selected device pose in the installed simulator controls.
- Simulator menu controls such as **1** (Primary 2D Axis targeting) and **3** (device-position keyboard targeting) can change how WASD is interpreted; confirm the overlay state before walking.

Binding labels can vary by simulator overlay/version. The installed XRI simulator and action assets are the source of truth for this project. Do not treat HMD pose manipulation as collision-aware player movement.

For real hardware, use the configured XR controller locomotion and interaction bindings; headset compatibility has not been verified in this project session.