# Project Overview

VirtualParkVR is an existing Unity project that presents an explorable public park inspired by a Himalayan valley. The main playable scene is `Assets/VirtualPark_Main.unity`, built with Unity 6000.5.10f1 and URP 17.5.0. The project combines an authored environment with first-person/XR exploration, scene interactions, visitors, a limited butterfly behaviour, playground activity, and spatial ambience.

## Experience

The saved scene contains mountain backdrops, a river/lake setting, a bridge and paths, viewpoints, a fountain plaza, gardens, and a playground. The existing XR Origin includes input, locomotion, teleportation, and the XR Device Simulator. Visitors and children use imported Rocketbox models and Generic animations. The interaction system connects information and journal content, bench seating, fountain control, butterflies, swings, and a physics ball.

## Status

The scene and several systems have undergone automated Unity Editor checks. Reports state the exact scope for Phase 2–6 and stabilization work. These checks do not amount to complete manual coverage, a standalone build validation, or physical-headset certification. The environment remains an active college-project build with intermediate assets and identified feature gaps.

## Unity asset control

Unity text serialization is Force Text (`m_SerializationMode: 2`) and version control is set to Visible Meta Files. Keep `.meta` files alongside every committed asset. Preserve `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/`, and the main scene. Large FBX/animation sources are selective Git LFS paths in `.gitattributes`.

## More detail

- Main introduction and setup: `README.md`
- Local install: `Documentation/Installation_Guide.md`
- Controls: `Documentation/Controls.md`
- Architecture: `Documentation/System_Architecture.md`
- Attribution: `Documentation/Asset_Attribution.md`
- Verification scope: `Documentation/Testing_Notes.md`
- Phase design and decisions: `Reports/SerenityPeaks/`