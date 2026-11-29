using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SerenityPeaks;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public static class Phase4InteractionQA
{
    const string Folder = "Reports/SerenityPeaks/Phase4/";
    static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
    static Transform Named(string name) => UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
        .SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == name);
    public static string Audit()
    {
        var all = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var targets = UnityEngine.Object.FindObjectsByType<ParkInteractable>();
        var missing = all.Where(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0).Select(t=>t.name).ToArray();
        var broken = all.SelectMany(t=>t.GetComponents<Renderer>()).Where(r=>r.enabled && r.gameObject.activeInHierarchy && r.sharedMaterials.Any(m=>m==null || m.shader==null || !m.shader.isSupported)).Select(r=>r.name).ToArray();
        var report = new JObject {
            ["scene"] = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
            ["compiling"] = EditorApplication.isCompiling,
            ["missingScripts"] = JArray.FromObject(missing), ["brokenMaterials"] = JArray.FromObject(broken),
            ["origins"] = UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>().Length,
            ["cameras"] = UnityEngine.Object.FindObjectsByType<Camera>().Length,
            ["listeners"] = UnityEngine.Object.FindObjectsByType<AudioListener>().Length,
            ["eventSystems"] = UnityEngine.Object.FindObjectsByType<EventSystem>().Length,
            ["coordinators"] = UnityEngine.Object.FindObjectsByType<ParkInteractionCoordinator>().Length,
            ["targets"] = JArray.FromObject(targets.Select(t=>new {t.name, prompt=t.Prompt, validData=t.Dialogue!=null&&t.Dialogue.HasContent,
                pageCount=t.Dialogue!=null?t.Dialogue.pages.Length:0, colliderCount=t.GetComponent<XRSimpleInteractable>().colliders.Count,
                managerAssigned=t.Coordinator!=null, focus=t.Focus.ToString()})),
            ["humanAnimationAssets"] = JArray.FromObject(AssetDatabase.FindAssets("t:AnimationClip",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p=>AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Any(a=>a.isHumanMotion))),
            ["visitors"] = JArray.FromObject(UnityEngine.Object.FindObjectsByType<ParkVisitorController>().Select(v=>new {v.name, v.HasHumanoid, v.CanWalk})),
            ["nearFarUIEnabled"] = JArray.FromObject(UnityEngine.Object.FindObjectsByType<NearFarInteractor>().Select(i=>i.enableUIInteraction))
        };
        File.WriteAllText(Folder+"scene-audit.json",report.ToString());
        return report.ToString();
    }

    public static async Task<string> Interactions()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Run this in Play Mode.");
        var manager = UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();
        var view = UnityEngine.Object.FindAnyObjectByType<ParkDialogueView>();
        var camera = Camera.main;
        var origin = camera.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
        var targets = UnityEngine.Object.FindObjectsByType<ParkInteractable>();
        var guide = targets.Single(t=>t.Dialogue.name=="Guide");
        var guest = targets.Single(t=>t.Dialogue.name=="Guest");
        var keyboard = Keyboard.current;
        var tracked = camera.GetComponent<TrackedPoseDriver>();
        bool trackedEnabled = tracked != null && tracked.enabled;
        var position = camera.transform.localPosition; var rotation = camera.transform.localRotation;
        var originPosition = origin.transform.position; var originRotation = origin.transform.rotation;
        var cc = origin.GetComponent<CharacterController>(); bool ccEnabled=cc.enabled;
        var results = new JArray();
        GameObject blocker = null, occupant = null;
        AudioClip tone = null; AudioSource voice = null;
        UnityEngine.Events.UnityAction countOpen = null;
        var openEvent = typeof(ParkInteractable).GetField("onOpened",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(guide) as UnityEngine.Events.UnityEvent;
        try
        {
            if(tracked!=null)tracked.enabled=false;
            cc.enabled=false;
            Check("exactly one XR rig, camera and listener", UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>().Length==1 &&
                UnityEngine.Object.FindObjectsByType<Camera>().Length==1 && UnityEngine.Object.FindObjectsByType<AudioListener>().Length==1);
            Check("keyboard and mouse available", keyboard!=null && Mouse.current!=null);
            Check("eight valid interaction points", targets.Length==8 && targets.All(t=>t.Dialogue!=null && t.Dialogue.HasContent));
            foreach(var target in targets)
            {
                manager.Close(); await Task.Delay(300);
                PlaceNear(target); manager.RefreshCandidate();
                bool reachable = manager.CanReach(target);
                bool opened = manager.TryBegin(target);
                Check("open and close: "+target.Dialogue.title, reachable && opened && manager.Active==target && view.PanelVisible,
                    "viewer="+camera.transform.position+" focus="+target.Focus);
                manager.Close(); Check("closed: "+target.Dialogue.title, manager.Active==null && !view.PanelVisible);
            }
            await Task.Delay(300);
            camera.transform.position=guide.Focus+Vector3.back*8; camera.transform.LookAt(guide.Focus); Physics.SyncTransforms();
            manager.RefreshCandidate();
            Check("distant interaction rejected", !manager.TryBegin(guide));
            PlaceNear(guide);
            blocker=GameObject.CreatePrimitive(PrimitiveType.Cube); blocker.name="Temporary QA sightline blocker";
            blocker.transform.position=Vector3.Lerp(camera.transform.position,guide.Focus,.5f); blocker.transform.localScale=Vector3.one*.8f; Physics.SyncTransforms();
            Check("occluded interaction rejected", !manager.TryBegin(guide));
            UnityEngine.Object.DestroyImmediate(blocker); blocker=null;
            await Task.Delay(300); PlaceNear(guide); manager.RefreshCandidate();
            Check("look and range produce a prompt",manager.Candidate==guide && view.PromptVisible);
            camera.transform.rotation=Quaternion.LookRotation(-camera.transform.forward); manager.RefreshCandidate();
            Check("looking away hides the prompt",manager.Candidate!=guide);
            PlaceNear(guide); await Task.Delay(200);
            int openings=0; countOpen=()=>openings++; openEvent.AddListener(countOpen);
            await KeyPress(Key.E,180);
            Check("E opens the selected guide",manager.Active==guide && view.PanelVisible);
            Check("second request cannot replace active dialogue",!manager.TryBegin(guest) && !manager.TryBegin(guide) && manager.Active==guide);
            await Task.Delay(450);
            Check("greeting opens once while nearby",openings==1,"open events="+openings);
            await KeyPress(Key.Enter);
            Check("Enter advances exactly one page",manager.PageIndex==1);
            Capture("guide-dialogue.png");
            CheckText();
            await KeyPress(Key.Escape);
            Check("Escape closes and restores exploration",manager.Active==null && !view.PanelVisible);
            await Task.Delay(350); manager.RefreshCandidate();
            Check("prompt returns after close",manager.Candidate==guide && view.PromptVisible);
            Capture("guide-prompt.png");

            var interactionManager=UnityEngine.Object.FindAnyObjectByType<XRInteractionManager>();
            var interactor=UnityEngine.Object.FindObjectsByType<NearFarInteractor>().First();
            var xr=guide.GetComponent<XRSimpleInteractable>();
            interactionManager.SelectEnter((IXRSelectInteractor)interactor,(IXRSelectInteractable)xr);
            Check("existing XRI select event opens guide",manager.Active==guide);
            interactionManager.SelectExit((IXRSelectInteractor)interactor,(IXRSelectInteractable)xr);
            manager.Close(); await Task.Delay(300);

            var bench=targets.OfType<BenchRestPoint>().First(); PlaceNear(bench);
            var poseBefore=camera.transform.position; var rigBefore=origin.transform.position;
            manager.TryBegin(bench);
            Check("bench rest preserves tracked rig and viewpoint",manager.Active==bench && camera.transform.position==poseBefore && origin.transform.position==rigBefore);
            Capture("bench-rest.png"); CheckText();
            manager.Close(); await Task.Delay(300);
            occupant=new GameObject("Temporary QA bench occupant"); bench.SetOccupant(occupant.transform);
            Check("occupied bench cannot be used", !bench.Available && !manager.TryBegin(bench));
            bench.SetOccupant(null); UnityEngine.Object.DestroyImmediate(occupant); occupant=null;

            var info=targets.First(t=>t.Dialogue.name=="Welcome"); PlaceNear(info); await Task.Delay(300);
            manager.TryBegin(info); CheckText(); Capture("welcome-information.png");
            var closeButton=Field<UnityEngine.UI.Button>(view,"closeButton");
            ExecuteEvents.Execute(closeButton.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
            Check("UI close button is wired",manager.Active==null);
            await Task.Delay(300); manager.TryBegin(info);
            var nextButton=Field<UnityEngine.UI.Button>(view,"nextButton");
            ExecuteEvents.Execute(nextButton.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
            Check("UI continue button is wired",manager.PageIndex==1);
            manager.Close(); await Task.Delay(300); manager.TryBegin(info);
            await MouseClick(nextButton);
            Check("mouse pointer raycast and click advances the panel", manager.PageIndex==1);
            await MouseClick(closeButton);
            Check("mouse pointer raycast and click closes the panel",manager.Active==null);
            await Task.Delay(300); manager.TryBegin(info);
            camera.transform.position+=Vector3.back*12;
            await Task.Delay(250);
            Check("walking out of range closes the panel",manager.Active==null && !view.PanelVisible);

            await Task.Delay(300); PlaceNear(guide);
            // A silent temporary tone exercises optional voice ownership, not final audio content.
            tone=AudioClip.Create("Temporary QA voice",44100,1,44100,false);
            voice=guide.gameObject.AddComponent<AudioSource>(); voice.playOnAwake=false; voice.volume=0;
            typeof(ParkInteractable).GetField("voiceSource",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(guide,voice);
            manager.TryBegin(guide); guide.PlayVoice(tone); await Task.Delay(50);
            Check("optional assigned voice starts",voice.isPlaying);
            manager.Close(); Check("dialogue close stops voice",!voice.isPlaying && voice.clip==null);
            typeof(ParkInteractable).GetField("voiceSource",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(guide,null);
            UnityEngine.Object.DestroyImmediate(voice);voice=null;UnityEngine.Object.DestroyImmediate(tone);tone=null;
            Check("every enabled patrol has real animation assets",UnityEngine.Object.FindObjectsByType<ParkVisitorPatrol>().All(p=>!p.enabled || p.Ready));
            var sim=UnityEngine.Object.FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator>();
            Check("E and Escape no longer conflict with simulator overrides",sim.keyboardYTranslateAction.action.bindings.Any(b=>b.effectivePath=="<Keyboard>/pageUp") &&
                !sim.keyboardYTranslateAction.action.bindings.Any(b=>b.effectivePath=="<Keyboard>/e") && sim.stopManipulationAction.action.bindings.Any(b=>b.effectivePath=="<Keyboard>/backquote"));
        }
        finally
        {
            manager.Close();
            if(countOpen!=null)openEvent.RemoveListener(countOpen);
            if(keyboard!=null) InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            if(blocker!=null)UnityEngine.Object.DestroyImmediate(blocker);
            if(occupant!=null)UnityEngine.Object.DestroyImmediate(occupant);
            if(voice!=null)UnityEngine.Object.DestroyImmediate(voice);
            if(tone!=null)UnityEngine.Object.DestroyImmediate(tone);
            origin.transform.SetPositionAndRotation(originPosition,originRotation);
            camera.transform.SetLocalPositionAndRotation(position,rotation);cc.enabled=ccEnabled;
            if(tracked!=null)tracked.enabled=trackedEnabled;
        }
        var report=new JObject { ["method"]="Unity background Editor Play Mode; temporary virtual keyboard/mouse with runtime-only focus overrides, queued keyboard/mouse input, real scene components, programmatic existing XRI selection event, uGUI click events and temporary negative-test objects. Not physical headset or manual controller-ray testing.",
            ["passed"]=results.All(r=>(bool)r["passed"]),["checks"]=results };
        File.WriteAllText(Folder+"interaction-tests.json",report.ToString());return report.ToString();

        void Check(string name,bool passed,string detail=null)
        {
            results.Add(new JObject{["name"]=name,["passed"]=passed,["detail"]=detail});
            File.WriteAllText(Folder+"interaction-test-progress.json",results.ToString());
        }
        void PlaceNear(ParkInteractable target)
        {
            var point=target.Focus+Vector3.back*2.25f+Vector3.up*.25f;
            camera.transform.SetPositionAndRotation(point,Quaternion.LookRotation(target.Focus-point));
            Physics.SyncTransforms(); manager.RefreshCandidate();
        }
        async Task KeyPress(Key key,int held=90)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key)); await Task.Delay(held);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); await Task.Delay(110);
        }
        async Task MouseClick(UnityEngine.UI.Button button)
        {
            var rect=(RectTransform)button.transform;
            var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(Mouse.current,new MouseState {position=point}); await Task.Delay(120);
            InputSystem.QueueStateEvent(Mouse.current,new MouseState {position=point,buttons=1}); await Task.Delay(120);
            InputSystem.QueueStateEvent(Mouse.current,new MouseState {position=point}); await Task.Delay(120);
        }
        void CheckText()
        {
            Canvas.ForceUpdateCanvases();
            foreach(var text in view.GetComponentsInChildren<TMP_Text>().Where(t=>t.gameObject.activeInHierarchy))
            { text.ForceMeshUpdate(); Check("text fits: "+text.name,!text.isTextOverflowing,text.text); }
        }
    }

    public static void Capture(string name)
    {
        var c=Camera.main;var target=c.targetTexture;var active=RenderTexture.active;var aspect=c.aspect;
        var rt=new RenderTexture(1440,900,24);var tex=new Texture2D(1440,900,TextureFormat.RGB24,false);
        try { c.targetTexture=rt;c.aspect=1.6f;Canvas.ForceUpdateCanvases();c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1440,900),0,0);tex.Apply();File.WriteAllBytes(Folder+name,tex.EncodeToPNG()); }
        finally { c.targetTexture=target;c.aspect=aspect;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex); }
    }
}
