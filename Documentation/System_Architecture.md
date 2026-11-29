# System Architecture

```text
Keyboard / simulated controllers / OpenXR devices
                  │
          Unity Input System
                  │
       Existing XR Origin and camera
       ├── Continuous movement / gravity / teleportation
       ├── Controller and near-far interaction
       ├── ParkSeatedPlayer + ParkSeat
       └── AudioListener
                  │
        ParkInteractionCoordinator
       ├── ParkInteractable / dialogue UI
       ├── BenchRestPoint and seating
       ├── ParkFountain and ParkJournalBoard
       ├── ParkBall / Rigidbody and XR grab
       └── Wildlife observation interactions
                  │
        Main park scene and subsystems
       ├── Environment / water / drizzle particles
       ├── Visitor and child controllers / Animators / NavMesh
       ├── ParkButterfly behaviour / Generic rig
       ├── Swings / playground physics
       └── Ambient emitters / footsteps / UI sounds
```

## Modules

- **Input and XR:** the scene’s existing XR Origin, InputActionManager, XR Device Simulator, OpenXR settings, Input System actions, locomotion providers, and teleport areas.
- **Environment:** scene-authored meshes, URP materials, mountain/river/paths/bridge/garden/fountain/playground objects, collision surfaces, and the weather particle controller.
- **Interaction:** `ParkInteractionCoordinator` maintains a current gaze/interaction candidate and dispatches to `ParkInteractable` subclasses. `ParkDialogueView` presents prompt/dialogue UI. `BenchRestPoint`, `ParkSeat`, and `ParkSeatedPlayer` manage deliberate seating; `ParkBall`, `ParkSwing`, `ParkFountain`, and `ParkJournalBoard` own their local behaviours.
- **People and wildlife:** `ParkVisitorController`, `ParkVisitorPatrol`, `ParkChildActivity`, and Animator Controllers drive authored visitors; `ParkButterfly` manages the limited butterfly rest/flight/observe loop.
- **Physics:** Unity colliders and CharacterController support walking and boundaries; Rigidbody and XR Interaction Toolkit support the ball and interactive objects.
- **Audio:** `ParkAmbientEmitter` provides location-aware ambience and randomized calls; `WaterfallAudioProximity` fades the existing water loop; `ParkPlayerFootsteps` selects path/timber clips; swing and ball components trigger their action sounds.
- **UI and information:** TextMesh Pro and UGUI world-space panels provide prompts, dialogue, boards, the welcome cue, and journal content.

The diagram describes current scene components; it does not imply multiplayer, saved progression, or a general-purpose navigation/behaviour framework.