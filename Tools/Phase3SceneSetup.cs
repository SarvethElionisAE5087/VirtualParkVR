using System;
using System.IO;
using System.Linq;
using SerenityPeaks;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class Phase3SceneSetup
{
    const string Folder = "Assets/SerenityPeaks/Phase3";
    const string RootName = "Phase 3 - living park interactions";
    static Transform Find(string name) => SceneManager.GetActiveScene().GetRootGameObjects()
        .SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == name);
    static void Ref(UnityEngine.Object obj, string field, UnityEngine.Object value)
    { var so = new SerializedObject(obj); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Str(UnityEngine.Object obj, string field, string value)
    { var so = new SerializedObject(obj); so.FindProperty(field).stringValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    static GameObject Child(string name, Transform parent)
    { var g = new GameObject(name); g.transform.SetParent(parent, false); return g; }

    public static string Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/VirtualPark_Main.unity") throw new InvalidOperationException("Open the existing VirtualPark_Main scene first.");
        var existing = UnityEngine.Object.FindFirstObjectByType<ParkInteractionCoordinator>();
        if (existing != null)
        {
            int count = UnityEngine.Object.FindObjectsByType<ParkInteractable>(FindObjectsSortMode.None).Length;
            if (count >= 8 && UnityEngine.Object.FindFirstObjectByType<ParkDialogueView>() != null)
                return "Phase 3 already configured; preserved all objects and dialogue edits without duplication.";
            throw new InvalidOperationException("Partial Phase 3 setup detected. Inspect it before retrying; no existing content was replaced.");
        }
        foreach (var sub in new[] { "", "/Dialogue", "/Characters", "/Input" }) Directory.CreateDirectory(Folder + sub);
        AssetDatabase.Refresh();
        var inputs = CreateInputs();
        var root = Child(RootName, null);
        var coordinator = root.AddComponent<ParkInteractionCoordinator>();
        var camera = Camera.main;
        Ref(coordinator, "viewer", camera.transform);
        Ref(coordinator, "playerRoot", Find("XR Origin (VR)"));
        Ref(coordinator, "interactionInputs", inputs);
        var view = BuildUI(root.transform, camera);
        Ref(coordinator, "view", view);
        ConfigureEventSystem(root.transform, inputs);
        var simulator = UnityEngine.Object.FindFirstObjectByType<XRDeviceSimulator>();
        simulator.keyboardYTranslateAction = ActionRef(inputs, "SimulatorOverrides/Height");
        simulator.stopManipulationAction = ActionRef(inputs, "SimulatorOverrides/StopManipulation");
        EditorUtility.SetDirty(simulator);
        PrefabUtility.RecordPrefabInstancePropertyModifications(simulator);
        foreach (var interactor in UnityEngine.Object.FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None))
        { interactor.enableUIInteraction = true; EditorUtility.SetDirty(interactor); PrefabUtility.RecordPrefabInstancePropertyModifications(interactor); }

        var guideData = Dialogue("Guide", "Your park guide", "A QUIET MORNING IN THE VALLEY",
            Page("Welcome to Serenity Peaks", "Good morning. Take your time here. You can follow the river, cross the timber bridge, or climb the gentle path to the mountain viewpoint. I can help you choose a route."),
            Page("Follow the river", "From the entrance, take the path to your left toward the river. Follow the near bank north to the timber bridge. Cross there to explore the opposite bank, then return over the same bridge."),
            Page("A wider view", "The ridge trail leads to a raised timber platform beyond the lake. Pause there to see the overlapping mountain ridges. The benches along the water offer a quieter, closer view of the valley."),
            Page("Leave room for nature", "Keep the paths clear, leave plants and stones where they are, and give wildlife space when you encounter it. The garden and playground are on the eastern side of the park. Enjoy your walk."));
        var guestData = Dialogue("Guest", "A fellow visitor", "BY THE RESTING GARDEN",
            Page("A peaceful place to stop", "I like to pause here before walking up to the viewpoint. The light changes the look of the ridges as you turn toward the valley. There is no need to hurry."),
            Page("Try the other bank", "If you have only seen this side, the timber bridge connects to a second riverside path. It is a lovely place to look back toward the falls."));
        var guide = ConfigureVisitor("Mixamo Visitor Slot - forest ranger stand-in", new Vector3(3.1f, 0, -10.7f), 210, coordinator, guideData, "Talk to the park guide", "GuideHumanoidProfile");
        ConfigureVisitor("Mixamo Visitor Slot - garden guest stand-in", new Vector3(26, 0, -12.5f), 163, coordinator, guestData, "Talk to the visitor", "GuestHumanoidProfile");
        AddLabel(guide.transform, "Park guide", new Vector3(0, 2.15f, 0));

        var welcome = Dialogue("Welcome", "Welcome to Serenity Peaks", "PARK INFORMATION",
            Page("Choose your first walk", "The river paths and timber bridge lie to the west. Continue north toward the lake and mountain viewpoint, or follow the garden path east toward the resting garden and playground."),
            Page("Explore at your own pace", "Approach a marked visitor, sign or bench and press E, or aim and select with a controller. Press Enter to continue reading and Escape to close. You can also use the panel buttons. Walk away to end an interaction."));
        var board = Find("Welcome information board");
        var chime = board.GetComponentInChildren<ParkInfoChime>();
        // Reuse the existing XR welcome target; proximity validation now gates its feedback.
        var welcomeTarget = ConfigureTarget(chime.gameObject, board, coordinator, welcome, "Read the park information", new Vector3(0, 1.55f, -.15f));
        var chimeSettings = new SerializedObject(chime);
        chimeSettings.FindProperty("respondToXRSelection").boolValue = false;
        chimeSettings.ApplyModifiedPropertiesWithoutUndo();
        var targetSettings = new SerializedObject(welcomeTarget);
        var openEvent = typeof(ParkInteractable).GetField("onOpened", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(welcomeTarget) as UnityEngine.Events.UnityEvent;
        var closeEvent = typeof(ParkInteractable).GetField("onClosed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(welcomeTarget) as UnityEngine.Events.UnityEvent;
        UnityEventTools.AddPersistentListener(openEvent, chime.PlayFeedback);
        UnityEventTools.AddPersistentListener(closeEvent, chime.StopFeedback);
        EditorUtility.SetDirty(welcomeTarget);
        // The map surface also belongs to this same existing interactable, not a competing second target.
        var mapCollider = Find("Trail map board").GetComponent<Collider>();
        var welcomeXR = chime.GetComponent<XRSimpleInteractable>();
        if (!welcomeXR.colliders.Contains(mapCollider)) welcomeXR.colliders.Add(mapCollider);
        EditorUtility.SetDirty(welcomeXR);

        ConfigureTarget(Find("To the waterfall").gameObject, null, coordinator,
            Dialogue("River", "River and timber bridge", "RIVERSIDE ROUTE",
                Page("Two banks, one connected walk", "The winding channel leads toward the falls. The timber bridge connects the gravel paths on both banks. Stay on the paths and bridge deck; the riverbed is outside the walking route."),
                Page("Watch the water", "From the bridge, look upstream toward the falls and downstream along the curving riverbanks. Please keep the crossing clear for other visitors.")),
            "Read about the river and bridge", new Vector3(0, 1.65f, -.15f));
        ConfigureTarget(Find("To the ridge").gameObject, null, coordinator,
            Dialogue("Mountains", "The mountain viewpoint", "HIGH VALLEY PANORAMA",
                Page("Look beyond the nearest ridge", "Follow the ridge trail north to the timber viewing platform. From there, look across the lower slopes toward the snow-covered peaks and the more distant ridges."),
                Page("A place to pause", "The raised viewpoint and nearby bench give you a broad view of the valley. Return by the same path toward the lake, or continue your exploration along the riverbank.")),
            "Read about the mountain viewpoint", new Vector3(0, 1.65f, -.15f));
        ConfigureTarget(Find("Lake overlook marker").gameObject, null, coordinator,
            Dialogue("Lake", "At the water's edge", "LAKE OVERLOOK",
                Page("A quiet observation point", "Take a moment to look across the water toward the lower slopes. The connected lake trail returns to the central park. Keep to the path and leave the waterside plants undisturbed.")),
            "Read the waterside information", new Vector3(0, 1.65f, -.15f));
        ConfigureBench("Garden west bench", coordinator,
            Dialogue("RiversideRest", "A pause beside the river", "RIVERSIDE BENCH",
                Page("Enjoy the view", "This bench faces the water and mountain scenery. Take a quiet moment here, then choose Return to the park or press Escape when you are ready to explore again.")));
        ConfigureBench("Ridge panorama bench", coordinator,
            Dialogue("MountainRest", "A pause above the valley", "MOUNTAIN VIEWPOINT BENCH",
                Page("Take in the panorama", "Look across the lake and the layered mountain skyline. When you are ready, choose Return to the park or press Escape, then follow the trail back down to the main park.")));

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Saved Phase 3 in the existing main scene: two visitor interactions, four information points, two bench rest points, one world-space panel and the preserved XR rig. No human FBX or clip was available.";
    }

    static ParkDialogue.Page Page(string heading, string body) => new ParkDialogue.Page { heading = heading, body = body };
    static ParkDialogue Dialogue(string name, string title, string category, params ParkDialogue.Page[] pages)
    {
        string path = Folder + "/Dialogue/" + name + ".asset";
        var data = AssetDatabase.LoadAssetAtPath<ParkDialogue>(path);
        if (data != null) return data;
        data = ScriptableObject.CreateInstance<ParkDialogue>(); data.title = title; data.category = category; data.pages = pages;
        AssetDatabase.CreateAsset(data, path); return data;
    }

    static GameObject ConfigureVisitor(string name, Vector3 pos, float yaw, ParkInteractionCoordinator manager,
        ParkDialogue dialogue, string prompt, string profileName)
    {
        var root = Find(name).gameObject;
        root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        var visual = Child("Placeholder visual - replace with imported humanoid", root.transform);
        foreach (var child in root.transform.Cast<Transform>().Where(t => t != visual.transform).ToArray()) child.SetParent(visual.transform, false);
        visual.transform.localScale = Vector3.one * .82f;
        var ground = Ground(pos);
        float min = visual.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y);
        root.transform.position += Vector3.up * (ground - min);
        var capsule = root.AddComponent<CapsuleCollider>(); capsule.center = new Vector3(0, .87f, 0); capsule.height = 1.74f; capsule.radius = .27f;
        var visitor = root.AddComponent<ParkVisitorController>();
        Ref(visitor, "visualRoot", root.transform);
        Ref(visitor, "placeholderVisuals", visual.transform);
        Ref(visitor, "placeholderIdle", root.GetComponent<ParkVisitorIdle>());
        var profile = ScriptableObject.CreateInstance<ParkHumanoidProfile>();
        AssetDatabase.CreateAsset(profile, Folder + "/Characters/" + profileName + ".asset");
        Ref(visitor, "profile", profile);
        var target = ConfigureTarget(root, null, manager, dialogue, prompt, new Vector3(0, 1.35f, 0));
        Ref(target, "visitor", visitor);
        var patrol = root.AddComponent<ParkVisitorPatrol>();
        Ref(patrol, "visitor", visitor); Ref(patrol, "viewer", Camera.main.transform);
        patrol.enabled = false; // No walk clip: never slide stand-ins around pretending to walk.
        return root;
    }

    static float Ground(Vector3 p)
    {
        var hits = Physics.RaycastAll(p + Vector3.up * 10, Vector3.down, 20, ~0, QueryTriggerInteraction.Ignore);
        return hits.Where(h => h.collider is MeshCollider && h.normal.y > .85f).OrderBy(h => h.distance).First().point.y;
    }

    static ParkInteractable ConfigureTarget(GameObject go, Transform visibleRoot, ParkInteractionCoordinator coordinator,
        ParkDialogue data, string prompt, Vector3 focusLocal)
    {
        var xr = go.GetComponent<XRSimpleInteractable>() ?? go.AddComponent<XRSimpleInteractable>();
        if (xr.colliders.Count == 0) xr.colliders.AddRange(go.GetComponentsInChildren<Collider>());
        var target = go.GetComponent<ParkInteractable>() ?? go.AddComponent<ParkInteractable>();
        var focus = Child("Phase 3 interaction focus", visibleRoot != null ? visibleRoot : go.transform).transform;
        focus.localPosition = focusLocal;
        Ref(target, "focusPoint", focus); Ref(target, "visibilityRoot", visibleRoot != null ? visibleRoot : go.transform);
        Ref(target, "coordinator", coordinator); Ref(target, "dialogue", data); Str(target, "prompt", prompt);
        return target;
    }

    static void ConfigureBench(string name, ParkInteractionCoordinator coordinator, ParkDialogue data)
    {
        var go = Find(name).gameObject;
        go.AddComponent<BenchRestPoint>();
        ConfigureTarget(go, null, coordinator, data, "Pause at the bench", new Vector3(0, .9f, 0));
    }

    static InputActionAsset CreateInputs()
    {
        string path = Folder + "/Input/ParkInteractions.inputactions";
        var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<InputActionAsset>();
        var park = asset.AddActionMap("Park");
        park.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
        park.AddAction("Close", InputActionType.Button, "<Keyboard>/escape");
        park.AddAction("Next", InputActionType.Button, "<Keyboard>/enter");
        var sim = asset.AddActionMap("SimulatorOverrides");
        sim.AddAction("Height", InputActionType.Value, expectedControlLayout: "Axis").AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/pageDown").With("Positive", "<Keyboard>/pageUp");
        sim.AddAction("StopManipulation", InputActionType.Button, "<Keyboard>/backquote");
        var ui = asset.AddActionMap("UI");
        ui.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
        ui.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
        ui.AddAction("Scroll", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");
        ui.AddAction("Submit", InputActionType.Button);
        ui.AddAction("Cancel", InputActionType.Button);
        ui.AddAction("Navigate", InputActionType.PassThrough, expectedControlLayout: "Vector2");
        File.WriteAllText(path, asset.ToJson()); UnityEngine.Object.DestroyImmediate(asset);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
    }

    static InputActionReference ActionRef(InputActionAsset asset, string path)
    {
        var action = asset.FindAction(path, true);
        return AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(asset)).OfType<InputActionReference>().First(r => r.action.id == action.id);
    }

    static void ConfigureEventSystem(Transform parent, InputActionAsset inputs)
    {
        var events = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (events.Length > 1) throw new InvalidOperationException("Multiple EventSystems already exist; inspect before proceeding.");
        var es = events.Length == 1 ? events[0] : Child("Park EventSystem", parent).AddComponent<EventSystem>();
        var module = es.GetComponent<XRUIInputModule>() ?? es.gameObject.AddComponent<XRUIInputModule>();
        module.activeInputMode = XRUIInputModule.ActiveInputMode.InputSystemActions;
        module.enableBuiltinActionsAsFallback = false; module.enableMouseInput = true; module.enableXRInput = true;
        module.enableGamepadInput = false; module.enableJoystickInput = false;
        module.pointAction = ActionRef(inputs, "UI/Point"); module.leftClickAction = ActionRef(inputs, "UI/Click");
        module.scrollWheelAction = ActionRef(inputs, "UI/Scroll"); module.submitAction = ActionRef(inputs, "UI/Submit");
        module.cancelAction = ActionRef(inputs, "UI/Cancel"); module.navigateAction = ActionRef(inputs, "UI/Navigate");
    }

    static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
    static readonly Color Ink = new Color(.065f, .145f, .14f, .98f), Paper = new Color(.94f, .965f, .94f), Accent = new Color(.84f, .72f, .45f);
    static RectTransform Rect(string name, Transform parent, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)); var t = (RectTransform)go.transform; t.SetParent(parent, false); t.sizeDelta = size; return t;
    }
    static void TopLeft(RectTransform rt, float x, float y)
    { rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(x, -y); }
    static TMP_Text Text(string name, Transform parent, float x, float y, float w, float h, float size, Color color)
    {
        var rt = Rect(name, parent, new Vector2(w, h)); TopLeft(rt, x, y);
        var text = rt.gameObject.AddComponent<TextMeshProUGUI>(); text.font = Font; text.fontSize = size; text.color = color;
        text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Truncate; text.raycastTarget = false;
        return text;
    }
    static UnityEngine.UI.Image Image(RectTransform rect, Color color, bool raycast = false)
    { var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = color; image.raycastTarget = raycast; return image; }
    static UnityEngine.UI.Button Button(string name, Transform parent, float x, float y, float w, string label, bool primary, out TMP_Text text)
    {
        var rt = Rect(name, parent, new Vector2(w, 64)); TopLeft(rt, x, y);
        var image = Image(rt, primary ? Accent : new Color(.13f, .24f, .23f), true);
        var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
        button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
        text = Text("Label", rt, 12, 10, w - 24, 44, 28, primary ? Ink : Paper); text.text = label;
        text.alignment = TextAlignmentOptions.Center;
        return button;
    }
    static ParkDialogueView BuildUI(Transform parent, Camera camera)
    {
        var rt = Rect("Park dialogue canvas", parent, new Vector2(920, 570)); rt.localScale = Vector3.one * .0016f;
        rt.position = camera.transform.position + camera.transform.forward * 1.65f;
        var canvas = rt.gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = camera;
        var scaler = rt.gameObject.AddComponent<UnityEngine.UI.CanvasScaler>(); scaler.dynamicPixelsPerUnit = 12;
        rt.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>(); rt.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
        var view = rt.gameObject.AddComponent<ParkDialogueView>();
        var prompt = Rect("Interaction prompt", rt, new Vector2(630, 110)); Image(prompt, Ink);
        var promptText = Text("Prompt text", prompt, 20, 14, 590, 88, 31, Paper); promptText.alignment = TextAlignmentOptions.Center;
        var panel = Rect("Dialogue panel", rt, new Vector2(920, 570)); Image(panel, Ink, true);
        var stripe = Rect("Morning accent", panel, new Vector2(920, 5)); TopLeft(stripe, 0, 0); Image(stripe, Accent);
        var category = Text("Category", panel, 38, 28, 844, 35, 23, Accent);
        var title = Text("Title", panel, 38, 68, 844, 64, 43, Paper);
        var heading = Text("Heading", panel, 38, 151, 844, 52, 31, Accent);
        var body = Text("Body", panel, 38, 207, 844, 206, 29, Paper);
        var page = Text("Page and keyboard hints", panel, 38, 423, 844, 34, 21, new Color(.71f, .81f, .77f));
        var close = Button("Close", panel, 38, 478, 190, "Close", false, out var closeText);
        var next = Button("Continue", panel, 518, 478, 364, "Continue", true, out var nextText);
        Ref(view, "promptRoot", prompt.gameObject); Ref(view, "panelRoot", panel.gameObject); Ref(view, "promptText", promptText);
        Ref(view, "titleText", title); Ref(view, "categoryText", category); Ref(view, "headingText", heading); Ref(view, "bodyText", body);
        Ref(view, "pageText", page); Ref(view, "nextText", nextText); Ref(view, "nextButton", next); Ref(view, "closeButton", close);
        var audio = rt.gameObject.AddComponent<AudioSource>(); audio.playOnAwake = false; audio.loop = false; audio.spatialBlend = 0;
        Ref(view, "uiAudio", audio); Ref(view, "clickClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/DemoAssets/Audio/Button Pop.wav"));
        prompt.gameObject.SetActive(false); panel.gameObject.SetActive(false);
        return view;
    }

    static void AddLabel(Transform parent, string value, Vector3 localPosition)
    {
        var go = Child("Guide identification", parent); go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(0, 180, 0);
        var label = go.AddComponent<TextMeshPro>(); label.font = Font; label.text = value;
        label.fontSize = 2.4f; label.color = Paper; label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(2.4f, .35f);
    }
}
