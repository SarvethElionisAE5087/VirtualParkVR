using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;
using SerenityPeaks;
using UnityEngine.InputSystem.XR;

public static class Phase4QA
{
    const string Folder="Reports/SerenityPeaks/Phase4/";
    static T Field<T>(object obj,string name)=>(T)obj.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);
    static Transform Find(string name)=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name==name);
    public static string Audit(){
        var all=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var visitors=UnityEngine.Object.FindObjectsByType<ParkVisitorController>();
        var report=new {playing=Application.isPlaying,compiling=EditorApplication.isCompiling,visitors=visitors.Select(v=>new {v.name,v.HasCompatibleRig,v.CanWalk,position=v.transform.position.ToString(),animator=Field<Animator>(v,"animator").GetCurrentAnimatorStateInfo(0).fullPathHash}),
            missingScripts=all.Where(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0).Select(t=>t.name),
            invalidMaterials=all.SelectMany(t=>t.GetComponents<Renderer>()).Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&r.sharedMaterials.Any(m=>!m||!m.shader||!m.shader.isSupported|| (m.HasProperty("_BaseMap")&&!m.GetTexture("_BaseMap")&&r is SkinnedMeshRenderer))).Select(r=>r.name),
            origins=UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>().Length,cameras=UnityEngine.Object.FindObjectsByType<Camera>().Length,listeners=UnityEngine.Object.FindObjectsByType<AudioListener>().Length,
            coordinators=UnityEngine.Object.FindObjectsByType<ParkInteractionCoordinator>().Length,
            footstepsGround=Field<Collider[]>(UnityEngine.Object.FindAnyObjectByType<ParkPlayerFootsteps>(),"groundSurfaces").Select(c=>c.name),timber=Field<Collider[]>(UnityEngine.Object.FindAnyObjectByType<ParkPlayerFootsteps>(),"timberSurfaces").Select(c=>c.name),
            audio=UnityEngine.Object.FindObjectsByType<AudioSource>().Select(a=>new {a.name,clip=a.clip?a.clip.name:null,a.isPlaying,a.volume,a.spatialBlend,a.minDistance,a.maxDistance}),
            memoryMB=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576f};
        File.WriteAllText(Folder+"scene-audit.json",JsonConvert.SerializeObject(report,Formatting.Indented));return "Audit written: "+visitors.Length+" visitors.";
    }
    public static async Task<string> Capture(){
        var camera=Camera.main;var p=camera.transform.position;var r=camera.transform.rotation;var driver=camera.GetComponent<TrackedPoseDriver>();bool enabled=driver.enabled;driver.enabled=false;
        var rt=new RenderTexture(1440,900,24);var tex=new Texture2D(1440,900,TextureFormat.RGB24,false);var target=camera.targetTexture;var active=RenderTexture.active;float aspect=camera.aspect;
        var guide=UnityEngine.Object.FindObjectsByType<ParkVisitorController>().First(v=>v.name.Contains("ranger"));
        var names=new[]{"guide","garden","seated","river","body"};
        var positions=new[]{guide.transform.position+new Vector3(-1.2f,1.65f,-2.4f),new Vector3(17,1.8f,-11),new Vector3(33,1.8f,7),new Vector3(-7,1.8f,-21),new Vector3(0,1.8f,-22)};
        var looks=new[]{guide.transform.position+Vector3.up, new Vector3(19,1,-7),new Vector3(34,1,10),new Vector3(-13,1,-25),new Vector3(0,.3f,-21.5f)};
        try{for(int i=0;i<names.Length;i++){camera.transform.SetPositionAndRotation(positions[i],Quaternion.LookRotation(looks[i]-positions[i]));await Task.Delay(400);camera.targetTexture=rt;camera.aspect=1.6f;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1440,900),0,0);tex.Apply();File.WriteAllBytes(Folder+names[i]+".png",tex.EncodeToPNG());}}
        finally{camera.transform.SetPositionAndRotation(p,r);driver.enabled=enabled;camera.targetTexture=target;camera.aspect=aspect;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
        return "Five Unity camera renders captured.";
    }
    public static async Task<string> Motion(){
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var visitors=UnityEngine.Object.FindObjectsByType<ParkVisitorController>();
        var animators=visitors.Select(v=>Field<Animator>(v,"animator")).ToArray();var modes=animators.Select(a=>a.cullingMode).ToArray();
        foreach(var a in animators)a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        await Task.Delay(150);
        int frameBefore=Time.frameCount;
        var before=visitors.ToDictionary(v=>v,v=>v.transform.position);
        var bones=visitors.ToDictionary(v=>v,v=>Field<Animator>(v,"animator").GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Bip01")).ToArray());
        var rotation=bones.ToDictionary(k=>k.Key,k=>k.Value.Select(t=>t.localRotation).ToArray());
        var position=bones.ToDictionary(k=>k.Key,k=>k.Value.Select(t=>t.localPosition).ToArray());
        await Task.Delay(3700);
        var results=visitors.Select(v=>new {v.name,metresMoved=Vector3.Distance(before[v],v.transform.position),boneAngleChanged=bones[v].Select((t,i)=>Quaternion.Angle(rotation[v][i],t.localRotation)).Max(),bonePositionChanged=bones[v].Select((t,i)=>Vector3.Distance(position[v][i],t.localPosition)).Max(),patrolReady=v.GetComponent<ParkVisitorPatrol>()&&v.GetComponent<ParkVisitorPatrol>().enabled&&v.GetComponent<ParkVisitorPatrol>().Ready}).ToArray();
        for(int i=0;i<animators.Length;i++)animators[i].cullingMode=modes[i];
        var report=new {framesAdvanced=Time.frameCount-frameBefore,method="Play Mode; AlwaysAnimate temporarily used because batch mode has no continuously rendering Game View",results};
        File.WriteAllText(Folder+"motion-check.json",JsonConvert.SerializeObject(report,Formatting.Indented));return JsonConvert.SerializeObject(report);
    }
}
