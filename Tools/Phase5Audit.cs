using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEngine.AI;using UnityEditor;using UnityEngine.SceneManagement;using Unity.AI.Navigation;using Newtonsoft.Json;using SerenityPeaks;
public static class Phase5Audit{
    public static string Run(){
        var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var broken=new List<string>();foreach(var mb in all.SelectMany(t=>t.GetComponents<MonoBehaviour>()).Where(m=>m)){
            var so=new SerializedObject(mb);var p=so.GetIterator();while(p.Next(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceValue==null&&p.objectReferenceEntityIdValue!=EntityId.None)broken.Add(mb.name+"."+p.propertyPath);
        }
        var report=new{unity=Application.unityVersion,scene=SceneManager.GetActiveScene().path,playing=Application.isPlaying,compiling=EditorApplication.isCompiling,
            missingScripts=all.Where(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0).Select(t=>t.name).ToArray(),brokenSerializedReferences=broken,
            brokenMaterials=all.SelectMany(t=>t.GetComponents<Renderer>()).Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&r.sharedMaterials.Any(m=>!m||!m.shader||!m.shader.isSupported)).Select(r=>r.name).ToArray(),
            origins=UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>().Length,cameras=UnityEngine.Object.FindObjectsByType<Camera>().Length,listeners=UnityEngine.Object.FindObjectsByType<AudioListener>().Length,coordinators=UnityEngine.Object.FindObjectsByType<ParkInteractionCoordinator>().Length,
            adults=UnityEngine.Object.FindObjectsByType<ParkVisitorController>().Length,children=UnityEngine.Object.FindObjectsByType<ParkChildActivity>().Length,swings=UnityEngine.Object.FindObjectsByType<ParkSwing>().Length,balls=UnityEngine.Object.FindObjectsByType<ParkBall>().Length,
            seats=UnityEngine.Object.FindObjectsByType<ParkSeat>().Select(s=>new{s.name,anchorsValid=s.Eye&&s.Body&&s.Exit,occupied=s.IsOccupied}),
            navigation=UnityEngine.Object.FindObjectsByType<NavMeshSurface>().Select(s=>new{s.name,s.agentTypeID,hasData=s.navMeshData!=null}),
            interactables=UnityEngine.Object.FindObjectsByType<ParkInteractable>().Select(t=>new{t.name,t.UsesDialogue,coordinator=t.Coordinator!=null}),
            allocatedMemoryMB=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576f};
        File.WriteAllText("Reports/SerenityPeaks/Phase5/scene-audit.json",JsonConvert.SerializeObject(report,Formatting.Indented));return JsonConvert.SerializeObject(report);
    }
    public static string PassVisitors(){
        var template=UnityEngine.Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>().GetComponent<CharacterController>();var probe=new GameObject("Temporary visitor passing probe");var cc=probe.AddComponent<CharacterController>();cc.height=template.height;cc.radius=template.radius;cc.center=new Vector3(0,cc.height/2,0);cc.stepOffset=template.stepOffset;cc.slopeLimit=template.slopeLimit;cc.skinWidth=template.skinWidth;Physics.IgnoreCollision(cc,template,true);var results=new List<object>();
        try{foreach(var walker in UnityEngine.Object.FindObjectsByType<ParkVisitorPatrol>()){
            var visual=walker.GetComponentInChildren<Animator>().transform;var forward=Vector3.ProjectOnPlane(visual.forward,Vector3.up).normalized;var right=Vector3.Cross(Vector3.up,forward);var center=walker.transform.position;var a=center-forward*1.5f+right*.9f;var b=center+forward*1.5f+right*.9f;cc.enabled=false;probe.transform.position=a+Vector3.up*.08f;cc.enabled=true;Physics.SyncTransforms();for(int i=0;i<8;i++)cc.Move(Vector3.down*.04f);float error=0,drop=0;
            for(int i=1;i<=60;i++){var desired=Vector3.Lerp(a,b,i/60f);var delta=desired-probe.transform.position;delta.y=-.04f;cc.Move(delta);error=Mathf.Max(error,Vector3.ProjectOnPlane(desired-probe.transform.position,Vector3.up).magnitude);drop=Mathf.Max(drop,desired.y-probe.transform.position.y);}
            results.Add(new{name=walker.name,passed=error<.2f&&drop<.2f,error,drop});
        }}finally{UnityEngine.Object.DestroyImmediate(probe);}
        File.WriteAllText("Reports/SerenityPeaks/Phase5/visitor-passing.json",JsonConvert.SerializeObject(results,Formatting.Indented));return JsonConvert.SerializeObject(results);
    }
}

