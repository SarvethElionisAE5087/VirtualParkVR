# Add the real human visitors

The Phase 3 scene currently reuses the two original procedural stand-ins. They have the existing head/arm idle motion and can turn during dialogue. **No real humanoid FBX, human animation clip or humanoid Animator Controller has been imported.** The only pre-existing animation asset is an XR sample arrow. The new profile assets intentionally have empty model/clip fields.

## Files to obtain

Use one realistic, clothed adult for the guide and a second visitor if available. Obtain models and animations you are permitted to use. Mixamo requires an Adobe ID and supports bipedal humanoids; Adobe permits its assets in games under the terms described in its [Mixamo FAQ](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html). No account was accessed or download claimed during this implementation.

These are **local filenames to use**, not a claim that a particular model is currently in the Mixamo catalogue:

| Local file | Required motion / Mixamo search term | Priority |
|---|---|---|
| `Guide.fbx` | A realistic clothed adult; neutral pose, rig and textures | Required |
| `Visitor.fbx` | A second realistic adult, if available | Optional initially |
| `Idle.fbx` | Idle / standing idle | Required |
| `Walking.fbx` | Walking, with **In Place** enabled | Required for patrol |
| `Waving.fbx` | Waving / greeting | Required for the intended greeting animation |
| `Talking.fbx` | Talking / standing conversation | Optional |
| `SittingIdle.fbx` | Sitting idle, matching the bench height and orientation | Optional |
| `LookingAround.fbx` | Looking around | Optional |
| `TakingPhotographs.fbx` | Taking photo / taking pictures, plus a compatible camera prop | Optional |

Download the character with skin in FBX format suitable for Unity. Download animations for that same character without skin. Keep the original download and its license/source information. Put the model under `Assets/SerenityPeaks/External/Humans/Models` and clips under `Assets/SerenityPeaks/External/Humans/Animations`. Do not download an unrelated character pack solely to fill a slot.

## Import and validate in Unity 6000.5.10f1

1. Select the model FBX. Under **Rig**, select **Humanoid → Create From This Model**, apply, then open Configure. Check the bone mapping and neutral pose; the Avatar must be valid. Unity uses this Avatar mapping to retarget humanoid animation. [Unity 6.5 Humanoid Avatar documentation](https://docs.unity.com/en-us/engine/6000.5/manual/animation-section/animation-mecanim/avatar-creationand-setup)
2. Import matching animation FBXs as **Humanoid**. For clips exported on exactly the same skeleton, use **Copy From Other Avatar** and assign the model's Avatar. For a different skeleton, create and validate that skeleton's own Avatar before retargeting; do not force mismatched bone mappings.
3. Enable Loop Time for Idle, Walking and continuous idle activities. Disable it for a one-shot Wave. Preview every clip. Use in-place walking and bake unwanted root translation/rotation into pose for this patrol implementation; it moves the actor explicitly and disables Apply Root Motion.
4. Extract textures/materials when necessary and assign suitable **URP/Lit** materials. Verify skin, eyes, hair transparency and clothing. Inspect the model at human scale, roughly 1.6–1.9 metres for an adult; choose the scale appropriate to that character. Avoid fixing centimetre/metre import errors by scaling the entire XR rig or park.
5. Create a character prefab containing the model and its Animator with a valid Avatar. Do not include a second camera, AudioListener or player input component in a visitor prefab.

## Connect the supplied architecture

1. Open `Assets/SerenityPeaks/Phase3/Characters/GuideHumanoidProfile.asset`. Assign the character prefab and at least Idle. Assign only the clips you actually imported. `GuestHumanoidProfile.asset` is the corresponding visitor profile.
2. Select the profile asset and run **VirtualParkVR → Characters → Build controller for selected humanoid profile**. The tool rejects an invalid Avatar, missing Idle or non-humanoid clips. It creates a controller with only assigned motions, preserving older controllers rather than overwriting them. No controller is created for an empty profile.
3. The controller uses `Speed` (metres/second), `Talking` (bool), `Greet` (trigger), and `Activity` (integer). Idle/walk uses a speed blend when Walking exists. Optional activity states are Sitting=1, Looking Around=2, Photograph=3; Idle=0. Transitions use 0.22 seconds. Without Talking, the conversation uses the assigned Idle clip; without Waving, it does not pretend to wave.
4. In `VirtualPark_Main`, select the original forest-ranger visitor root. Its `ParkVisitorController` already references the guide profile. Use that component's context menu **Apply assigned humanoid profile**. It instantiates the real model as a child and hides, rather than deletes, the original stand-in visual. The original idle script is disabled for the replacement. The tool refuses a second model if an Animator is already assigned.
5. Inspect scale, ground contact, forward direction and all materials in Scene and Play views. Adjust the visual child locally if needed; preserve the host interaction collider, focus point and coordinator reference. Save the scene after verification. Repeat for the guest.
6. `ParkVisitorPatrol` is deliberately disabled and will refuse movement without a valid humanoid, Idle, Walking and controller. For an initial patrol, use only a short clear section of an existing path. Create ordered waypoint transforms outside the visitor hierarchy, assign them, and assign only that trail's MeshCollider to **Allowed Path Surfaces**. Place the visitor at the first waypoint at ground level before enabling it. Keep waypoint segments inside the path, not through a bend's corner. Patrol pauses at endpoints, stops during conversation, checks floor support and obstacles, and stops outside the configured viewer distance. Walking speed must match the clip's stride. Test one visitor before adding more.
7. For a sitting visitor, use a dedicated host with the Sitting activity and an assigned Sitting Idle clip. Align its pelvis/feet against the bench in Play Mode. Assign the visitor transform to that bench's `BenchRestPoint.Occupant`; an active occupant blocks the player rest interaction. Sitting is not automatically placed or pose-corrected by this phase.

## Remaining validation

Human retargeting, walking, real waving, sitting, photographs, transitions on a real Avatar and foot sliding cannot be verified until those files exist. Keep the two visitors initially; add a group only after their collision, dialogue and animation tests pass. Do not treat the procedural stand-ins as realistic people.
