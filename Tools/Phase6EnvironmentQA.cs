using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Phase6EnvironmentQA
{
    const string Folder="Reports/SerenityPeaks/Phase6/";
    static Transform Find(string n)=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name==n);
    public static async Task<string> WaterMotion() {
        if(!Application.isPlaying)throw new InvalidOperationException("Run in Play Mode.");
        var r=Find("Creek flowing from the falls").GetComponent<Renderer>();var f=r.GetComponent<MeshFilter>();
        var block=new MaterialPropertyBlock();r.GetPropertyBlock(block);var before=block.GetVector("_BaseMap_ST");var vertices=f.mesh.vertices;
        await Task.Delay(600);
        r.GetPropertyBlock(block);var after=block.GetVector("_BaseMap_ST");var moved=f.mesh.vertices;
        float displacement=vertices.Select((v,i)=>Mathf.Abs(v.y-moved[i].y)).Max();
        var report=new JObject{["uvBefore"]=before.ToString(),["uvAfter"]=after.ToString(),["maxVertexYChange"]=displacement,["passed"]=before!=after&&displacement>0};
        File.WriteAllText(Folder+"water-motion-check.json",report.ToString());return report.ToString();
    }
    public static string CaptureViews() {
        var camera=Camera.main;var pos=camera.transform.position;var rot=camera.transform.rotation;
        var target=camera.targetTexture;var active=RenderTexture.active;var aspect=camera.aspect;
        var rt=new RenderTexture(1440,900,24);var tex=new Texture2D(1440,900,TextureFormat.RGB24,false);
        var names=new[]{"start","riverbank","bridge","bench","playground","mountain-viewpoint"};
        var positions=new[]{pos,new Vector3(-3,1.85f,3),new Vector3(-16,1.995f,11),new Vector3(-24,1.9f,-25),new Vector3(17,1.9f,-20),new Vector3(2,3.07f,34)};
        var looks=new[]{pos+Vector3.forward*30,new Vector3(-24,3,22),new Vector3(-32,4,25),new Vector3(1,5,15),new Vector3(17,1.2f,-29),new Vector3(30,155,560)};
        try {
            for(int i=0;i<names.Length;i++) {
                camera.transform.position=positions[i];camera.transform.LookAt(looks[i]);
                camera.targetTexture=rt;camera.aspect=1.6f;camera.Render();RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,1440,900),0,0);tex.Apply();File.WriteAllBytes(Folder+names[i]+".png",tex.EncodeToPNG());
            }
        }finally {camera.transform.SetPositionAndRotation(pos,rot);camera.targetTexture=target;camera.aspect=aspect;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
        return "Captured six eye-level Unity renders; original camera restored.";
    }
    public static string SceneAudit() {
        var scene=SceneManager.GetActiveScene();var objects=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Select(t=>t.gameObject).ToArray();
        var missing=objects.Where(g=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g)>0).Select(g=>g.name).ToArray();
        var broken=objects.SelectMany(g=>g.GetComponents<MeshRenderer>()).Where(r=>r.enabled&&r.gameObject.activeInHierarchy&&r.sharedMaterials.Any(m=>m==null||m.shader==null||!m.shader.isSupported)).Select(r=>r.name).ToArray();
        var rj=new JObject { ["unityVersion"]=Application.unityVersion,["scene"]=scene.path,["isPlaying"]=Application.isPlaying,["objectsIncludingPrefabChildren"]=objects.Length,
            ["cameras"]=objects.Sum(g=>g.GetComponents<Camera>().Length),["audioListeners"]=objects.Sum(g=>g.GetComponents<AudioListener>().Length),
            ["missingScripts"]=JArray.FromObject(missing),["brokenActiveMaterials"]=JArray.FromObject(broken),["sun"]=RenderSettings.sun.name };
        File.WriteAllText(Folder+"live-scene-audit.json",rj.ToString());return rj.ToString();
    }
    public static async Task<string> Traverse() {
        if(!Application.isPlaying)throw new InvalidOperationException("Run in Play Mode.");
        var template=Find("XR Origin (VR)").GetComponent<CharacterController>();
        var probe=new GameObject("Temporary Phase 2 collision test capsule");
        var cc=probe.AddComponent<CharacterController>();cc.height=template.height;cc.radius=template.radius;
        cc.center=new Vector3(0,cc.height/2,0);cc.stepOffset=template.stepOffset;cc.slopeLimit=template.slopeLimit;cc.skinWidth=template.skinWidth;cc.minMoveDistance=0;
        Physics.IgnoreCollision(cc,template,true); var visitors=UnityEngine.Object.FindObjectsByType<SerenityPeaks.ParkVisitorController>(); foreach(var v in visitors)foreach(var c in v.GetComponentsInChildren<Collider>())Physics.IgnoreCollision(cc,c,true);
        var layout=JObject.Parse(File.ReadAllText("Reports/SerenityPeaks/Phase2/layout.json"));var results=new JArray();
        var routes=new Dictionary<string,List<Vector3>>();
        foreach(var p in ((JObject)layout["routes"]).Properties()) {
            var points=(JArray)p.Value["points"];var heights=(JArray)p.Value["heights"];var list=new List<Vector3>();
            for(int i=0;i<points.Count;i++)list.Add(new Vector3((float)points[i][0],(float)heights[i],(float)points[i][1]));routes[p.Name]=list;
        }
        var bridge=Find("Crossing bridge - timber footbridge");
        routes["Bridge west to east"]=new List<Vector3>{bridge.TransformPoint(new Vector3(-6.1f,.245f,0)),bridge.TransformPoint(new Vector3(6.1f,.245f,0))};
        routes["Bridge east to west"]=routes["Bridge west to east"].AsEnumerable().Reverse().ToList();
        routes["Playground approach"]=new List<Vector3>{new Vector3(17,.16f,-12),new Vector3(17,.20f,-24)};
        foreach(var mf in Find("Connected routes").GetComponentsInChildren<MeshFilter>().Where(m=>new[]{"Fountain approach","Meadow discovery loop","Lake garden link","Woodland loop","Playground garden link","East downstream walk","West downstream walk"}.Contains(m.name))){var v=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/SerenityPeaks/Phase6/Meshes/"+mf.name+".asset").vertices;var line=new List<Vector3>();for(int n=2;n<v.Length;n+=5)line.Add(mf.transform.TransformPoint(v[n]));routes[mf.name]=line;}
        routes["Around fountain plaza"]=new List<Vector3>{new Vector3(39.5f,.99f,-12),new Vector3(40.5f,.99f,-7.5f),new Vector3(49.5f,.99f,-7.5f),new Vector3(50.5f,.99f,-12)};
        try {
            foreach(var route in routes) {
                cc.enabled=false;probe.transform.position=route.Value[0]+Vector3.up*.08f;cc.enabled=true;Physics.SyncTransforms();
                for(int n=0;n<8;n++)cc.Move(Vector3.down*.04f);
                float maxError=0,maxDrop=0;Vector3 worst=probe.transform.position;int steps=0;string firstBlock=null;
                for(int i=1;i<route.Value.Count;i++) {
                    Vector3 a=route.Value[i-1],b=route.Value[i];int count=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.06f));
                    for(int n=1;n<=count;n++) {
                        var desired=Vector3.Lerp(a,b,n/(float)count);var delta=desired-probe.transform.position;delta.y=-.04f;
                        cc.Move(delta);if(steps%100==0)await Task.Delay(1);float err=Vector2.Distance(new Vector2(desired.x,desired.z),new Vector2(probe.transform.position.x,probe.transform.position.z));
                        if(err>.2f&&firstBlock==null)firstBlock="target="+desired+" actual="+probe.transform.position+" nearby="+string.Join(",",Physics.OverlapCapsule(probe.transform.position+Vector3.up*.4f,probe.transform.position+Vector3.up*1.4f,.45f).Select(c=>c.name));
                        if(err>maxError){maxError=err;worst=desired;}maxDrop=Mathf.Max(maxDrop,desired.y-probe.transform.position.y);steps++;if(steps>30000)throw new Exception("Safety limit exceeded: "+route.Key);
                    }
                }
                results.Add(new JObject { ["route"]=route.Key,["passed"]=maxError<.20f&&maxDrop<.20f,["steps"]=steps,["maxHorizontalError"]=maxError,["maxDropBelowSurface"]=maxDrop,["worstTarget"]=worst.ToString(),["firstBlock"]=firstBlock });
            }
        }finally{UnityEngine.Object.DestroyImmediate(probe);}
        var report=new JObject{["method"]="Static environment probe matching existing rig dimensions; existing visitor colliders ignored for path continuity only; not controller-input or headset testing",["results"]=results};
        File.WriteAllText(Folder+"playmode-collision-traversal.json",report.ToString());return report.ToString();
    }
}




