# Serenity Peaks — Phase 1 inspection and preservation

Date: 11 October 2026. Status: inspection and targeted file repairs completed; Unity import and Play Mode acceptance remain unverified. This is an existing procedural park blockout, not a completed photorealistic experience.

## Original project

The project is Unity **6000.5.10f1** (3bd4f66ad299), using **URP 17.5.0**. Installed packages include XRI **3.5.1**, Input System **1.20.0**, OpenXR **1.17.1**, XR Management **4.6.1**, AI Navigation **2.0.14**, and Test Framework **1.7.0**. These versions were read from the project, not inferred. Input handling is the new Input System.

The original inventory contains 325 non-meta assets: four scenes, 25 C# files, 54 prefabs, 36 materials, 86 native assets, 15 FBX files, two WAV files, five input-action assets, one animation controller and one .anim file, plus sample textures/shaders and documentation. The FBX models, Animator Controller and animation clip belong to XRI samples; they are not park visitors or wildlife. Full file paths, sizes and hashes are in [baseline-audit.json](baseline-audit.json).

| Scene | Inspected state |
|---|---|
| Assets/VirtualPark_Main.unity | Enabled build scene; 297 directly serialized GameObjects, plus one simulator prefab instance |
| Assets/a.unity | Another saved version of the park, also 297 direct objects; preserved |
| Assets/Scenes/SampleScene.unity | Three-object URP starting scene; disabled in build settings; unchanged |
| XRI Starter Assets/DemoScene.unity | Installed sample scene; unchanged |

The main scene contains one serialized camera and AudioListener, an existing XROrigin at (0, 0, -22), Camera Offset, tracked-pose input, left/right controller hierarchies, a CharacterController, an InputActionManager, interaction manager and locomotion providers. The installed classic XR Device Simulator prefab is already instantiated in the scene. Automatic simulator instantiation is disabled in settings, avoiding a second simulator. Do not add another rig, camera or simulator.

The CharacterController is configured with 1.7m height, 0.24m radius, 0.28m step offset and a 45-degree slope limit. A 45-degree snap-turn amount is serialized. The actual input and locomotion behavior has not been observed this session.

OpenXR loader settings are present for Standalone. Loader presence alone does not establish hardware readiness: automatic loading/running flags in the manager are currently false. No XR settings were changed.

The existing scenery includes a roughly flat ground surface, entrance and information board, seven generated trail meshes, lake, waterfall and narrow creek, timber footbridge, five benches, gazebo/rest garden, viewpoint, combined conifer/rock/flower meshes, layered generated mountain meshes and two explicitly named visitor stand-ins. Mountain meshes use only 73 vertices each and the nature materials have no assigned PBR texture sets. Nearby peaks are approximately 31–48m high and distant peaks 44–54m high: this needs major scale/composition work for the intended Himalayan view.

The creek and separate lake do not yet form the requested central winding river with two continuous landscaped banks. Bridge planks and underbeam have collision, but reliable approach connections and real movement across them are unverified. There is no playground, realistic animated visitor, wildlife rig, sitting system, NPC navigation, synchronized footsteps or full soundscape.

Existing audio consists of one procedurally generated waterfall WAV, an unrelated XRI demo button sound, and a welcome chime synthesized by code. The waterfall's resource is assigned using Unity 6's AudioSource m_Resource field; its legacy m_audioClip field is zero. This is not an unassigned waterfall sound. The generated loop is a temporary sound, not a recorded alpine river.

PC and Mobile URP assets are preserved. PC currently requests depth/opaque textures, render scale 1, MSAA 1 and 2048 main-light shadow resolution. Mobile uses render scale 0.8, MSAA 1 and 1024 shadows. These are inventory observations, not measured VR performance results.

## Preservation

[Backup archive](../../Backups/SerenityPeaks-20261011-Phase1/authoring-before.zip) contains all 752 original files from Assets, Packages, ProjectSettings and UserSettings; CRC verification passed. SHA-256 hashes are in the accompanying manifest. Library was not copied.

No original authoring file was deleted. Every file under Packages and ProjectSettings remains byte-identical. Existing prefabs, materials, meshes, audio, original volume profile, sample scenes and XR/input assets remain unchanged. Scene object and component IDs remain identical.

To restore, close Unity and extract the needed original files from the archive to a temporary folder first. Compare before copying them back to their original paths. Restore both park scenes and SerenityParkRuntime.cs together if undoing the script split; remove the four added component scripts only as part of that deliberate rollback to avoid duplicate class declarations. The snapshot must not replace later user edits indiscriminately.

## Actual changes

| File | Applied change |
|---|---|
| Assets/VirtualPark_Main.unity | Rebound six runtime component instances to explicit script GUIDs. Moved five entrance slats and one brace overhead, retaining their original objects and colliders. Minimum decorative head clearance is now 2.97m. |
| Assets/a.unity | Rebound the same six component instances to preserve this saved scene after the script split. Its geometry is unchanged. |
| Assets/Scripts/SerenityParkRuntime.cs | Retained as a migration note with its original meta; component implementations moved into matching filenames. |
| Assets/Scripts/WaterfallAudioProximity.cs | Existing component extracted; tracks the XR camera instead of the Origin floor position, starts quietly, smooths volume changes and reports an unassigned clip. |
| Assets/Scripts/WaterSurfaceMotion.cs | Existing component extracted; checks mesh readability, limits vertex updates to 30Hz by default, marks the instance dynamic and destroys its runtime mesh on teardown. |
| Assets/Scripts/ParkInfoChime.cs | Existing component extracted; reuses a local AudioSource, applies full 3D attenuation at 1–8m, adds a 0.8-second trigger cooldown and releases generated resources. |
| Assets/Scripts/ParkVisitorIdle.cs | Existing temporary idle behavior extracted without changing its serialized fields or animation logic. It is still a stand-in. |
| Assets/Editor/SerenityPeaksEditorBuilder.cs | Updated its entrance construction to match the repaired open arch. The environment builder was **not** executed again. |
| Assets/Settings/SerenityDefaultVolumeProfile.asset | New clean copy retaining 19 valid volume components with exactly the same serialized parameters. Nine unavailable/test subassets were omitted from the copy, including two missing components that were actively listed in the original profile. |
| Assets/Settings/UniversalRenderPipelineGlobalSettings.asset | One GUID changed to assign the clean default profile. The rendering pipeline and all other settings remain intact. |
| Assets/Editor/SerenityPeaksAudit.cs | New read-only Editor preflight menu. Checks loaded references, rig counts, audio assignments, script import, clean profile, entrance capsule clearance and bridge centreline support. Compiled, **not executed**. |
| Assets/SerenityPeaks/README.md | Updated entry point and verification status. |
| Tools/serenity_*.py | Snapshot, inventory, migration, profile repair, cached-reference compilation and preservation checks. |

The script split addresses Unity's requirement for reliably imported component types to have matching filenames. The original scenes had embedded MonoScript objects for several types and a shared external script for another. All existing values and object IDs were retained. See [Unity's script naming documentation](https://docs.unity.com/en-us/engine/6000.0/manual/scripting/get-started/naming-scripts).

No external models, textures, animations or recordings were downloaded or imported. No new scene, prefab, XR Origin, camera, input system or AudioListener was created.

## Verification evidence

- **PASS:** Runtime and Editor C# assemblies compile against installed Unity 6000.5.10f1/cached package references with zero warnings and zero errors. [Compiler results](Compile/result.json). Outputs are isolated under Reports; Unity's cached assemblies were not overwritten.
- **PASS:** Original files are preserved; permitted scene edits retain every serialized object/component ID and all unrelated fields. All 19 valid volume component bodies are unchanged in the new copy. [Preservation results](preservation-check.json).
- **PASS:** Migration and volume repair were each run twice without further changes.
- **PASS:** All four scenes have no unresolved external GUIDs or dangling local IDs in static YAML scans. The imported-asset scope has no duplicate GUIDs. [Current inventory](static-audit.json).
- **PARTIAL:** Static entrance clearance is verified mathematically. Physics traversal, controller height changes and room-scale behavior remain untested.
- **NOT RUN:** Editor preflight, Play Mode, screenshot capture, player build, audible playback checks, GPU profiling and headset testing.

The first Unity batch launch failed to connect to its local Package Manager IPC process. A second launch with the documented -noUpm option passed that stage but repeatedly failed licensing IPC initialization/reconnection and reported a missing headless entitlement. That process was stopped. Logs: Logs/SerenityBaseline-20261011.log and Logs/SerenityBaseline-Cached-20261011.log. Normal interactive launch from Unity Hub may behave differently; it has not been verified here. No license, package or firewall settings were changed.

The remaining static unresolved references are in the **preserved, now unassigned** original DefaultVolumeProfile and three unused XRI sample UI prefabs (Dropdown, MinMaxSlider, Scroll UI Sample), all referencing missing sprite GUID 0b562dd0a8294f54a87c02b70b052759. These are pre-existing. The demo UI prefabs have not been repaired or used in the park. Import warnings may still appear if those assets are loaded.

## Phase status and next work

| Phase | Current status / next acceptance gate |
|---|---|
| 1 — Inspection/preservation | File inspection, snapshot and targeted repairs complete. Run Editor preflight and Play Mode before considering engine verification passed. |
| 2 — Core environment | Existing blockout only. Plan a carved, winding river corridor with two connected paths, properly graded bridge approaches, riverbed/banks and larger layered mountain terrain. Reuse the existing bridge and landscape locations where feasible. |
| 3 — Navigation | Existing rig preserved. Verify simulator thumbstick movement, turning, collision and teleport landing clearance; distinguish simulated HMD movement from collision-aware locomotion. |
| 4 — Realistic assets | Replace nature/architecture blockout using licensed PBR terrain, rocks, conifers, timber furniture and playground equipment. Review each location at eye level. |
| 5 — People/wildlife | Missing assets. Start with one humanoid and one dog, validate rigs/navigation/animation, then expand. |
| 6 — Audio/interactions | Existing waterfall and chime repaired in code; playback unverified. Recorded ambience, footsteps, wildlife/park sounds, master mix and bench interaction remain outstanding. |
| 7 — Polish/performance | Not started. Profile on a chosen target before changing quality settings; plan foliage LODs, light/probe baking and audio voice limits. |
| 8 — Final acceptance | Not passed. Requires all six eye-level locations, connected riverbanks, playground, animation/audio checks and real hardware results where applicable. |

Priority: (1) get a successful normal Unity import and run the preflight; (2) prove entrance/bridge/navigation; (3) establish riverbank layout and mountain scale; (4) bring in the environment assets; (5) validate a small animated population; (6) integrate recorded audio and deliberate interactions; (7) profile and rehearse the demonstration.

The detailed asset specifications, Mixamo/animal integration workflow, desktop controls and headset checklist are in [INTEGRATION_AND_TESTING.md](INTEGRATION_AND_TESTING.md).
