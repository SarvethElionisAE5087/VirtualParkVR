# Serenity Peaks — integration and testing handoff

**Current handoff:** use [FINAL_STABILIZATION_REPORT.md](FINAL_STABILIZATION_REPORT.md) for the saved scene, grounding/sign corrections, drizzle, final tests and exact demonstration controls. [PHASE6_REPORT.md](PHASE6_REPORT.md) retains the earlier asset/provenance details. The material below is historical Phase 1 guidance; its missing-feature statements and original simulator bindings were superseded by later phases.

The scene-state descriptions below document Phase 1 and are historical. **Use [PHASE2_REPORT.md](PHASE2_REPORT.md) for the current constructed environment, verified tests, screenshots and limitations.** Phase 2 subsequently completed Unity startup, import, rendered inspection and automated Play Mode collision checks. The controls and later-stage asset integration guidance below remain useful; they do not claim that missing character/audio assets have been installed. Do not run the original environment builder.

## Open and validate the current scene

1. Open C:\Users\Mugesh M\VirtualParkVR through Unity Hub with **6000.5.10f1**. Let asset import and script compilation finish. Do not upgrade the project or reinstall its packages.
2. Open **Assets/VirtualPark_Main.unity** by itself. Avoid loading a.unity or the XRI DemoScene alongside it; each has its own rig/camera.
3. Clear the Console, run **VirtualParkVR > Validation > Audit Existing Park (Read Only)**. Read Reports/SerenityPeaks/editor-audit.txt. This menu never saves or rebuilds the park.
4. Verify exactly one active XR Origin, camera, listener, simulator and InputActionManager, and no missing scripts on park objects. Inspect the clean default volume profile. Resolve reported failures before building more scenery.
5. Enter Play Mode and click the Game view. Check the Console again. Repeated MissingReferenceException/NullReferenceException messages are failures even if the scene is visible.

This session could not complete Unity startup because local Package Manager and licensing IPC connections failed. If normal Hub launch also fails, inspect the two current Logs/SerenityBaseline* files and Hub's licensing status. This is an environment/startup issue, not evidence that the C# scripts failed to compile. Preserve the backup while resolving it.

## Desktop simulation using the existing prefab

The bindings below were read from the imported XRI 3.5.1 .inputactions files. Use the simulator's on-screen state indicators because toggles retain state during Play Mode.

| Input | Purpose |
|---|---|
| Hold right mouse, move mouse | Manipulate the simulated headset |
| R | Toggle mouse translation/rotation mode |
| Left Ctrl | Temporary rotation override |
| Tab | Cycle selected device |
| Left Shift / Space | Manipulate left / right controller while held |
| T / Y | Toggle left / right controller manipulation |
| H | Toggle hand/controller simulation; use controllers for the initial test |
| 1 | Toggle primary thumbstick input targeting |
| 3 | Toggle device-position keyboard targeting |
| W/A/S/D | Selected device translation or primary thumbstick, depending on targeting toggles |
| Q / E | Move selected device down / up when position targeting is enabled |
| Left mouse / G | Controller trigger / grip |
| B / N | Primary / secondary controller buttons |
| Escape / V | Stop manipulation / reset selected pose mode |

For **collision-aware walking**, select the left controller, enable primary thumbstick targeting with 1 and turn device-position targeting off with 3. WASD should now feed the rig's move provider. If only the controller moves, inspect the simulator targeting indicators and XRI action assignments. Simulated HMD/body translation changes the tracked pose directly and can move through scenery; that is **not** a valid collision test.

For turning, manipulate the right controller and send left/right thumbstick input. The saved snap turn amount is 45 degrees; verify which turn provider is active at runtime. For teleportation, use the right-controller primary-stick forward sector to enter teleport mode, aim at a trail and release to request the landing; G cancels in the sample binding. Verify the ray/reticle and Input Actions if the provider does not respond.

The entrance information orb has an XRSimpleInteractable. Approach the board, aim the simulated interaction ray and use the mapped select/grip input (G); trigger is left mouse. Confirm one short chime/glow per deliberate selection, with no rapid overlapping sound. The actual interactable response has not yet been tested.

This is desktop simulation through the existing XR system. No separate fly camera or desktop player was added.

## Six eye-level checkpoints

Use a standing eye height of roughly 1.65m and normal locomotion. Coordinates are world-space landmarks in the current blockout, not teleport commands.

| Location | Approximate landmark | Required observation |
|---|---|---|
| Starting area | Origin (0, 0, -22), arch z=-14.5 | Gate is open, floor supports the player, sign is readable from approach, mountains are visible |
| Riverbank | Creek around (-13, 0, 7) | Inspect water/land overlap, visible riverbed and path connection; current creek remains a placeholder |
| Bridge | Centre (-16, 0.06, 11), rotated 42 degrees | Walk both ways at slow speed, enter from both paths, test rail collision and gaps; teleport to safe approaches |
| Benches | Lake (13, 0, 24) and (34, 0, 10) | Furniture sits on terrain, correct scale/orientation, clear walking space; sitting is not implemented |
| Playground | Not present | Record as missing; this acceptance checkpoint cannot pass yet |
| Mountain viewpoint | Platform (2, 1.28, 35.7) | Trail/platform joins, edge rails, mountain scale, atmosphere and foreground visibility |

Also check the gazebo at (24, 0, -12), where the two primitive visitor stand-ins remain. Take Game-view screenshots from these locations after import succeeds; no screenshots were captured in this session.

## Missing environment assets and import requirements

Do not represent the present flat-color meshes as final artwork. Import selected licensed assets under Assets/SerenityPeaks/External/<PackName>, retaining their original license/source files. Save reusable configured versions under Assets/SerenityPeaks/Prefabs when the models are available. These directories are proposed organization, not claims of existing imports.

| Asset group | Minimum requirements |
|---|---|
| Mountains/terrain | Detailed rock and snow surfaces, believable snowline, layered ridges with actual depth, foreground terrain grading and collision |
| Ground/banks | Grass, dirt/gravel, river pebbles and moss materials; albedo, normal and appropriate metallic/smoothness/occlusion maps; natural blending |
| Vegetation | Realistic conifers, shrubs, grasses and riparian plants; URP-compatible materials, wind support, LODs and simple trunk collision |
| River | Flowing URP-compatible water material, current-aligned UVs, visible shallow riverbed, variable-width channel and bank meshes |
| Bridge/benches | Human-scale timber/stone, PBR textures, efficient separate collision; retain traversal dimensions when replacing visible meshes |
| Playground | Swing, slide, climbing frame and fall surface with realistic sizes, safe spacing and simple colliders; no occupied swing until a compatible character pose is validated |

Check imported materials for magenta shaders and normals for correct import type. Keep URP and the existing version. Start with 1–2K near-field textures and LODs, then profile rather than applying a universal polygon budget. Do not add an expensive water reflection system before the target VR platform is known.

## Mixamo workflow — assets are not yet present

1. Obtain a realistic, appropriately licensed humanoid model. For Mixamo, sign in, select/upload and rig the character, then download the model and required animations. Adobe documents upload/rig/download in its [Mixamo workflow](https://helpx.adobe.com/creative-cloud/help/mixamo-rigging-animation.html).
2. Download the character in FBX format with skin. Download Idle, Walking and Greeting on the **same character/skeleton**; use an in-place Walking clip if navigation drives translation. Add Running, Sitting and Play only when needed.
3. Import the character into Assets/SerenityPeaks/External/Characters/<CharacterName>. On **Rig**, select **Humanoid**, **Create From This Model**, Apply, then Configure and verify required bones and the T-pose. Validate physical height in the scene.
4. Put clips under that character's Animations folder. Set each compatible animation's Rig to Humanoid and **Copy From Other Avatar**, selecting the character's Avatar. This requires matching bone hierarchy; a different skeleton needs its own correctly configured Avatar. See [Unity's humanoid import guide](https://docs.unity.cn/Manual/ConfiguringtheAvatar.html).
5. In the Animation tab, enable **Loop Time** for Idle/Walk/Run; use Loop Pose only after checking the seam. Keep greetings non-looping. For in-place navigation, bake unwanted root translation into the pose, disable Animator Apply Root Motion and ensure only the navigation system moves the root.
6. Create a Visitor Animator Controller: a Speed float drives an Idle/Walk blend tree (initial thresholds 0 and the measured clip speed). Add Greeting with a Greet trigger, a short transition in, and an exit-time transition back. Treat these values as a starting configuration to tune, not measured results.
7. Assign the Avatar and Controller to one test character's Animator. Use a capsule collider and NavMeshAgent on a stable parent; bake a NavMesh only after the riverbanks/bridge are finalized. AI Navigation is installed, but a park navigation bake is not present.
8. Tune movement to the clip stride. Test corners, bench avoidance and bridge clearance before multiplying visitors. Place footstep animation events at actual foot contacts and implement the matching receiver on the Animator object when footsteps are added. No footstep receiver/controller has been created in Phase 1.
9. Keep the two existing stand-ins until replacement prefabs work; disable their visual stand-ins deliberately during integration. Do not claim them as Mixamo characters.

## Wildlife assets and behavior requirements

Mixamo's rigging/animation library targets biped humanoids; it is not an animal rigging solution. [Adobe's Mixamo FAQ](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html).

| Species | Required matching rig/clips | Initial behavior boundary |
|---|---|---|
| Dog | Generic quadruped rig; idle, walk, rest, bark | Small clear path/grass area; avoid bridge and other visitors initially |
| Cat | Generic quadruped; idle, walk, sit/rest | Quiet bench/garden area |
| Squirrel | Species rig; idle, hop, perch; climb only with a supported clip | Rock/tree-base zone; no improvised vertical sliding |
| Sparrow | Bird rig; idle, hop, perch, takeoff/flight/landing | Ground/perch points with clear short flight arcs |
| Parrot | Matching perch/idle/call; optional flight set | Tree perches suited to the park's chosen ecological interpretation |
| Crow | Perch/idle/call; takeoff/flight/landing | Rocks/trees away from the main entrance |

Each asset must include textures, rig, matching clips, approximate real scale, clip names and source/license information. Use **Generic** animation import with the appropriate root node unless the supplier specifies otherwise. Never apply a Humanoid Avatar to these rigs.

First validate one dog with idle/walk/rest and obstacle-aware movement. Then add one bird with explicit perch points and bounded flight. Movement states must match animation states; randomized pauses/call intervals are preferable to continuous motion. Climbing, wing motion and hopping require appropriate animation assets; no animal behavior components or prefabs have been added yet.

## Audio assignments and future soundscape

Already serialized: SerenityWaterfallRush.wav on the waterfall AudioSource at (-29, 2, 22.8), looping, 3D blend 1, logarithmic rolloff, min 3m/max 52m, doppler 0. The proximity component caps volume at 0.82 and fades to zero by 48m; its serialized Origin reference now resolves to the tracked camera at runtime. The smoothing field defaults to 0.6s. This uses both spatial rolloff and the proximity envelope; listen and tune the resulting level.

The welcome chime is generated at runtime, with linear rolloff from 1 to 8m and a 0.8s retrigger guard. There is no new external clip assignment for it.

Required licensed recordings: river/waterfall loops, wind, foliage, general birdsong, sparrow/parrot/crow calls, multiple gravel/wood footsteps, subdued conversations, playground activity/children's voices, dog barks and swing creaks. Keep source URL, author, permitted use and attribution with each import. Prefer mono point-source effects; check loops for clicks.

Suggested initial settings, **not implemented or auditioned**:

| Group | 3D distance range | Playback rule |
|---|---|---|
| River segments | 2–30m | A few low-level loops following the channel; avoid excessive summed loudness |
| Wind/foliage | 4–25m | Quiet regional loops with fades |
| Bird calls | 2–18m | Random 8–25s intervals; limited concurrent calls |
| Crow/dog | 2–25m | Occasional state-linked calls with cooldown |
| Footsteps | 0.5–8m | Animation events on contact, gated by moving/grounded state |
| Playground/conversation | 2–18m | Localized activity, subtle from the quiet bank |
| Swing | 1–10m | Event near turning points, once per crossing rather than each frame |

A master mixer/volume UI and reusable river-zone manager remain to be built after recordings exist. Test source playback first, then listen while approaching, retreating, turning the head and moving between zones. Ensure one active listener and no simultaneous wall of sound. Numerical attenuation configuration is not proof of audible playback.

## Future headset validation

Choose the target headset/platform before changing XR loader or quality settings. Preserve the current simulator workflow. For a headset session, disable the scene simulator instance so synthetic device management cannot replace real devices; restore it for desktop testing. Verify Project Settings > XR Plug-in Management and the relevant OpenXR interaction profile for that hardware.

Check tracking-origin height, controller handedness, select/teleport actions, snap turning, continuous movement comfort, room-scale camera/collider alignment, bridge approaches, boundaries, bench interactions if later implemented, stereo water rendering and positional sound.

Use a development build and Unity Profiler on the target device. Record CPU/GPU frame times, memory, draw calls, audio voices and the headset refresh target. Compare all six eye-level locations. Desktop simulation and cached C# compilation do not verify headset compatibility or performance.

## Reproducible checks

From the project root:

~~~powershell
python Tools/serenity_audit.py
python Tools/serenity_compile_check.py
python Tools/serenity_verify_preservation.py
~~~

The compiler check depends on this installed Editor and cached Unity response files. It writes isolated outputs to Reports/SerenityPeaks/Compile. The preservation check is specific to this Phase 1 snapshot and intentionally fails if later edits change its protected baseline. The migration utilities are maintenance records; ordinary users do not need to run them to play the already-modified scene.
