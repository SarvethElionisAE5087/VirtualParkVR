# Serenity Peaks — Phase 5 handoff

Saved in the existing `Assets/VirtualPark_Main.unity`, using Unity **6000.5.10f1**, URP **17.5.0**, XRI **3.5.1** and the already installed AI Navigation package. This is a functioning interaction prototype; the park has **not** reached the original photorealistic visual goal.

**Preservation:** the pre-change backup is `Backups/SerenityPeaks-20261023-Phase5/authoring-before.zip` (1,275 entries, CRC checked). The previous mountains, river, bridge, paths, visitors, dialogue, ambience and XR setup were retained. Packages and ProjectSettings were unchanged. One Origin, camera, AudioListener and park interaction coordinator remain. [Complete authoring file manifest](Phase5/file-manifest.json).

## What existed and what changed

Before Phase 5, the saved scene had 11 real adult visitors, four walking routes, a headless first-person body, spatial river/wind/bird/conversation recordings, footsteps, six dialogue targets, two bench dialogue targets, five benches and a two-seat procedural swing set. There were no imported children, physical ball, picnic tables or navigation mesh.

| Feature | Saved implementation |
|---|---|
| Benches | Garden west, Lake overlook and Ridge panorama support deliberate sitting and standing. Lake east and Garden north remain occupied by adult NPCs. All five reuse existing furniture. |
| Player seating | The existing XR Origin moves smoothly over 0.55 seconds. Locomotion providers, CharacterController and footsteps are suspended and their prior enabled states restored. Tracked head movement stays live. The existing body uses its real sitting clip. Eye placement was adjusted after inspecting the seated render. |
| Swing set | Both original seats and all four suspension ropes were reused under kinematic pivots. Maximum arc ±12°, period 3.4 seconds, amplitude changes at 5°/second. The Origin stays upright. Exit waits for the swing to slow, then returns to a fixed ground anchor. |
| Ball | One 26 cm rubber ball, 0.32 kg Rigidbody, SphereCollider, continuous collision detection, interpolated motion and modest bounce. Desktop hold/release/throw and the existing XRI grab pathway share the same activity coordinator. Speed is capped at 7 m/s. |
| Recovery | The ball resets after two seconds outside its play bounds, or eight seconds stationary somewhere children cannot reach by a complete NavMesh path. Normal play uses Rigidbody motion; passes do not teleport it. A held ball is not reset. |
| Children | Three native child models: two instances of Female_Child_01 and one Male_Child_01. Two alternate approaching and passing the ball; the third alternates walking, resting and swing rides. The game pauses when the player holds the ball and periodically pauses between rounds. |
| Navigation | One small baked playground NavMesh, using collider geometry and the existing agent type. Swing clearance is excluded. Three agents use bounded destinations, complete-path checks and avoidance. No park-wide navigation rebuild. |
| Audio | Collision-triggered ball impact, swing-motion-triggered creak, and animation-state-timed child footsteps. Existing environmental recordings and player footsteps remain. |
| Interaction UI | The existing single prompt/dialogue UI now also handles physical activities. E/selection starts one activity; E or Escape releases it. Left mouse throws a desktop-held ball. No second interaction manager was created. |

Disabling a seated player or held ball releases occupancy and restores controls/physics. Recovery defects involving XR grab re-enabling and NavMeshPath initialization were found and fixed during testing; fresh Play Mode checks and a clean post-fix log scan followed.

## Assets actually imported and used

**Child models:** Microsoft Rocketbox `Female_Child_01.fbx` and `Male_Child_01.fbx`, with eight color/normal textures reduced to 1024 pixels, from the same pinned [MIT-licensed repository](https://github.com/microsoft/Microsoft-Rocketbox/tree/0943055db6ec570bcef9f2c8b41c9e5467c808f9). Original files are preserved in `SourceDownloads/Phase5`; provenance, hashes and license text are retained. [Import manifest](Phase5/asset-provenance.json).

**Animation:** newly imported `f_run_slow_01.max.fbx` and `m_run_slow_01.max.fbx`; reused Phase 4 `f_idle_breathe_01`, `m_idle_breathe_01`, `f_walk_slow_01`, `m_walk_slow_01` and `m_sit_chair_breathe_01`. Eight child-specific clips and two controllers were created. These are matching **Generic** rigs, not Mixamo/Humanoid Avatars. Bone paths were mapped, native child bone translations retained and pelvis height adapted. [Derivation details](Phase5/child-clips.json).

There is **no dedicated kick, throw, catch or swing-gripping animation**. The ball activity uses a short walking-footstep motion, checks foot proximity and animation phase, then applies a physical pass. This is an approximate passing action, not a finished sports animation. The swing uses the existing seated breathing pose with hands on the lap.

**Audio:** [BasketballBounce by Blankened](https://freesound.org/people/Blankened/sounds/505628/) and [clean_swing_squeaking by DanielVega](https://freesound.org/people/DanielVega/sounds/610413/), both verified CC0. Public MP3 previews were decoded into small mono PCM WAVs; the swing clip is a 0.65-second excerpt of artificial foley. Four Phase 4 gravel footfall recordings are reused by the children. [Sources](Phase5/audio-provenance.json), [edits](Phase5/audio-derivation.json).

Ball impacts use a 0.55 m/s threshold and 0.12-second cooldown. Swing creaks occur near arc extremes with a half-cycle cooldown. Sources use linear 3D attenuation over approximately 10–12 metres. No extra listener or unlimited source spawning was added.

Child laughter/voices, rolling loops and dedicated pickup sounds remain **unassigned**. `ParkChildActivity.optionalReaction` is ready for a permitted short voice clip, with a shared 9–16 second cooldown. Missing optional audio causes no error. No picnic seating was added because no picnic furniture exists in the scene.

## Files and scene organization

Modified runtime scripts: `ParkInteractable.cs`, `ParkInteractionCoordinator.cs`, `BenchRestPoint.cs`, `ParkFirstPersonBody.cs`.

New runtime scripts:

- `Assets/Scripts/Interaction/ParkSeat.cs`, `ParkSwing.cs`, `ParkBall.cs`.
- `Assets/Scripts/Player/ParkSeatedPlayer.cs`.
- `Assets/Scripts/Characters/ParkChildActivity.cs`, `ParkBallGame.cs`.

New models, textures, materials, clips, controllers, prefabs, ball physics assets, audio and baked navigation are under `Assets/SerenityPeaks/Phase5/`. The existing playground now contains `Phase 5 - active children`, two swing pivots, fixed exits, one ball and its reset marker. Seat anchors/components are attached to the existing benches; player state is on the original Origin.

Construction tools were **executed**, not merely generated: `Tools/Phase5Seats.cs`, `Phase5ChildrenAssets.cs`, `Phase5Playground.cs`, `Phase5Audio.cs`. Repeating bench/swing setup and child setup retained the same object counts. These tools expect the saved main scene outside Play Mode. They are not required to run the delivered scene. Re-bake the playground navigation if its equipment/ground layout changes.

The temporary batch-input harness was moved out of `Assets` after verification. Its source is retained at `Tools/Phase4BatchQA.cs.reference` for reproducing automated batch tests. It cloned InputSettings only in memory and added virtual keyboard/mouse devices; it did not change saved XR inputs.

## Tests actually performed

Tests ran in the graphics-enabled Unity batch Editor, with advancing Play Mode frames, queued keyboard/mouse input, actual scene components and physics. These are not physical-headset tests or a manual simulator walkthrough.

| Test | Result / evidence |
|---|---|
| Bench operation and recovery | 12/12 initial checks; all three free benches also passed the final integration test. [Seat checks](Phase5/seat-tests.json) |
| Swing mount, bounded arc, tracking and safe exit | 6/6. Head/seat error below 1 cm in the initial run. [Swing checks](Phase5/swing-tests.json) |
| Desktop ball physics and recovery | 11/11. [Ball checks](Phase5/ball-tests.json) |
| Combined seating, XRI selection, activity exclusion and disable/re-enable recovery | 18/18. XRI selection events were invoked programmatically through the existing manager. [Integration checks](Phase5/integration-tests.json) |
| Inaccessible ball inside outer bounds | Reset once after being left outside reachable navigation. [Recovery check](Phase5/recovery-test.json) |
| Children | Final sample advanced 1,541 frames, recorded no playground-boundary violations and observed walking/rest, approach/pass, swing/dismount and return toward the swing. Earlier checks also exercised mounting. The two ball players completed four and three passes by the end of the final run. [Motion evidence](Phase5/ball-game-motion.json) |
| Action audio | 4/4: actual nonzero listener output for ball/swing/footsteps, zero measured distant ball/swing output after the audio buffer settled, one listener. [Audio checks](Phase5/action-audio-tests.json) |
| Existing dialogue and UI | 49/49, including keyboard, UI mouse clicks and existing XRI selection events. [Regression checks](Phase5/interaction-tests.json) |
| Main routes and bridge | 14/14 static collision-probe routes passed. Visitor colliders were excluded for this geometry-only check. [Routes](Phase5/playmode-collision-traversal.json) |
| Passing visitors | 6/6 side-passing probes with visitor collisions active. A straight-line probe correctly stopped at visitors; they are not intended to be walked through. [Passing checks](Phase5/visitor-passing.json) |
| Preserved adults and footsteps | Eleven adult rigs showed animation changes; walkers moved. Player footsteps passed 6/6, including gravel, timber, stopping and teleport suppression. [Phase 4 motion](Phase4/motion-check.json), [footsteps](Phase4/footstep-check.json) |
| Final scene audit | No missing scripts, broken serialized MonoBehaviour references or unsupported/missing active materials. One Origin/camera/listener/coordinator; 11 adults, 3 children, 2 swings, 1 ball. [Audit](Phase5/scene-audit.json) |

Actual Unity camera renders were inspected for the playground, children, swing seating and first-person seated body: [playground](Phase5/playground.png), [swing](Phase5/swing-child.png), [seated player](Phase5/player-seated.png). No standalone build or target-headset profiling was performed.

## Run and test

1. Open `VirtualParkVR` in Unity **6000.5.10f1**. Open **only** `Assets/VirtualPark_Main.unity`; let compilation finish, then enter Play Mode and click Game view. The old environment builders are not needed.
2. Preserve the existing XR Device Simulator. Hold right mouse and move the mouse for HMD manipulation; **R** switches translation/rotation. **T/Y** toggle left/right controller manipulation; **Tab** cycles devices. **Page Down/Page Up** changes device height; **backquote** stops manipulation. The earlier default Q/E and Escape simulator bindings were already overridden in Phase 3.
3. For collision-aware walking, select the **left controller**, enable primary thumbstick targeting with **1**, and turn device-position keyboard targeting off with **3**, then use **W/A/S/D**. Check the simulator indicators because these are toggles. Direct HMD translation can pass through geometry and is not a navigation collision test. This is the existing simulator workflow, not a new standalone WASD mouse-look controller.
4. Approach Garden west, Lake overlook or Ridge panorama bench, look at its prompt and press **E**. Look down to see the seated body. Press **E** or **Escape** to stand. Movement should resume. The two NPC-occupied benches must not offer a free seat.
5. Follow the garden path to the playground around **(17, -29)** in X/Z. Use the free swing (pivot 2 is normally available). Press **E** to mount and **E/Escape** to leave. Allow roughly three seconds for slowdown and dismount. The child uses pivot 1 intermittently; occupancy prevents simultaneous use.
6. Approach and look at the ball; press **E** to pick up. Walk with it, use **left mouse** to throw, or **E/Escape** to drop. Desktop holding uses a point in front of the head; it is not hand IK. Children should pause their ball turn while it is held and resume after release.
7. For simulated XR grabbing, select a controller with T/Y, aim its existing Near-Far Interactor, and use **G** (grip); release to drop/throw through XRI. Direct and ray selection still require the simulator's correct device/targeting state. Automated selection events passed; manual controller-ray operation remains to be checked.
8. Watch a complete child swing cycle and multiple alternating ball passes. Walk near/far from the ball and swing to check spatial audio. Verify river, wind, bird and conversation ambience remains audible in its existing zones.
9. Stop and restart Play Mode. Check that seats are available as expected, the single ball resets to its authored spawn and the player can move again.

For future headset testing: use the existing OpenXR setup, verify controller bindings and grip release, measure frame timing on the actual headset, check real room-scale offsets while seated, confirm safe standing and evaluate swing/mount comfort before a demonstration. No headset compatibility, comfort or FPS result is claimed here.

## Remaining work, in priority order

1. Perform a manual desktop simulator walkthrough, then physical-headset comfort/input/performance testing. The previously reported normal GUI Editor freezes were not proven resolved; batch Editor Play Mode was used successfully.
2. Replace the inherited procedural trees, mountains and playground equipment with suitable realistic assets. Existing bench heights and seating proportions would benefit from final furniture assets and per-seat calibration.
3. Import dedicated child passing/kicking and swing-gripping clips, then replace the walking-footstep pass approximation and lap-hands sitting pose. Fine-tune foot contact and animation speeds; no full-body or controller-driven hand IK is implemented.
4. Add licensed child voices and optional ball rolling/pickup audio. Assign the optional reaction field rather than looping the same voice on every child.
5. Test a target-platform build and profile it. Verify near-field ball holding against varied geometry and real controller release velocity; automated tests do not establish every hardware interaction case.

No unresolved runtime exception or project C# compilation error was found in the final verification. Historical unused sample/preset reference issues from earlier reports were not rebuilt or represented as fixed. Final visual polish and real-headset validation remain incomplete.

