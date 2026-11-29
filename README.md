# VirtualParkVR — Interactive Himalayan Park in Virtual Reality

A Unity-based interactive park inspired by a Himalayan valley. The project combines a mountain and riverside environment with first-person exploration, XR simulation, animated visitors, wildlife, playground activities, and spatial ambience.

> **Project status:** a substantial interactive college-project build with recorded Editor checks. Physical-headset and standalone-build verification remain outstanding. Some scenery is procedural/blockout quality; this is not presented as a finished photorealistic production.

## Project overview

The experience extends an existing Unity scene into a walkable mountain park. Visitors can explore paths and viewpoints, approach the river, use the fountain, interact with information boards and the activity journal, rest at benches, observe butterflies, and use playground objects. The included XR Device Simulator provides a desktop development path without replacing the XR rig.

## Objectives

- Build a coherent natural setting around a mountain valley, river, paths, bridge, gardens, and playground.
- Demonstrate Unity scene and asset organization, PBR materials, lighting, physics, and interaction.
- Support first-person and XR exploration using the existing XR Origin and input system.
- Combine visitors, simple animal behaviour, playground activity, information UI, and location-aware audio.

## Features

### Implemented in the saved main scene

- Mountain backdrop, rocky/forested slopes, river and lake, crossing paths, pedestrian bridge, garden loops, fountain plaza, resting clearings, and viewpoints.
- URP materials, imported terrain/vegetation assets, restrained morning lighting, and occasional drizzle particles.
- Existing XR Origin, controller setup, XR Device Simulator, continuous locomotion, and teleportation areas.
- Eleven adult visitors and three children using the imported Rocketbox Generic rigs and available idle, walk, sit, wave, talk, look-around, and run clips. Movement and activity are limited to the authored scene behaviours; they are not a large crowd simulation.
- Bench sit/stand interactions, park dialogue/info points, a fountain display control, and a session activity journal.
- Playground swings, a grabbable/passable physics ball, child activity, and four butterflies with short flight/rest/observation behaviour.
- Spatial river/waterfall, wind, bird-call, and conversation ambience; player and child footsteps; ball-impact and swing-creak sounds; UI feedback.

### Partial, limited, or not verified

- The scene has been visually improved with imported PBR and vegetation assets, but remaining authored/procedural geometry and intermediate vegetation do not meet a universal photorealistic-production standard.
- Cat/dog/squirrel/parrot/crow behaviours and their species-specific calls are absent. The implemented wildlife feature is butterfly observation; broad generic bird ambience is present.
- Fountain and waterfall reuse the river recording. No dedicated recorded greetings, animal calls, playground voice pack, or rain recording is assigned.
- Automated Editor checks cover selected interactions, traversals, audio proximity, and scene integrity. They do not establish full-park manual coverage or physical headset performance.
- No standalone player build or target-headset test is included in this repository snapshot.

Feature history and exact test scope are recorded in `Reports/SerenityPeaks/PHASE2_REPORT.md` through `PHASE6_REPORT.md`, `Reports/SerenityPeaks/FINAL_STABILIZATION_REPORT.md`, and `Reports/SerenityPeaks/AudioBenchRepair/REPAIR_REPORT.md`.

## Screenshots

Actual Unity Game-view captures from the project are kept with the Phase 6 report:

| Entrance | Fountain plaza |
|---|---|
| ![Unity capture of the park entrance](Reports/SerenityPeaks/Phase6/entrance.png) | ![Unity capture of the fountain plaza](Reports/SerenityPeaks/Phase6/fountain.png) |

| Bridge | Playground |
|---|---|
| ![Unity capture of the pedestrian bridge](Reports/SerenityPeaks/Phase6/bridge.png) | ![Unity capture of the playground](Reports/SerenityPeaks/Phase6/playground.png) |

The images show actual Editor captures, not target-headset renders.

## Technologies

- Unity 6.5 (`6000.5.10f1`)
- Universal Render Pipeline (`17.5.0`)
- C# and Unity Input System (`1.20.0`)
- XR Interaction Toolkit (`3.5.1`), XR Management (`4.6.1`), OpenXR (`1.17.1`)
- AI Navigation (`2.0.14`), TextMesh Pro, UGUI, Unity Physics, `Rigidbody`, colliders, Animators, Particle System, `AudioSource` and `AudioListener`

Package versions are recorded in `Packages/manifest.json` and `Packages/packages-lock.json`.

## System architecture

See [`Documentation/System_Architecture.md`](Documentation/System_Architecture.md) for the project modules and their connections. In brief, Unity's Input System feeds the existing XR rig; locomotion and teleportation move the player through the environment; scene interactables dispatch through the park coordinator; physics drives the playground ball and swings; visitors, children, butterflies, ambience and UI are implemented as focused scene components.

## Installation and setup

1. Install Unity Hub and the exact Unity Editor version **6000.5.10f1**.
2. Install Git and Git LFS. Run `git lfs install` once for your user account.
3. Clone this repository, then in the project directory run `git lfs pull` if the large model/animation files were not hydrated automatically.
4. In Unity Hub, add the cloned **project root** (the folder containing `Assets`, `Packages`, and `ProjectSettings`).
5. Open it with Unity `6000.5.10f1`. Let package resolution, import, and shader compilation finish.
6. Open `Assets/VirtualPark_Main.unity`. It is enabled in `ProjectSettings/EditorBuildSettings.asset`.
7. Enter Play Mode. For desktop controls, click the Game view so it receives keyboard and mouse input.

Full commands and troubleshooting are in [`Documentation/Installation_Guide.md`](Documentation/Installation_Guide.md).

Clone and hydrate the large assets with Git LFS:

``powershell
git clone https://github.com/SarvethElionisAE5087/VirtualParkVR.git
cd VirtualParkVR
git lfs pull
`` No additional package beyond the committed manifest is required by this guide.

## Controls

The exact simulator binding names are also shown by the in-scene XR Device Simulator overlay. In desktop Play Mode, keep Game view focused. For the keyboard locomotion path, select the simulated left controller with **T**, route WASD to its **Primary 2D Axis**, then use **W/A/S/D** to move. **T** toggles selection, so avoid pressing it repeatedly. For real controllers, use the active left-thumbstick locomotion binding. Face an available bench and press **E** to sit; press **E** again or **Esc** to stand. Two benches occupied by scene visitors are intentionally unavailable.

The simulator also supports device selection/manipulation and mouse-based HMD simulation. See [`Documentation/Controls.md`](Documentation/Controls.md) before changing simulator modes; movement, controller pose manipulation, and HMD manipulation are separate input modes.

## Project structure

```text
Assets/                         Scenes, scripts, materials, prefabs and imported assets
  VirtualPark_Main.unity        Main experience scene
  Scenes/                       Other included Unity scenes
  Scripts/                      Park, player, character, audio and interaction code
  SerenityPeaks/Phase2–Phase6/  Environment, characters, wildlife, audio and phase assets
  Settings/, XR/, XRI/           Pipeline and XR settings/assets
  Samples/                      Imported XRI sample assets
Packages/                       UPM manifest and lock file
ProjectSettings/                Unity editor, input, XR, build and project settings
Documentation/                  Setup, controls, architecture, testing, attribution
Reports/                        Existing phase reports, provenance and evidence captures
Tools/                          Authoring/inspection scripts outside the player Assets tree
```

Local caches, backups, raw download staging, and the bundled third-party Blender distribution are intentionally excluded; see `.gitignore` and `Documentation/Installation_Guide.md`.

## Development environment and hardware

- Project editor: Windows development environment running Unity `6000.5.10f1`.
- A prior Editor validation session reported an RTX 5050 Laptop GPU and 16 GB RAM. This is the machine used for those checks, not a tested minimum or a guarantee of runtime frame rate.
- No formal minimum hardware specification has been measured. A current 64-bit Windows development PC, SSD, 16 GB RAM or more, and a modern DirectX-capable GPU are reasonable starting recommendations for opening the Unity Editor and importing this asset set.
- OpenXR settings are present. No physical VR headset/controller or standalone-player runtime validation is claimed.

## Current limitations

- Physical headset, standalone build, and target-device performance checks are outstanding.
- Park content is a detailed development environment, but some authored geometry/vegetation remains intermediate and further visual polish is needed.
- Several animal species and dedicated voices listed in the original vision are not implemented.
- The November 2026 audio/bench repair report records measured DSP output, simulator checks, and remaining manual speaker/keyboard confirmation.
- Unity regenerates `Library/`; a fresh clone therefore needs an initial asset import and enough free disk space.

See [`Documentation/Testing_Notes.md`](Documentation/Testing_Notes.md) and the linked phase reports for the test evidence and limits.

## Future work

- Complete a manual walk-through and performance profile on the intended VR headset.
- Continue replacing intermediate assets, tune vegetation/lighting, and profile memory/render cost on target hardware.
- Add suitable licensed species models, behaviours, calls, and character speech only when the required assets are available.
- Expand interaction coverage and verify the built-player experience.

## Credits and asset attribution

The imported assets have provenance records and bundled notices. Known sources include Microsoft Rocketbox adult/child models and Generic animation clips (MIT notice retained under `Assets/SerenityPeaks/Phase4/Licenses/` and `Phase5/Licenses/`); Poly Haven CC0 environment models/textures; ambientCG material maps; the CC0 animated butterfly by Čestmír Dammer with photo-derived wing texture by Rick Hoppmann; and CC0 sound effects/recordings. Individual source URLs and any processing notes are recorded in `Reports/SerenityPeaks/Phase2/`, `Phase4/`, `Phase5/`, and `Phase6/` provenance/audio-provenance files. See [`Documentation/Asset_Attribution.md`](Documentation/Asset_Attribution.md).

No standalone license has been selected for the VirtualParkVR project itself. Third-party notices apply to their respective assets and do not grant a license to the project as a whole. Ask the project author before reusing the project or any asset whose license is unclear.

## Author and academic information

- Student name: **[Add student name]**
- Register number: **[Add register number]**
- Department: **[Add department]**
- College: **[Add college]**
- Project guide: **[Add project guide]**
- Academic year: **[Add academic year]**

Please complete these placeholders before submitting or presenting the repository.