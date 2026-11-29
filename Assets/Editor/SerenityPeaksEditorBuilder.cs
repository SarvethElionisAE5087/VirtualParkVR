using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Unity.XR.CoreUtils;

namespace SerenityPeaks.Editor
{
    /// <summary>
    /// Extends the existing VirtualPark_Main scene. It only creates the named environment root once,
    /// so running the menu command twice cannot scatter duplicate scenery through the scene.
    /// </summary>
    public static class SerenityPeaksEditorBuilder
    {
        const string ScenePath = "Assets/VirtualPark_Main.unity";
        const string EnvironmentRootName = "SERENITY PEAKS - Virtual Mountain Park";
        const string AssetRoot = "Assets/SerenityPeaks";
        const string MeshRoot = AssetRoot + "/GeneratedMeshes";
        const string MaterialRoot = AssetRoot + "/Materials";
        const string AudioRoot = AssetRoot + "/Audio";

        static TMP_FontAsset textFont;
        static Material meadow, trail, pine, pineLight, bark, rock, snow, water, waterfall, wood, roof;
        static Material flowerGold, flowerWhite, flowerCoral, visitorTeal, visitorRose, visitorSkin, brass;
        static Mesh sphereMesh, cylinderMesh, coneMesh;
        static XRInteractionManager sceneInteractionManager;
        static TeleportationProvider sceneTeleportationProvider;

        sealed class TreeData
        {
            public Vector3 position;
            public float height;
            public float radius;
            public float yaw;
        }

        sealed class MeshInstance
        {
            public Vector3 position;
            public Vector3 scale;
            public Quaternion rotation;
        }

        [MenuItem("VirtualParkVR/Build Serenity Peaks Environment")]
        public static void BuildSerenityPeaks()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);

            if (FindInScene(scene, EnvironmentRootName) != null)
            {
                Debug.LogWarning("Serenity Peaks is already in VirtualPark_Main. The builder left the existing environment untouched.");
                return;
            }

            EnsureFolder("Assets/SerenityPeaks");
            EnsureFolder(MeshRoot);
            EnsureFolder(MaterialRoot);
            EnsureFolder(AudioRoot);

            var previousRandomState = UnityEngine.Random.state;
            UnityEngine.Random.InitState(2718);
            InitializeMeshes();
            InitializeMaterials();
            var root = new GameObject(EnvironmentRootName);

            UpgradeExistingParkObjects();
            var player = ConfigureExistingXRSystem();
            SetupAtmosphereAndLighting();

            BuildTerrainAndDistantRanges(root.transform);
            BuildTrails(root.transform);
            BuildEntrance(root.transform);
            BuildLake(root.transform);
            BuildWaterfallAndCreek(root.transform, player);
            BuildBridge(root.transform);
            BuildViewpoint(root.transform);
            BuildRestGarden(root.transform);
            BuildForestAndBoulders(root.transform);
            AddExistingPathsToTeleportation();

            UnityEngine.Random.state = previousRandomState;
            UpdateBuildScenes();
            SerenityPeaks.EditorTools.SerenityFinalStabilization.Repair();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Serenity Peaks environment, existing XR rig completion, trails, waterfall audio, and build scene are ready.");
        }

        static void UpgradeExistingParkObjects()
        {
            var scene = SceneManager.GetActiveScene();
            var ground = FindInScene(scene, "Park_Ground");
            var groundRenderer = ground != null ? ground.GetComponent<MeshRenderer>() : null;
            if (groundRenderer != null)
                groundRenderer.sharedMaterial = meadow;

            var mainPath = FindInScene(scene, "Main_Path");
            if (mainPath != null && mainPath.TryGetComponent<MeshRenderer>(out var mainRenderer))
                mainRenderer.sharedMaterial = trail;
            var crossPath = FindInScene(scene, "Cross_path");
            if (crossPath != null && crossPath.TryGetComponent<MeshRenderer>(out var crossRenderer))
                crossRenderer.sharedMaterial = trail;

            var pond = FindInScene(scene, "Pond");
            if (pond == null)
                return;

            pond.name = "Serenity Lake - expanded existing Pond";
            pond.transform.position = new Vector3(24f, 0.13f, 18f);
            pond.transform.rotation = Quaternion.identity;
            pond.transform.localScale = Vector3.one;
            var filter = pond.GetComponent<MeshFilter>();
            var renderer = pond.GetComponent<MeshRenderer>();
            if (filter != null)
                filter.sharedMesh = SaveMesh(CreateLakeSurface(8.2f, 6.1f), "SerenityLakeSurface.asset");
            if (renderer != null)
            {
                renderer.sharedMaterial = water;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            var oldCollider = pond.GetComponent<Collider>();
            if (oldCollider != null)
                UnityEngine.Object.DestroyImmediate(oldCollider);
            var motion = pond.GetComponent<SerenityPeaks.WaterSurfaceMotion>() ?? pond.AddComponent<SerenityPeaks.WaterSurfaceMotion>();
            SetSerialized(motion, "motionAxis", 1);
            SetSerialized(motion, "amplitude", 0.018f);
            SetSerialized(motion, "frequency", 0.8f);
            SetSerialized(motion, "speed", 0.7f);

            BuildLakeBoundary(pond.transform);
            BuildLakeShore(pond.transform);
        }

        static Transform ConfigureExistingXRSystem()
        {
            var scene = SceneManager.GetActiveScene();
            var originObject = FindInScene(scene, "XR Origin (VR)");
            var cameraObject = FindInScene(scene, "Main Camera");
            var cameraOffsetObject = FindInScene(scene, "Camera Offset");
            if (originObject == null || cameraObject == null || cameraOffsetObject == null)
                throw new InvalidOperationException("VirtualPark_Main is missing its existing XR Origin, Main Camera, or Camera Offset.");

            var origin = originObject.GetComponent<XROrigin>();
            var camera = cameraObject.GetComponent<Camera>();
            if (origin == null || camera == null)
                throw new InvalidOperationException("The existing XR Origin or Main Camera is missing its expected Unity component.");

            var offset = cameraOffsetObject.transform;
            originObject.transform.SetPositionAndRotation(new Vector3(0f, 0f, -22f), Quaternion.identity);
            origin.Camera = camera;
            origin.CameraFloorOffsetObject = cameraOffsetObject;
            origin.CameraYOffset = 1.65f;
            offset.localPosition = new Vector3(0f, 1.65f, 0f);
            camera.farClipPlane = 240f;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab");
            if (prefab == null)
                throw new InvalidOperationException("The installed XRI 3.5.1 Starter Assets rig prefab was not found.");

            var template = PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene()) as GameObject;
            if (template == null)
                throw new InvalidOperationException("Could not instantiate the installed XRI Starter Assets rig as a setup template.");
            PrefabUtility.UnpackPrefabInstance(template, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var templateOffset = template.transform.Find("Camera Offset");
            var templateCamera = templateOffset != null ? templateOffset.Find("Main Camera") : null;
            var templateOrigin = template.GetComponent<XROrigin>();
            var templateController = template.GetComponent<CharacterController>();
            var templateModality = template.GetComponent<XRInputModalityManager>();
            var templatePoseDriver = templateCamera != null ? templateCamera.GetComponent<TrackedPoseDriver>() : null;
            if (templateOffset == null || templateCamera == null || templateOrigin == null || templateController == null || templatePoseDriver == null)
            {
                UnityEngine.Object.DestroyImmediate(template);
                throw new InvalidOperationException("The installed XRI sample rig no longer has the expected camera, tracking, or collision setup.");
            }

            var controllerTransforms = new Dictionary<string, Transform>
            {
                ["Left Controller"] = templateOffset.Find("Left Controller"),
                ["Right Controller"] = templateOffset.Find("Right Controller")
            };
            foreach (var pair in controllerTransforms)
            {
                if (pair.Value == null)
                {
                    UnityEngine.Object.DestroyImmediate(template);
                    throw new InvalidOperationException("The installed XRI sample rig is missing " + pair.Key + ".");
                }
            }

            // Use Undo's editor-safe component path while modifying the loaded scene. In batch-mode
            // Unity can return a detached native CharacterController from GameObject.AddComponent
            // on a freshly loaded additive scene, so explicitly verify the attached instance.
            var controller = originObject.GetComponent<CharacterController>();
            if (controller == null)
                controller = Undo.AddComponent<CharacterController>(originObject);
            if (controller == null || originObject.GetComponent<CharacterController>() == null)
                throw new InvalidOperationException("Unity could not attach a CharacterController to the existing XR Origin.");
            controller.height = 1.7f;
            controller.radius = 0.24f;
            controller.center = new Vector3(0f, 0.85f, 0f);
            controller.stepOffset = 0.28f;
            controller.skinWidth = 0.045f;
            controller.slopeLimit = 45f;

            var poseDriver = cameraObject.GetComponent<TrackedPoseDriver>() ?? cameraObject.AddComponent<TrackedPoseDriver>();
            EditorUtility.CopySerialized(templatePoseDriver, poseDriver);

            XRInputModalityManager modality = null;
            if (templateModality != null)
            {
                modality = originObject.GetComponent<XRInputModalityManager>() ?? originObject.AddComponent<XRInputModalityManager>();
                EditorUtility.CopySerialized(templateModality, modality);
            }

            // Reuse the XRI sample's controller, hand, teleport, and locomotion setup as children of
            // this project's original XR Origin. The template's Origin and camera are discarded.
            var templateChildren = new List<Transform>();
            for (var i = 0; i < template.transform.childCount; i++)
                templateChildren.Add(template.transform.GetChild(i));
            foreach (var child in templateChildren)
            {
                if (child == templateOffset)
                    continue;
                child.SetParent(originObject.transform, false);
            }

            var offsetChildren = new List<Transform>();
            for (var i = 0; i < templateOffset.childCount; i++)
                offsetChildren.Add(templateOffset.GetChild(i));
            foreach (var child in offsetChildren)
            {
                if (child == templateCamera)
                    continue;
                child.SetParent(offset, false);
            }

            var leftController = offset.Find("Left Controller");
            var rightController = offset.Find("Right Controller");
            if (modality != null)
            {
                SetSerialized(modality, "m_LeftController", leftController != null ? leftController.gameObject : null);
                SetSerialized(modality, "m_RightController", rightController != null ? rightController.gameObject : null);
            }

            var existingInputManager = originObject.GetComponent<UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager>();
            var objectMap = new Dictionary<UnityEngine.Object, UnityEngine.Object>
            {
                [template] = originObject,
                [template.transform] = originObject.transform,
                [templateOrigin] = origin,
                [templateOffset.gameObject] = cameraOffsetObject,
                [templateOffset] = offset,
                [templateCamera.gameObject] = cameraObject,
                [templateCamera] = cameraObject.transform,
                [templateCamera.GetComponent<Camera>()] = camera,
                [templateController] = controller,
                [templatePoseDriver] = poseDriver
            };
            if (modality != null && templateModality != null)
                objectMap[templateModality] = modality;
            var templateInputManager = template.GetComponent<UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager>();
            if (existingInputManager != null && templateInputManager != null)
                objectMap[templateInputManager] = existingInputManager;

            foreach (var component in originObject.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component is Transform)
                    continue;
                RemapSerializedReferences(component, objectMap);
            }

            UnityEngine.Object.DestroyImmediate(template);
            origin.Camera = camera;
            origin.CameraFloorOffsetObject = cameraOffsetObject;
            origin.CameraYOffset = 1.65f;

            var managerObject = GameObject.Find("XR Interaction Manager");
            XRInteractionManager interactionManager;
            if (managerObject == null)
            {
                managerObject = new GameObject("XR Interaction Manager");
                interactionManager = managerObject.AddComponent<XRInteractionManager>();
            }
            else
                interactionManager = managerObject.GetComponent<XRInteractionManager>() ?? managerObject.AddComponent<XRInteractionManager>();

            var teleportProvider = UnityEngine.Object.FindAnyObjectByType<TeleportationProvider>(FindObjectsInactive.Include);
            if (teleportProvider == null)
                throw new InvalidOperationException("The XRI template did not provide a TeleportationProvider.");

            sceneInteractionManager = interactionManager;
            sceneTeleportationProvider = teleportProvider;
            return originObject.transform;
        }

        static void RemapSerializedReferences(Component component, Dictionary<UnityEngine.Object, UnityEngine.Object> objectMap)
        {
            var serialized = new SerializedObject(component);
            var property = serialized.GetIterator();
            var changed = false;
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue == null)
                    continue;
                if (!objectMap.TryGetValue(property.objectReferenceValue, out var replacement))
                    continue;
                property.objectReferenceValue = replacement;
                changed = true;
            }
            if (changed)
                serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupAtmosphereAndLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.46f, 0.63f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.43f, 0.43f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.20f, 0.16f);
            RenderSettings.ambientIntensity = 1.1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.75f, 0.82f);
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 175f;

            var lightObject = FindInScene(SceneManager.GetActiveScene(), "Directional Light");
            if (lightObject != null && lightObject.TryGetComponent<Light>(out var sun))
            {
                sun.color = new Color(1f, 0.89f, 0.72f);
                sun.intensity = 1.15f;
                sun.shadows = LightShadows.Soft;
                lightObject.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            }
        }

        static void BuildTerrainAndDistantRanges(Transform root)
        {
            var nearPeaks = new[]
            {
                new Vector4(-46f, 21f, 22f, 31f), new Vector4(-31f, 47f, 24f, 41f),
                new Vector4(-4f, 53f, 25f, 48f), new Vector4(25f, 47f, 26f, 42f),
                new Vector4(47f, 22f, 24f, 36f), new Vector4(49f, -16f, 25f, 40f),
                new Vector4(28f, -43f, 23f, 32f), new Vector4(-4f, -48f, 25f, 38f),
                new Vector4(-42f, -34f, 24f, 40f), new Vector4(-49f, -3f, 22f, 32f)
            };

            for (var i = 0; i < nearPeaks.Length; i++)
            {
                var peak = nearPeaks[i];
                CreateMountain(root, "Alpine ridge " + (i + 1), new Vector3(peak.x, 0f, peak.y), peak.z, peak.w, i * 113 + 9, true);
            }

            var distantPeaks = new[]
            {
                new Vector4(-60f, 67f, 34f, 48f), new Vector4(-24f, 76f, 38f, 53f),
                new Vector4(19f, 78f, 39f, 54f), new Vector4(57f, 64f, 35f, 48f),
                new Vector4(72f, 14f, 32f, 44f), new Vector4(-73f, 10f, 33f, 46f)
            };
            for (var i = 0; i < distantPeaks.Length; i++)
            {
                var peak = distantPeaks[i];
                CreateMountain(root, "Misty far range " + (i + 1), new Vector3(peak.x, -1f, peak.y), peak.z, peak.w, i * 197 + 21, false);
            }

            CreateMountain(root, "Waterfall escarpment", new Vector3(-29f, 0f, 30f), 13f, 17f, 808, true);
            CreateMountain(root, "Falls western shoulder", new Vector3(-40f, 0f, 34f), 10f, 12f, 809, true);
        }

        static void CreateMountain(Transform root, string name, Vector3 position, float radius, float height, int seed, bool collidable)
        {
            var mesh = SaveMesh(CreateMountainMesh(radius, height, seed), SafeAssetName(name));
            var obj = CreateMeshObject(root, name, mesh, rock, position, Quaternion.identity, Vector3.one, collidable);
            obj.isStatic = true;
            if (height >= 34f)
            {
                var cap = CreateConeMesh(Mathf.Max(14, Mathf.RoundToInt(radius)), 0.5f, 1f);
                cap = SaveMesh(cap, SafeAssetName(name + " Snow"));
                var snowObject = CreateMeshObject(root, name + " snow crown", cap, snow,
                    position + Vector3.up * (height * 0.78f), Quaternion.Euler(0f, seed % 360, 0f),
                    new Vector3(radius * 0.25f, height * 0.18f, radius * 0.25f), false);
                snowObject.isStatic = true;
            }
        }

        static void BuildTrails(Transform root)
        {
            AddPath(root, "Entrance Trail", new[]
            {
                new Vector3(0f, .08f, -28f), new Vector3(0f, .08f, -22f), new Vector3(.2f, .08f, -16f),
                new Vector3(0f, .08f, -10f), new Vector3(0f, .08f, -4f), new Vector3(0f, .08f, 3f), new Vector3(0f, .08f, 9f)
            }, 2.6f);

            AddPath(root, "Lake Loop Trail", new[]
            {
                new Vector3(0f,.08f,8f), new Vector3(-3f,.08f,12f), new Vector3(2f,.08f,16f),
                new Vector3(8f,.08f,18f), new Vector3(13f,.08f,20f), new Vector3(16f,.08f,18f)
            }, 2.25f);

            AddPath(root, "Waterfall and River Trail", new[]
            {
                new Vector3(0f,.08f,8f), new Vector3(-5f,.08f,11f), new Vector3(-10f,.08f,11f),
                new Vector3(-15f,.13f,11f), new Vector3(-19f,.08f,15f), new Vector3(-23f,.08f,20f),
                new Vector3(-26f,.08f,23f)
            }, 2.1f);

            AddPath(root, "Ridge Viewpoint Trail", new[]
            {
                new Vector3(0f,.08f,8f), new Vector3(-1f,.15f,14f), new Vector3(1f,.34f,20f),
                new Vector3(3f,.65f,26f), new Vector3(2f,1.34f,34f)
            }, 2.1f);

            AddPath(root, "Resting Garden Trail", new[]
            {
                new Vector3(0f,.08f,0f), new Vector3(7f,.08f,-3f), new Vector3(13f,.08f,-7f),
                new Vector3(19f,.08f,-10f), new Vector3(24f,.08f,-12f)
            }, 2.0f);

            AddPath(root, "Lake East Shore Trail", new[]
            {
                new Vector3(24f,.08f,-12f), new Vector3(30f,.08f,-7f), new Vector3(34f,.08f,1f),
                new Vector3(34f,.08f,8f), new Vector3(32f,.08f,12f), new Vector3(31f,.08f,15f)
            }, 1.9f);

            AddPath(root, "Creekside Clearing Trail", new[]
            {
                new Vector3(-8f,.08f,-7f), new Vector3(-12f,.08f,-2f), new Vector3(-13f,.08f,3f),
                new Vector3(-12f,.08f,7f), new Vector3(-15f,.13f,11f)
            }, 1.85f);
        }

        static void BuildEntrance(Transform root)
        {
            var gate = new GameObject("Welcoming timber entrance").transform;
            gate.SetParent(root, false);
            gate.position = new Vector3(0f, 0f, -14.5f);

            MakeBox(gate, "West gate post", new Vector3(-3f, 1.85f, 0f), new Vector3(.52f, 3.7f, .56f), wood, true);
            MakeBox(gate, "East gate post", new Vector3(3f, 1.85f, 0f), new Vector3(.52f, 3.7f, .56f), wood, true);
            MakeBox(gate, "Carved gate lintel", new Vector3(0f, 3.72f, 0f), new Vector3(6.5f, .65f, .72f), bark, true);
            // Keep the entrance open: these preserved decorative pieces sit overhead.
            MakeBox(gate, "Gate lower brace", new Vector3(0f, 3.05f, 0f), new Vector3(5.5f, .16f, .42f), wood, true);
            for (var i = -2; i <= 2; i++)
                MakeBox(gate, "Gate timber slat", new Vector3(i * .9f, 3.35f, 0f), new Vector3(.12f, .45f, .3f), wood, true);
            MakeBox(gate, "Serenity Peaks gate sign", new Vector3(0f, 4.25f, .05f), new Vector3(5.5f, 1.05f, .24f), bark, true);
            Add3DText(gate, "SERENITY PEAKS", new Vector3(0f, 4.42f, .19f), Quaternion.identity, 4.0f, new Vector2(5.1f, .56f), new Color(.98f, .85f, .61f));
            Add3DText(gate, "VIRTUAL MOUNTAIN PARK", new Vector3(0f, 3.97f, .19f), Quaternion.identity, 1.75f, new Vector2(5.0f, .3f), new Color(.88f, .9f, .78f));

            var board = new GameObject("Welcome information board").transform;
            board.SetParent(root, false);
            board.position = new Vector3(-5.4f, 0f, -17f);
            MakeBox(board, "Information board post left", new Vector3(-1.2f, 1.25f, 0f), new Vector3(.16f, 2.5f, .18f), wood, true);
            MakeBox(board, "Information board post right", new Vector3(1.2f, 1.25f, 0f), new Vector3(.16f, 2.5f, .18f), wood, true);
            MakeBox(board, "Trail map board", new Vector3(0f, 1.88f, 0f), new Vector3(2.75f, 1.3f, .18f), wood, true);
            Add3DText(board, "WELCOME", new Vector3(0f, 2.25f, .11f), Quaternion.identity, 2.6f, new Vector2(2.5f, .36f), new Color(.99f, .88f, .65f));
            Add3DText(board, "LAKE  /  WATERFALL\nRIDGE VIEW  /  GARDEN", new Vector3(0f, 1.72f, .11f), Quaternion.identity, 1.55f, new Vector2(2.5f, .62f), new Color(.95f, .94f, .83f));

            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Interact - hear a welcome chime";
            orb.transform.SetParent(board, false);
            orb.transform.localPosition = new Vector3(0f, .78f, .32f);
            orb.transform.localScale = Vector3.one * .36f;
            orb.GetComponent<MeshRenderer>().sharedMaterial = brass;
            var simple = orb.AddComponent<XRSimpleInteractable>();
            var chime = orb.AddComponent<SerenityPeaks.ParkInfoChime>();
            SetSerialized(chime, "feedbackRenderer", orb.GetComponent<Renderer>());
            SetSerialized(simple, "m_InteractionManager", FindInteractionManager());

            BuildSpawnMarker(root);
            CreateTrailSign(root, "To the waterfall", new Vector3(-8.2f, 0f, 10f), 54f, "WATERFALL  /  BRIDGE");
            CreateTrailSign(root, "To the lake", new Vector3(9.5f, 0f, 16f), -52f, "SERENITY LAKE");
            CreateTrailSign(root, "To the ridge", new Vector3(-3.5f, 0f, 18f), -8f, "RIDGE VIEWPOINT");
            CreateTrailSign(root, "To the garden", new Vector3(13.5f, 0f, -7.6f), -25f, "RESTING GARDEN");

            CreateBoulder(root, "Entrance stone west", new Vector3(-4.2f, .34f, -14.8f), new Vector3(1.1f, .68f, .85f), rock);
            CreateBoulder(root, "Entrance stone east", new Vector3(4.2f, .28f, -14.2f), new Vector3(.9f, .56f, .73f), rock);
        }

        static GameObject BuildSpawnMarker(Transform root)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "Player start marker - Serenity Peaks entrance";
            marker.transform.SetParent(root, false);
            marker.transform.position = new Vector3(0f, .025f, -22f);
            marker.transform.localScale = new Vector3(1.3f, .025f, 1.3f);
            marker.GetComponent<MeshRenderer>().sharedMaterial = brass;
            var collider = marker.GetComponent<Collider>();
            if (collider != null)
                UnityEngine.Object.DestroyImmediate(collider);
            return marker;
        }

        static void BuildLake(Transform root)
        {
            // The existing Pond has already become the expanded lake; add the cove and benches around it.
            CreateBench(root, "Lake overlook bench", new Vector3(13f, 0f, 24f), 90f, wood);
            CreateBench(root, "Lake east bank bench", new Vector3(34f, 0f, 10f), -5f, wood);
            CreateTrailSign(root, "Lake overlook marker", new Vector3(14f, 0f, 25.5f), 180f, "SERENITY LAKE");
            CreateFlowerPatch(root, new Vector3(12f, 0f, 24f), 22, 313);
        }

        static void BuildWaterfallAndCreek(Transform root, Transform player)
        {
            var cascadeMesh = SaveMesh(CreateWaterfallMesh(4.4f, 12.5f, 14), "WaterfallCascade.asset");
            var cascade = CreateMeshObject(root, "Waterfall - animated mountain cascade", cascadeMesh, waterfall,
                new Vector3(-29f, .2f, 23.2f), Quaternion.identity, Vector3.one, false);
            var motion = cascade.AddComponent<SerenityPeaks.WaterSurfaceMotion>();
            SetSerialized(motion, "motionAxis", 0);
            SetSerialized(motion, "amplitude", .055f);
            SetSerialized(motion, "frequency", 1.6f);
            SetSerialized(motion, "speed", 2.8f);

            var streamPoints = new[]
            {
                new Vector3(-29f,.3f,23f), new Vector3(-27f,.18f,19f), new Vector3(-23f,.13f,16f),
                new Vector3(-19f,.11f,14f), new Vector3(-16f,.1f,11f), new Vector3(-13f,.09f,7f),
                new Vector3(-10f,.08f,3f), new Vector3(-8f,.08f,-2f), new Vector3(-5f,.08f,-7f)
            };
            var creekMesh = SaveMesh(CreateRibbonMesh(streamPoints, 2.7f, 4), "WaterfallCreek.asset");
            CreateMeshObject(root, "Creek flowing from the falls", creekMesh, water,
                Vector3.zero, Quaternion.identity, Vector3.one, false);

            CreateBoulder(root, "Falls boulder 1", new Vector3(-31f,.52f,21f), new Vector3(2.1f,1.1f,1.0f), rock);
            CreateBoulder(root, "Falls boulder 2", new Vector3(-26f,.4f,19.5f), new Vector3(1.65f,.8f,.9f), rock);
            CreateBoulder(root, "Falls boulder 3", new Vector3(-32f,.31f,25f), new Vector3(1.3f,.65f,.8f), rock);
            CreateBoulder(root, "Falls boulder 4", new Vector3(-24f,.36f,15.8f), new Vector3(1.35f,.72f,.8f), rock);

            var mist = new GameObject("Waterfall spray mist");
            mist.transform.SetParent(root, false);
            mist.transform.position = new Vector3(-29f, .55f, 22.6f);
            var particles = mist.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.18f, .62f);
            main.startSize = new ParticleSystem.MinMaxCurve(.12f, .5f);
            main.startColor = new Color(.78f, .93f, 1f, .28f);
            main.gravityModifier = -.035f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 10f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.2f;

            var sound = new GameObject("Waterfall audio - fades with approach");
            sound.transform.SetParent(root, false);
            sound.transform.position = new Vector3(-29f, 2f, 22.8f);
            var source = sound.AddComponent<AudioSource>();
            source.clip = LoadOrCreateWaterfallAudio();
            source.loop = true;
            source.playOnAwake = true;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 3f;
            source.maxDistance = 52f;
            source.spread = 150f;
            var proximity = sound.AddComponent<SerenityPeaks.WaterfallAudioProximity>();
            SetSerialized(proximity, "listener", player);
            SetSerialized(proximity, "audibleDistance", 48f);
            SetSerialized(proximity, "maximumVolume", .82f);

            var interaction = FindInteractionManager();
            foreach (var name in new[] { "Waterfall and River Trail", "Creekside Clearing Trail" })
            {
                var path = GameObject.Find(name);
                if (path != null)
                    AddTeleportationArea(path, interaction);
            }
        }

        static void BuildBridge(Transform root)
        {
            var bridge = new GameObject("Crossing bridge - timber footbridge").transform;
            bridge.SetParent(root, false);
            bridge.position = new Vector3(-16f, .06f, 11f);
            bridge.rotation = Quaternion.Euler(0f, 42f, 0f);
            MakeBox(bridge, "Bridge underbeam", new Vector3(0f, .05f, 0f), new Vector3(5.4f, .2f, 2.2f), bark, true);
            for (var i = 0; i < 9; i++)
                MakeBox(bridge, "Individual bridge deck plank", new Vector3(-2.35f + i * .59f, .17f, 0f), new Vector3(.54f, .13f, 2.16f), wood, true);
            foreach (var side in new[] { -1f, 1f })
            {
                for (var i = 0; i < 5; i++)
                    MakeBox(bridge, "Bridge handrail post", new Vector3(-2.3f + i * 1.15f, .77f, side * .93f), new Vector3(.12f, 1.18f, .14f), bark, true);
                MakeBox(bridge, "Bridge handrail", new Vector3(0f, 1.34f, side * .93f), new Vector3(5.2f, .18f, .18f), wood, true);
                MakeBox(bridge, "Bridge lower rail", new Vector3(0f, .55f, side * .93f), new Vector3(5.0f, .12f, .12f), wood, true);
            }
        }

        static void BuildViewpoint(Transform root)
        {
            var point = new GameObject("High valley viewpoint").transform;
            point.SetParent(root, false);
            point.position = new Vector3(2f, 1.28f, 35.7f);
            MakeBox(point, "Viewpoint timber platform", Vector3.zero, new Vector3(10f, .28f, 6.2f), wood, true);
            foreach (var x in new[] { -4.4f, 4.4f })
                foreach (var z in new[] { -2.55f, 2.55f })
                    MakeBox(point, "Viewpoint support post", new Vector3(x, -0.77f, z), new Vector3(.24f, 1.55f, .24f), bark, true);
            MakeBox(point, "Viewpoint back rail", new Vector3(0f, .68f, 2.85f), new Vector3(9.6f, .16f, .16f), wood, true);
            MakeBox(point, "Viewpoint west rail", new Vector3(-4.82f, .68f, 0f), new Vector3(.16f, .16f, 5.6f), wood, true);
            MakeBox(point, "Viewpoint east rail", new Vector3(4.82f, .68f, 0f), new Vector3(.16f, .16f, 5.6f), wood, true);
            for (var i = 0; i < 8; i++)
                MakeBox(point, "Viewpoint rail post", new Vector3(-4.4f + i * 1.25f, .35f, 2.85f), new Vector3(.12f, .74f, .12f), bark, true);
            CreateBench(root, "Ridge panorama bench", new Vector3(2f, 1.43f, 37.4f), 0f, wood);
            Add3DText(point, "VALLEY LOOKOUT", new Vector3(0f, .2f, -2.85f), Quaternion.Euler(0f, 180f, 0f), 2.1f, new Vector2(4.3f, .42f), new Color(.98f, .86f, .62f));
            CreateFlowerPatch(root, new Vector3(7f, 0f, 33f), 24, 774);
        }

        static void BuildRestGarden(Transform root)
        {
            var garden = new GameObject("Resting garden clearing").transform;
            garden.SetParent(root, false);
            garden.position = new Vector3(24f, 0f, -12f);
            MakeBox(garden, "Gazebo timber floor", new Vector3(0f, .16f, 0f), new Vector3(6.4f, .28f, 5.8f), wood, true);

            foreach (var x in new[] { -2.5f, 2.5f })
                foreach (var z in new[] { -2.15f, 2.15f })
                    MakeBox(garden, "Gazebo cedar column", new Vector3(x, 1.65f, z), new Vector3(.28f, 3.3f, .28f), bark, true);
            MakeBox(garden, "Gazebo eave beam north", new Vector3(0f, 3.25f, 2.3f), new Vector3(5.8f, .25f, .28f), wood, true);
            MakeBox(garden, "Gazebo eave beam south", new Vector3(0f, 3.25f, -2.3f), new Vector3(5.8f, .25f, .28f), wood, true);
            MakeBox(garden, "Gazebo eave beam east", new Vector3(2.55f, 3.25f, 0f), new Vector3(.28f, .25f, 4.8f), wood, true);
            MakeBox(garden, "Gazebo eave beam west", new Vector3(-2.55f, 3.25f, 0f), new Vector3(.28f, .25f, 4.8f), wood, true);
            var roofMesh = SaveMesh(CreatePyramidRoof(5.9f, 2.0f), "GazeboHipRoof.asset");
            CreateMeshObject(root, "Gazebo pitched timber roof", roofMesh, roof,
                new Vector3(24f, 3.35f, -12f), Quaternion.identity, Vector3.one, false);
            CreateBench(root, "Garden west bench", new Vector3(19.2f, 0f, -12f), 90f, wood);
            CreateBench(root, "Garden north bench", new Vector3(24f, 0f, -7.6f), 180f, wood);
            CreateFlowerPatch(root, new Vector3(20f, 0f, -8f), 36, 131);
            CreateFlowerPatch(root, new Vector3(28f, 0f, -7f), 36, 132);
            CreateVisitorStandIn(root, "Mixamo Visitor Slot - forest ranger stand-in", new Vector3(22.3f, 0f, -12.2f), visitorTeal, 882);
            CreateVisitorStandIn(root, "Mixamo Visitor Slot - garden guest stand-in", new Vector3(26f, 0f, -12.5f), visitorRose, 883);
            CreateTrailSign(root, "Garden welcome marker", new Vector3(20f, 0f, -11.4f), 25f, "REST  /  WILDFLOWERS");
        }

        static void BuildForestAndBoulders(Transform root)
        {
            var pathLines = new List<Vector3[]>
            {
                new[] { new Vector3(0,0,-28), new Vector3(0,0,-10), new Vector3(0,0,9) },
                new[] { new Vector3(0,0,8), new Vector3(8,0,18), new Vector3(16,0,18) },
                new[] { new Vector3(0,0,8), new Vector3(-15,0,11), new Vector3(-26,0,23) },
                new[] { new Vector3(0,0,8), new Vector3(3,1,26), new Vector3(2,1,35) },
                new[] { new Vector3(0,0,0), new Vector3(13,0,-7), new Vector3(24,0,-12) },
                new[] { new Vector3(24,0,-12), new Vector3(34,0,1), new Vector3(31,0,15) }
            };

            var trees = new List<TreeData>();
            for (var x = -47f; x <= 47f; x += 6.4f)
            {
                for (var z = -47f; z <= 47f; z += 6.6f)
                {
                    var px = x + UnityEngine.Random.Range(-2f, 2f);
                    var pz = z + UnityEngine.Random.Range(-2f, 2f);
                    if (UnityEngine.Random.value > .68f || Mathf.Abs(px) < 6f && pz < -24f)
                        continue;
                    if (DistanceToLines(new Vector3(px, 0f, pz), pathLines) < 4.2f)
                        continue;
                    if (new Vector2(px + 29f, pz - 23f).magnitude < 8f)
                        continue;
                    if (new Vector2((px - 24f) / 1.15f, pz - 18f).magnitude < 10.2f)
                        continue;
                    if (Mathf.Abs(px - 24f) < 6f && Mathf.Abs(pz + 12f) < 7f)
                        continue;
                    trees.Add(new TreeData
                    {
                        position = new Vector3(px, 0f, pz),
                        height = UnityEngine.Random.Range(7.3f, 10.5f),
                        radius = UnityEngine.Random.Range(1.2f, 1.8f),
                        yaw = UnityEngine.Random.Range(0f, 360f)
                    });
                }
            }
            CreateForest(root, trees);

            var rocks = new List<MeshInstance>();
            for (var i = 0; i < 112; i++)
            {
                var angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                var radius = UnityEngine.Random.Range(14f, 47f);
                var position = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                if (DistanceToLines(position, pathLines) < 2.8f)
                    continue;
                if (new Vector2((position.x - 24f) / 1.15f, position.z - 18f).magnitude < 10f)
                    continue;
                if (new Vector2(position.x + 29f, position.z - 23f).magnitude < 6f)
                    continue;
                var size = UnityEngine.Random.Range(.45f, 1.3f);
                rocks.Add(new MeshInstance
                {
                    position = position + Vector3.up * size * .3f,
                    scale = new Vector3(size * UnityEngine.Random.Range(.9f, 1.6f), size * UnityEngine.Random.Range(.5f, .95f), size),
                    rotation = Quaternion.Euler(UnityEngine.Random.Range(-16f, 16f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(-12f, 12f))
                });
            }
            var rockMesh = CombineInstances(sphereMesh, rocks, "MeadowBoulders");
            var rockObject = CreateMeshObject(root, "Meadow boulders and trail stones", rockMesh, rock, Vector3.zero, Quaternion.identity, Vector3.one, true);
            rockObject.isStatic = true;

            CreateFlowerPatch(root, new Vector3(-3f, 0f, 28f), 42, 557);
            CreateFlowerPatch(root, new Vector3(-18f, 0f, -18f), 38, 558);
        }

        static void CreateForest(Transform root, List<TreeData> trees)
        {
            var trunks = new List<MeshInstance>();
            var foliage = new List<MeshInstance>();
            foreach (var tree in trees)
            {
                var trunkHeight = tree.height * .47f;
                trunks.Add(new MeshInstance
                {
                    position = tree.position + Vector3.up * (trunkHeight * .5f),
                    scale = new Vector3(.42f, trunkHeight * .5f, .42f),
                    rotation = Quaternion.identity
                });
                var rotation = Quaternion.Euler(0f, tree.yaw, 0f);
                foliage.Add(new MeshInstance { position = tree.position + Vector3.up * (tree.height * .25f), scale = new Vector3(tree.radius * 2f, tree.height * .37f, tree.radius * 2f), rotation = rotation });
                foliage.Add(new MeshInstance { position = tree.position + Vector3.up * (tree.height * .42f), scale = new Vector3(tree.radius * 1.58f, tree.height * .34f, tree.radius * 1.58f), rotation = rotation });
                foliage.Add(new MeshInstance { position = tree.position + Vector3.up * (tree.height * .59f), scale = new Vector3(tree.radius * 1.14f, tree.height * .31f, tree.radius * 1.14f), rotation = rotation });
            }

            var trunkMesh = SaveMesh(CombineInstances(cylinderMesh, trunks, "ForestTrunks"), "ForestTrunks.asset");
            var canopyMesh = SaveMesh(CombineInstances(coneMesh, foliage, "ForestCanopies"), "ForestCanopies.asset");
            var forest = new GameObject("Pine forest - combined tree meshes").transform;
            forest.SetParent(root, false);
            var trunkObject = CreateMeshObject(forest, "Pine tree trunks", trunkMesh, bark, Vector3.zero, Quaternion.identity, Vector3.one, true);
            trunkObject.isStatic = true;
            var canopyObject = CreateMeshObject(forest, "Pine crowns", canopyMesh, pine, Vector3.zero, Quaternion.identity, Vector3.one, false);
            canopyObject.isStatic = true;

            var bushInstances = new List<MeshInstance>();
            for (var i = 0; i < 105; i++)
            {
                var angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                var radius = UnityEngine.Random.Range(8f, 43f);
                var position = new Vector3(Mathf.Cos(angle) * radius, .45f, Mathf.Sin(angle) * radius);
                if (Mathf.Abs(position.x - 24f) < 7f && Mathf.Abs(position.z + 12f) < 8f)
                    continue;
                bushInstances.Add(new MeshInstance
                {
                    position = position,
                    scale = new Vector3(UnityEngine.Random.Range(1f, 1.8f), UnityEngine.Random.Range(.55f, .95f), UnityEngine.Random.Range(.9f, 1.65f)),
                    rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f)
                });
            }
            var bushes = SaveMesh(CombineInstances(sphereMesh, bushInstances, "TrailBushes"), "TrailBushes.asset");
            var bushObject = CreateMeshObject(root, "Fern and berry shrubs", bushes, pineLight, Vector3.zero, Quaternion.identity, Vector3.one, false);
            bushObject.isStatic = true;
        }

        static void CreateFlowerPatch(Transform root, Vector3 center, int count, int seed)
        {
            var state = UnityEngine.Random.state;
            UnityEngine.Random.InitState(seed);
            var stems = new List<MeshInstance>();
            var goldHeads = new List<MeshInstance>();
            var whiteHeads = new List<MeshInstance>();
            var coralHeads = new List<MeshInstance>();
            for (var i = 0; i < count; i++)
            {
                var angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                var radius = Mathf.Sqrt(UnityEngine.Random.value) * 3.1f;
                var position = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                var height = UnityEngine.Random.Range(.28f, .72f);
                stems.Add(new MeshInstance { position = position + Vector3.up * height * .5f, scale = new Vector3(.035f, height * .5f, .035f), rotation = Quaternion.identity });
                var head = new MeshInstance
                {
                    position = position + Vector3.up * (height + .04f),
                    scale = Vector3.one * UnityEngine.Random.Range(.10f, .17f),
                    rotation = Quaternion.identity
                };
                var variant = i % 3;
                if (variant == 0) goldHeads.Add(head);
                else if (variant == 1) whiteHeads.Add(head);
                else coralHeads.Add(head);
            }
            CreateMeshObject(root, "Wildflower patch stems", CombineInstances(cylinderMesh, stems, "FlowerStems"), pineLight, Vector3.zero, Quaternion.identity, Vector3.one, false);
            CreateMeshObject(root, "Wildflower patch gold", CombineInstances(sphereMesh, goldHeads, "FlowerGold"), flowerGold, Vector3.zero, Quaternion.identity, Vector3.one, false);
            CreateMeshObject(root, "Wildflower patch ivory", CombineInstances(sphereMesh, whiteHeads, "FlowerWhite"), flowerWhite, Vector3.zero, Quaternion.identity, Vector3.one, false);
            CreateMeshObject(root, "Wildflower patch coral", CombineInstances(sphereMesh, coralHeads, "FlowerCoral"), flowerCoral, Vector3.zero, Quaternion.identity, Vector3.one, false);
            UnityEngine.Random.state = state;
        }

        static void CreateVisitorStandIn(Transform root, string name, Vector3 position, Material shirt, int seed)
        {
            var visitor = new GameObject(name).transform;
            visitor.SetParent(root, false);
            visitor.position = position;
            visitor.rotation = Quaternion.Euler(0f, seed % 360, 0f);

            var torso = MakePrimitive(visitor, "Visitor jacket", PrimitiveType.Capsule, new Vector3(0f, 1.05f, 0f), new Vector3(.63f, .72f, .43f), shirt, false);
            var head = MakePrimitive(visitor, "Visitor head", PrimitiveType.Sphere, new Vector3(0f, 1.95f, 0f), Vector3.one * .44f, visitorSkin, false);
            var leftArm = MakePrimitive(visitor, "Visitor left sleeve", PrimitiveType.Capsule, new Vector3(-.42f, 1.15f, 0f), new Vector3(.18f, .5f, .18f), shirt, false);
            var rightArm = MakePrimitive(visitor, "Visitor right sleeve", PrimitiveType.Capsule, new Vector3(.42f, 1.15f, 0f), new Vector3(.18f, .5f, .18f), shirt, false);
            leftArm.transform.localRotation = Quaternion.Euler(0f, 0f, -13f);
            rightArm.transform.localRotation = Quaternion.Euler(0f, 0f, 13f);
            MakePrimitive(visitor, "Visitor left trouser", PrimitiveType.Capsule, new Vector3(-.17f, .38f, 0f), new Vector3(.19f, .52f, .19f), bark, false);
            MakePrimitive(visitor, "Visitor right trouser", PrimitiveType.Capsule, new Vector3(.17f, .38f, 0f), new Vector3(.19f, .52f, .19f), bark, false);
            var idle = visitor.gameObject.AddComponent<SerenityPeaks.ParkVisitorIdle>();
            SetSerialized(idle, "head", head.transform);
            SetSerialized(idle, "leftArm", leftArm.transform);
            SetSerialized(idle, "rightArm", rightArm.transform);
        }

        static void CreateBench(Transform parent, string name, Vector3 position, float yaw, Material material)
        {
            var bench = new GameObject(name).transform;
            bench.SetParent(parent, false);
            bench.position = position;
            bench.rotation = Quaternion.Euler(0f, yaw, 0f);
            MakeBox(bench, "Bench seat", new Vector3(0f, .55f, 0f), new Vector3(2.1f, .14f, .58f), material, true);
            MakeBox(bench, "Bench back", new Vector3(0f, 1.05f, .24f), new Vector3(2.1f, .72f, .14f), material, true);
            foreach (var x in new[] { -.82f, .82f })
            {
                MakeBox(bench, "Bench leg", new Vector3(x, .28f, 0f), new Vector3(.14f, .56f, .16f), bark, true);
                MakeBox(bench, "Bench back support", new Vector3(x, .82f, .2f), new Vector3(.14f, .72f, .14f), bark, true);
            }
        }

        static void CreateTrailSign(Transform root, string name, Vector3 position, float yaw, string text)
        {
            var sign = new GameObject(name).transform;
            sign.SetParent(root, false);
            sign.position = position;
            sign.rotation = Quaternion.Euler(0f, yaw, 0f);
            MakeBox(sign, "Trail sign post", new Vector3(0f, 1.05f, 0f), new Vector3(.14f, 2.1f, .16f), bark, true);
            MakeBox(sign, "Trail sign plank", new Vector3(0f, 1.9f, 0f), new Vector3(2.4f, .48f, .18f), wood, true);
            Add3DText(sign, text, new Vector3(0f, 1.91f, .105f), Quaternion.identity, 1.45f, new Vector2(2.24f, .36f), new Color(.97f, .88f, .7f));
        }

        static void CreateBoulder(Transform root, string name, Vector3 position, Vector3 scale, Material material)
        {
            var boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boulder.name = name;
            boulder.transform.SetParent(root, false);
            boulder.transform.position = position;
            boulder.transform.localScale = scale;
            boulder.transform.rotation = Quaternion.Euler(UnityEngine.Random.Range(-18f, 18f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(-15f, 15f));
            boulder.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static GameObject AddPath(Transform root, string name, Vector3[] controlPoints, float width)
        {
            var mesh = SaveMesh(CreateRibbonMesh(controlPoints, width, 6), SafeAssetName(name));
            var path = CreateMeshObject(root, name, mesh, trail, Vector3.zero, Quaternion.identity, Vector3.one, true);
            path.isStatic = true;
            AddTeleportationArea(path, FindInteractionManager());
            return path;
        }

        static void AddExistingPathsToTeleportation()
        {
            var manager = FindInteractionManager();
            var scene = SceneManager.GetActiveScene();
            AddTeleportationArea(FindInScene(scene, "Main_Path"), manager);
            AddTeleportationArea(FindInScene(scene, "Cross_path"), manager);
        }

        static void AddTeleportationArea(GameObject target, XRInteractionManager manager)
        {
            if (target == null || target.GetComponent<Collider>() == null)
                return;
            var area = target.GetComponent<TeleportationArea>() ?? target.AddComponent<TeleportationArea>();
            area.interactionManager = manager;
            area.teleportationProvider = sceneTeleportationProvider;
        }

        static XRInteractionManager FindInteractionManager()
        {
            var managerObject = GameObject.Find("XR Interaction Manager");
            return managerObject != null ? managerObject.GetComponent<XRInteractionManager>() : sceneInteractionManager;
        }

        static void BuildLakeBoundary(Transform lake)
        {
            var boundary = new GameObject("Lake edge barrier - protects walking trail");
            boundary.transform.SetParent(lake, false);
            var mesh = SaveMesh(CreateLakeWallMesh(8.3f, 6.2f, 96, .78f, .3f), "SerenityLakeBoundary.asset");
            var filter = boundary.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var collider = boundary.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = false;
        }

        static void BuildLakeShore(Transform lake)
        {
            var instances = new List<MeshInstance>();
            for (var i = 0; i < 50; i++)
            {
                var angle = i * Mathf.PI * 2f / 50f;
                var gap = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, 180f));
                if (gap < 13f)
                    continue;
                var x = Mathf.Cos(angle) * UnityEngine.Random.Range(8.25f, 8.75f);
                var z = Mathf.Sin(angle) * UnityEngine.Random.Range(6.1f, 6.6f);
                var size = UnityEngine.Random.Range(.45f, .95f);
                instances.Add(new MeshInstance
                {
                    position = new Vector3(x, size * .3f, z),
                    scale = new Vector3(size * 1.5f, size * .75f, size),
                    rotation = Quaternion.Euler(UnityEngine.Random.Range(-12f, 12f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(-10f, 10f))
                });
            }
            var mesh = SaveMesh(CombineInstances(sphereMesh, instances, "SerenityLakeShore"), "SerenityLakeShore.asset");
            var shore = CreateMeshObject(lake, "Rounded lake shore stones", mesh, rock, Vector3.zero, Quaternion.identity, Vector3.one, true);
            shore.isStatic = true;
        }

        static Mesh CreateLakeSurface(float radiusX, float radiusZ)
        {
            const int segments = 96;
            var vertices = new Vector3[segments + 1];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 3];
            vertices[0] = Vector3.zero;
            uv[0] = new Vector2(.5f, .5f);
            for (var i = 0; i < segments; i++)
            {
                var angle = Mathf.PI * 2f * i / segments;
                var variation = 1f + .035f * Mathf.Sin(angle * 3f) + .018f * Mathf.Cos(angle * 7f);
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radiusX * variation, 0f, Mathf.Sin(angle) * radiusZ * variation);
                uv[i + 1] = new Vector2(.5f + Mathf.Cos(angle) * .5f, .5f + Mathf.Sin(angle) * .5f);
                var next = (i + 1) % segments;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = next + 1;
                triangles[i * 3 + 2] = i + 1;
            }
            var mesh = new Mesh { name = "Serenity Lake Surface" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh CreateLakeWallMesh(float radiusX, float radiusZ, int segments, float topY, float bottomY)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i < segments; i++)
            {
                var a = i * Mathf.PI * 2f / segments;
                var b = (i + 1) * Mathf.PI * 2f / segments;
                var middle = Mathf.LerpAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg, .5f);
                if (Mathf.Abs(Mathf.DeltaAngle(middle, 180f)) < 12.5f)
                    continue;
                var start = vertices.Count;
                var innerX = radiusX - .34f;
                var innerZ = radiusZ - .34f;
                vertices.Add(new Vector3(Mathf.Cos(a) * innerX, bottomY, Mathf.Sin(a) * innerZ));
                vertices.Add(new Vector3(Mathf.Cos(b) * innerX, bottomY, Mathf.Sin(b) * innerZ));
                vertices.Add(new Vector3(Mathf.Cos(a) * radiusX, topY, Mathf.Sin(a) * radiusZ));
                vertices.Add(new Vector3(Mathf.Cos(b) * radiusX, topY, Mathf.Sin(b) * radiusZ));
                triangles.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
            }
            var mesh = new Mesh { name = "Lake boundary collision wall", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh CreateWaterfallMesh(float width, float height, int segments)
        {
            var vertices = new Vector3[(segments + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 6];
            for (var row = 0; row <= segments; row++)
            {
                var t = row / (float)segments;
                var y = t * height;
                var bend = Mathf.Sin(t * Mathf.PI * 2.2f) * .18f;
                var ripple = Mathf.Sin(t * 20f) * .035f;
                vertices[row * 2] = new Vector3(-width * .5f + bend, y, ripple);
                vertices[row * 2 + 1] = new Vector3(width * .5f + bend, y, -ripple);
                uv[row * 2] = new Vector2(0f, t);
                uv[row * 2 + 1] = new Vector2(1f, t);
                if (row >= segments)
                    continue;
                var index = row * 6;
                var lower = row * 2;
                triangles[index] = lower;
                triangles[index + 1] = lower + 1;
                triangles[index + 2] = lower + 2;
                triangles[index + 3] = lower + 1;
                triangles[index + 4] = lower + 3;
                triangles[index + 5] = lower + 2;
            }
            var mesh = new Mesh { name = "Mountain waterfall cascade" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh CreateRibbonMesh(Vector3[] controls, float width, int subdivisions)
        {
            var points = new List<Vector3>();
            for (var segment = 0; segment < controls.Length - 1; segment++)
            {
                var p0 = controls[Mathf.Max(0, segment - 1)];
                var p1 = controls[segment];
                var p2 = controls[segment + 1];
                var p3 = controls[Mathf.Min(controls.Length - 1, segment + 2)];
                for (var j = 0; j < subdivisions; j++)
                {
                    var t = j / (float)subdivisions;
                    var t2 = t * t;
                    var t3 = t2 * t;
                    var point = .5f * ((2f * p1) + (-p0 + p2) * t + (2f*p0 - 5f*p1 + 4f*p2 - p3) * t2 + (-p0 + 3f*p1 - 3f*p2 + p3) * t3);
                    points.Add(point);
                }
            }
            points.Add(controls[controls.Length - 1]);

            var vertices = new Vector3[points.Count * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(points.Count - 1) * 6];
            var vDistance = 0f;
            for (var i = 0; i < points.Count; i++)
            {
                var previous = points[Mathf.Max(0, i - 1)];
                var next = points[Mathf.Min(points.Count - 1, i + 1)];
                var tangent = next - previous;
                tangent.y = 0f;
                if (tangent.sqrMagnitude < .0001f)
                    tangent = Vector3.forward;
                tangent.Normalize();
                var side = Vector3.Cross(Vector3.up, tangent).normalized;
                vertices[i * 2] = points[i] - side * width * .5f;
                vertices[i * 2 + 1] = points[i] + side * width * .5f;
                if (i > 0)
                    vDistance += Vector3.Distance(points[i - 1], points[i]);
                uv[i * 2] = new Vector2(0f, vDistance * .3f);
                uv[i * 2 + 1] = new Vector2(1f, vDistance * .3f);
                if (i >= points.Count - 1)
                    continue;
                var tri = i * 6;
                var current = i * 2;
                triangles[tri] = current;
                triangles[tri + 1] = current + 2;
                triangles[tri + 2] = current + 1;
                triangles[tri + 3] = current + 1;
                triangles[tri + 4] = current + 2;
                triangles[tri + 5] = current + 3;
            }

            var mesh = new Mesh { name = "Winding park trail", indexFormat = vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh CreateMountainMesh(float radius, float height, int seed)
        {
            const int sides = 18;
            var rings = new[] { .012f, .28f, .62f, .9f };
            var radial = new[] { 1.0f, .86f, .60f, .30f };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var random = new System.Random(seed);
            for (var ring = 0; ring < rings.Length; ring++)
            {
                for (var side = 0; side < sides; side++)
                {
                    var angle = side * Mathf.PI * 2f / sides;
                    var variation = .88f + (float)random.NextDouble() * .25f;
                    var r = radius * radial[ring] * variation;
                    var y = height * rings[ring] + (float)random.NextDouble() * height * .035f;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r));
                }
            }
            var peakIndex = vertices.Count;
            vertices.Add(new Vector3((float)(random.NextDouble() - .5) * radius * .1f, height, (float)(random.NextDouble() - .5) * radius * .1f));
            for (var ring = 0; ring < rings.Length - 1; ring++)
            {
                var start = ring * sides;
                var next = (ring + 1) * sides;
                for (var i = 0; i < sides; i++)
                {
                    var n = (i + 1) % sides;
                    triangles.AddRange(new[] { start + i, next + i, start + n, start + n, next + i, next + n });
                }
            }
            var topStart = (rings.Length - 1) * sides;
            for (var i = 0; i < sides; i++)
                triangles.AddRange(new[] { topStart + i, peakIndex, topStart + (i + 1) % sides });
            var mesh = new Mesh { name = "Rugged alpine ridge", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh CreateConeMesh(int sides, float baseRadius, float height)
        {
            var vertices = new Vector3[sides + 1];
            var triangles = new int[sides * 3];
            for (var i = 0; i < sides; i++)
            {
                var angle = Mathf.PI * 2f * i / sides;
                vertices[i] = new Vector3(Mathf.Cos(angle) * baseRadius, 0f, Mathf.Sin(angle) * baseRadius);
                var next = (i + 1) % sides;
                triangles[i * 3] = i;
                triangles[i * 3 + 1] = sides;
                triangles[i * 3 + 2] = next;
            }
            vertices[sides] = Vector3.up * height;
            var mesh = new Mesh { name = "Stylized pine cone" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh CreatePyramidRoof(float width, float height)
        {
            var half = width * .5f;
            var vertices = new[]
            {
                new Vector3(-half,0,-half), new Vector3(half,0,-half), new Vector3(half,0,half), new Vector3(-half,0,half),
                new Vector3(0,height,0)
            };
            var triangles = new[] { 0,4,1, 1,4,2, 2,4,3, 3,4,0, 0,1,2, 0,2,3 };
            var mesh = new Mesh { name = "Pitched gazebo roof" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh CombineInstances(Mesh source, List<MeshInstance> instances, string name)
        {
            var combine = new CombineInstance[instances.Count];
            for (var i = 0; i < instances.Count; i++)
            {
                var instance = instances[i];
                combine[i].mesh = source;
                combine[i].transform = Matrix4x4.TRS(instance.position, instance.rotation, instance.scale);
            }
            var mesh = new Mesh { name = name, indexFormat = instances.Count * source.vertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.CombineMeshes(combine, true, true);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static GameObject CreateMeshObject(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale, bool addCollider)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localRotation = rotation;
            obj.transform.localScale = scale;
            var filter = obj.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.receiveShadows = true;
            if (addCollider)
            {
                var collider = obj.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = false;
            }
            return obj;
        }

        static GameObject MakeBox(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material, bool collidable)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition;
            obj.transform.localScale = localScale;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!collidable)
            {
                var collider = obj.GetComponent<Collider>();
                if (collider != null)
                    UnityEngine.Object.DestroyImmediate(collider);
            }
            return obj;
        }

        static GameObject MakePrimitive(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 localScale, Material material, bool collidable)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition;
            obj.transform.localScale = localScale;
            var renderer = obj.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;
            if (!collidable && obj.TryGetComponent<Collider>(out var collider))
                UnityEngine.Object.DestroyImmediate(collider);
            return obj;
        }

        static GameObject Add3DText(Transform parent, string text, Vector3 localPosition, Quaternion localRotation, float fontSize, Vector2 size, Color color)
        {
            var obj = new GameObject("Text - " + text.Replace('\n', ' '));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition;
            obj.transform.localRotation = localRotation;
            var label = obj.AddComponent<TextMeshPro>();
            label.font = textFont;
            label.text = text;
            label.fontSize = fontSize;
            label.fontSizeMin = Mathf.Max(.8f, fontSize * .56f);
            label.fontSizeMax = fontSize;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.rectTransform.sizeDelta = size;
            label.margin = new Vector4(.06f, .03f, .06f, .03f);
            return obj;
        }

        static Mesh SaveMesh(Mesh mesh, string fileName)
        {
            var path = MeshRoot + "/" + SafeAssetName(fileName);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void InitializeMeshes()
        {
            sphereMesh = GetPrimitiveMesh(PrimitiveType.Sphere);
            cylinderMesh = GetPrimitiveMesh(PrimitiveType.Cylinder);
            coneMesh = SaveMesh(CreateConeMesh(14, .5f, 1f), "PineCanopyCone.asset");
            textFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (textFont == null)
                throw new InvalidOperationException("The project's existing TextMesh Pro font asset was not found.");
        }

        static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            var temp = GameObject.CreatePrimitive(type);
            var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(temp);
            return mesh;
        }

        static void InitializeMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            meadow = CreateMaterial("SerenityMeadow.mat", lit, new Color(.24f,.36f,.24f), 0f, .12f);
            trail = CreateMaterial("SerenityPackedTrail.mat", lit, new Color(.39f,.29f,.20f), 0f, .16f);
            pine = CreateMaterial("SerenityPine.mat", lit, new Color(.055f,.18f,.105f), 0f, .08f);
            pineLight = CreateMaterial("SerenityFern.mat", lit, new Color(.20f,.34f,.18f), 0f, .12f);
            bark = CreateMaterial("SerenityBark.mat", lit, new Color(.20f,.12f,.075f), 0f, .22f);
            rock = CreateMaterial("SerenitySlate.mat", lit, new Color(.31f,.35f,.36f), .05f, .26f);
            snow = CreateMaterial("SerenitySnow.mat", lit, new Color(.84f,.91f,.92f), 0f, .32f);
            water = CreateMaterial("SerenityLakeWater.mat", lit, new Color(.075f,.34f,.39f), .14f, .88f);
            waterfall = CreateMaterial("SerenityCascade.mat", lit, new Color(.47f,.79f,.86f,.79f), .02f, .72f, true);
            wood = CreateMaterial("SerenityCedar.mat", lit, new Color(.43f,.25f,.12f), 0f, .2f);
            roof = CreateMaterial("SerenityGazeboRoof.mat", lit, new Color(.16f,.22f,.18f), 0f, .24f);
            brass = CreateMaterial("SerenityWelcomeBrass.mat", lit, new Color(.83f,.51f,.16f), .45f, .66f);
            flowerGold = CreateMaterial("SerenityWildflowerGold.mat", lit, new Color(.96f,.65f,.16f), 0f, .28f);
            flowerWhite = CreateMaterial("SerenityWildflowerIvory.mat", lit, new Color(.96f,.9f,.72f), 0f, .22f);
            flowerCoral = CreateMaterial("SerenityWildflowerCoral.mat", lit, new Color(.82f,.32f,.29f), 0f, .22f);
            visitorTeal = CreateMaterial("SerenityRangerJacket.mat", lit, new Color(.17f,.32f,.29f), 0f, .2f);
            visitorRose = CreateMaterial("SerenityVisitorJacket.mat", lit, new Color(.47f,.25f,.27f), 0f, .2f);
            visitorSkin = CreateMaterial("SerenityVisitorSkin.mat", lit, new Color(.66f,.43f,.3f), 0f, .25f);
        }

        static Material CreateMaterial(string fileName, Shader shader, Color color, float metallic, float smoothness, bool transparent = false)
        {
            var path = MaterialRoot + "/" + fileName;
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(fileName) };
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (transparent)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_AlphaClip", 0f);
                material.SetFloat("_ZWrite", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static AudioClip LoadOrCreateWaterfallAudio()
        {
            const string path = AudioRoot + "/SerenityWaterfallRush.wav";
            if (!File.Exists(path))
                File.WriteAllBytes(path, CreateWaterfallWave(7, 22050, 9041));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static byte[] CreateWaterfallWave(int seconds, int sampleRate, int seed)
        {
            var count = seconds * sampleRate;
            var dataSize = count * 2;
            using (var stream = new MemoryStream(44 + dataSize))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataSize);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);

                var random = new System.Random(seed);
                var low = 0f;
                for (var i = 0; i < count; i++)
                {
                    var t = i / (float)sampleRate;
                    var white = (float)random.NextDouble() * 2f - 1f;
                    low += (white - low) * .035f;
                    var rumble = Mathf.Sin(t * 2f * Mathf.PI * 67f) * .08f + Mathf.Sin(t * 2f * Mathf.PI * 113f) * .035f;
                    var swell = .82f + .12f * Mathf.Sin(t * 2f * Mathf.PI * .17f) + .06f * Mathf.Sin(t * 2f * Mathf.PI * .39f);
                    var edgeFade = Mathf.Min(1f, Mathf.Min(t * 12f, (seconds - t) * 12f));
                    var sample = Mathf.Clamp((low * .72f + white * .34f + rumble) * swell * edgeFade, -1f, 1f);
                    writer.Write((short)(sample * 24500f));
                }
                return stream.ToArray();
            }
        }

        static float DistanceToLines(Vector3 point, List<Vector3[]> lines)
        {
            var minimum = float.MaxValue;
            foreach (var line in lines)
            {
                for (var i = 0; i < line.Length - 1; i++)
                {
                    var a = new Vector2(line[i].x, line[i].z);
                    var b = new Vector2(line[i + 1].x, line[i + 1].z);
                    var p = new Vector2(point.x, point.z);
                    var segment = b - a;
                    var t = Mathf.Clamp01(Vector2.Dot(p - a, segment) / Mathf.Max(.0001f, segment.sqrMagnitude));
                    minimum = Mathf.Min(minimum, Vector2.Distance(p, a + segment * t));
                }
            }
            return minimum;
        }

        static void SetSerialized(UnityEngine.Object target, string propertyName, object value)
        {
            if (target == null)
                return;
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(propertyName);
            if (property == null)
                return;
            if (value is UnityEngine.Object unityObject && property.propertyType == SerializedPropertyType.ObjectReference)
                property.objectReferenceValue = unityObject;
            else if (value is float number && property.propertyType == SerializedPropertyType.Float)
                property.floatValue = number;
            else if (value is int integer && property.propertyType == SerializedPropertyType.Enum)
                property.enumValueIndex = integer;
            else if (value is int integerValue && property.propertyType == SerializedPropertyType.Integer)
                property.intValue = integerValue;
            else if (value is bool boolean && property.propertyType == SerializedPropertyType.Boolean)
                property.boolValue = boolean;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void UpdateBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var foundPark = false;
            for (var i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == "Assets/Scenes/SampleScene.unity")
                    scenes[i] = new EditorBuildSettingsScene(scenes[i].path, false);
                if (scenes[i].path == ScenePath)
                {
                    scenes[i] = new EditorBuildSettingsScene(ScenePath, true);
                    foundPark = true;
                }
            }
            if (!foundPark)
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static GameObject FindInScene(Scene scene, string objectName)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return null;
            foreach (var rootObject in scene.GetRootGameObjects())
            {
                if (rootObject.name == objectName)
                    return rootObject;
                foreach (var child in rootObject.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == objectName)
                        return child.gameObject;
                }
            }
            return null;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, name);
        }

        static string SafeAssetName(string name)
        {
            var safe = name.Replace(' ', '_').Replace('-', '_').Replace('/', '_');
            if (!safe.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                safe += ".asset";
            return safe;
        }
    }
}
