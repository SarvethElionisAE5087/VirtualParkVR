using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using SerenityPeaks;

public static class Phase4Scene
{
    const string Root="Assets/SerenityPeaks/Phase4/";
    static Transform[] all;static Collider[] ground;static Transform camera;static Transform group;static ParkInteractionCoordinator coordinator;
    static Transform Find(string name)=>all.First(t=>t.name==name);
    public static string Run()
    {
        if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/VirtualPark_Main.unity")throw new Exception("Open saved main scene outside Play Mode.");
        all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        camera=Camera.main.transform;coordinator=UnityEngine.Object.FindFirstObjectByType<ParkInteractionCoordinator>();
        ground=all.Where(t=>t.name=="Park_Ground"||t.name.Contains("Trail")||t.name.Contains("scenic clearing")||t.name.Contains("Approach")||t.name.Contains("Link")||t.name.Contains("walkable")||t.name.Contains("Continuous bridge")||t.name=="Phase 2 - playground approach")
            .SelectMany(t=>t.GetComponents<Collider>()).Where(c=>c.enabled&&!c.isTrigger).ToArray();
        // The bridge deck is identified structurally, including its original collision surface.
        var bridge=Find("Crossing bridge - timber footbridge");
        var deck=bridge.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&!c.isTrigger&&c.name=="Phase 2 - continuous bridge walking surface").ToArray();
        ground=ground.Concat(deck).Distinct().ToArray();
        group=Child(Find("SERENITY PEAKS - Virtual Mountain Park"),"Phase 4 - visitors and soundscape");
        var existing=all.Select(t=>t.GetComponent<ParkVisitorController>()).Where(c=>c).ToArray();
        foreach(var v in existing.Where(v=>v.name.Contains("stand-in")))Attach(v,v.name.Contains("ranger")?"Male_Adult_07":"Female_Adult_06",ParkVisitorActivity.Idle);
        var layout=JObject.Parse(File.ReadAllText("Reports/SerenityPeaks/Phase2/layout.json"))["routes"];
        Walker("Visitor - entrance walker","Female_Adult_01","EntranceTrail",18,36);
        Walker("Visitor - east river walker","Male_Adult_01","EastBankTrail",36,58);
        Walker("Visitor - west river walker","Female_Adult_06","WestBankTrail",132,154);
        Walker("Visitor - lakeside walker","Male_Adult_07","LakeEastShoreTrail",18,40);
        Static("Visitor - river observer","Female_Adult_01",new Vector3(-3.4f,0,11),-70,ParkVisitorActivity.LookingAround);
        Static("Visitor - garden conversation A","Male_Adult_01",new Vector3(21,0,-17),90,ParkVisitorActivity.Social);
        Static("Visitor - garden conversation B","Female_Adult_06",new Vector3(22.5f,0,-17),-90,ParkVisitorActivity.Idle);
        Seated("Visitor - lake bench reader","Male_Adult_07","Lake east bank bench");
        Seated("Visitor - garden bench rest","Male_Adult_01","Garden north bench");
        BuildBody();
        Emitter("River south ambience",new Vector3(-14,.25f,-24),"river",.48f,4,26,false);
        Emitter("River bridge ambience",new Vector3(-16,.25f,11),"river",.42f,5,26,false);
        Emitter("Pine wind ambience",new Vector3(2,4,-3),"wind",.2f,15,65,false);
        Emitter("Bird calls - west trees",new Vector3(-26,5,-18),"bird",.27f,4,22,true);
        Emitter("Bird calls - lakeside trees",new Vector3(31,5,5),"bird",.23f,4,22,true);
        Emitter("Garden conversation ambience",new Vector3(21.75f,1.5f,-17),"conversation",.18f,2,12,true,true);
        var waterfall=UnityEngine.Object.FindFirstObjectByType<WaterfallAudioProximity>();
        if(waterfall){var s=waterfall.GetComponent<AudioSource>();s.clip=Audio("river");s.loop=true;Set(waterfall,"maximumVolume",.32f);}
        var foot=Find("XR Origin (VR)").GetComponent<ParkPlayerFootsteps>();if(!foot)foot=Find("XR Origin (VR)").gameObject.AddComponent<ParkPlayerFootsteps>();
        var footSource=foot.GetComponent<AudioSource>();footSource.volume=.27f;footSource.spatialBlend=0;footSource.playOnAwake=false;footSource.priority=64;
        Set(foot,"trackedHead",camera);SetArray(foot,"groundSurfaces",ground);SetArray(foot,"timberSurfaces",deck);
        SetArray(foot,"gravel",Enumerable.Range(1,4).Select(i=>Audio("gravel-step-"+i)).ToArray());
        SetArray(foot,"timber",Enumerable.Range(1,4).Select(i=>Audio("wood-step-"+i)).ToArray());
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        return "Saved main scene: 11 real visitors, four bounded walking routes, headless tracked body, six ambience emitters and surface footsteps. Existing rigs and interaction targets retained.";

        void Walker(string name,string model,string route,int start,int end){
            var points=(JArray)layout[route]["points"];var heights=(JArray)layout[route]["heights"];
            var root=Child(group,name);root.position=new Vector3((float)points[start][0],(float)heights[start],(float)points[start][1]);
            var v=Get<ParkVisitorController>(root);Attach(v,model,ParkVisitorActivity.Idle);
            var wayRoot=Child(group,name+" route");var waypoints=new List<Transform>();
            for(int i=start;i<=end;i+=2){var w=Child(wayRoot,"Waypoint "+i);w.position=new Vector3((float)points[i][0],(float)heights[i],(float)points[i][1]);waypoints.Add(w);}
            var patrol=Get<ParkVisitorPatrol>(root);Set(patrol,"visitor",v);Set(patrol,"viewer",camera);SetArray(patrol,"waypoints",waypoints.ToArray());SetArray(patrol,"allowedPathSurfaces",ground.Where(c=>c.name!="Park_Ground").ToArray());Set(patrol,"pauseAtWaypoint",0f);Set(patrol,"activeDistance",55f);patrol.enabled=true;
            root.rotation=Quaternion.LookRotation(waypoints[1].position-root.position);
        }
    }
    static ParkVisitorController Static(string name,string model,Vector3 pos,float yaw,ParkVisitorActivity activity){var root=Child(group,name);pos.y=Floor(pos);root.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));var v=Get<ParkVisitorController>(root);Attach(v,model,activity);return v;}
    static void Seated(string name,string model,string benchName){
        var bench=Find(benchName);var seat=bench.Find("Bench seat");var back=bench.Find("Bench back");
        var facing=Vector3.ProjectOnPlane(seat.position-back.position,Vector3.up).normalized;
        var visitor=Static(name,model,seat.position,Quaternion.LookRotation(facing).eulerAngles.y,ParkVisitorActivity.Sitting);
        var visual=visitor.transform.Find("Rocketbox visual");var profile=Profile(model);profile.sitting.SampleAnimation(visual.gameObject,.1f);
        var pelvis=visual.GetComponentsInChildren<Transform>().First(t=>t.name=="Bip01 Pelvis");
        var seatTop=seat.GetComponent<Collider>().bounds.max.y;
        var target=seat.position+facing*.07f;target.y=seatTop+.105f;
        visitor.transform.position+=target-pelvis.position;
        var col=visitor.GetComponent<CapsuleCollider>();col.height=1.25f;col.center=new Vector3(0,.6f,0);
        var rest=bench.GetComponent<BenchRestPoint>();if(rest)rest.SetOccupant(visitor.transform);
    }
    static void Attach(ParkVisitorController visitor,string model,ParkVisitorActivity activity){
        var profile=Profile(model);var existing=new SerializedObject(visitor);
        var old=existing.FindProperty("placeholderVisuals").objectReferenceValue as Transform;if(old)old.gameObject.SetActive(false);
        var idle=existing.FindProperty("placeholderIdle").objectReferenceValue as Behaviour;if(idle)idle.enabled=false;
        var visual=visitor.transform.Find("Rocketbox visual");
        if(!visual){visual=((GameObject)PrefabUtility.InstantiatePrefab(profile.characterPrefab,visitor.transform)).transform;visual.name="Rocketbox visual";}
        visual.localPosition=Vector3.zero;visual.localRotation=Quaternion.identity;visual.localScale=Vector3.one*(model.StartsWith("Female")?.98f:.96f);
        var animator=visual.GetComponent<Animator>();animator.runtimeAnimatorController=profile.controller;animator.applyRootMotion=false;
        profile.idle.SampleAnimation(visual.gameObject,0);
        var sk=visual.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();sk.BakeMesh(mesh);
        float low=mesh.vertices.Min(p=>sk.transform.TransformPoint(p).y)-visitor.transform.position.y;
        visual.localPosition-=Vector3.up*low;UnityEngine.Object.DestroyImmediate(mesh);
        Set(visitor,"animator",animator);Set(visitor,"profile",profile);Set(visitor,"visualRoot",visual);Set(visitor,"activity",(int)activity);
        var collider=Get<CapsuleCollider>(visitor.transform);collider.radius=.28f;collider.height=1.75f;collider.center=new Vector3(0,.875f,0);
    }
    static void BuildBody(){
        var origin=Find("XR Origin (VR)");var body=Child(origin,"Phase 4 - first person body");
        var profile=Profile("Male_Adult_01");var visual=body.Find("Body visual");
        if(!visual){visual=((GameObject)PrefabUtility.InstantiatePrefab(profile.characterPrefab,body)).transform;visual.name="Body visual";}
        visual.localPosition=Vector3.zero;visual.localRotation=Quaternion.identity;visual.localScale=Vector3.one*.96f;
        var animator=visual.GetComponent<Animator>();animator.runtimeAnimatorController=profile.controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var sk=visual.GetComponentInChildren<SkinnedMeshRenderer>();
        string meshPath=Root+"Prefabs/FirstPersonHeadless.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if(!mesh){
            mesh=UnityEngine.Object.Instantiate(sk.sharedMesh);mesh.name="Headless first person body";
            var weights=mesh.boneWeights;var bones=sk.bones;var head=FindBone("Bip01 Head");
            bool Hide(int i){var w=weights[i];return HeadWeight(w.boneIndex0,w.weight0)+HeadWeight(w.boneIndex1,w.weight1)+HeadWeight(w.boneIndex2,w.weight2)+HeadWeight(w.boneIndex3,w.weight3)>.15f;}
            float HeadWeight(int i,float w)=>bones[i]&&(bones[i]==head||bones[i].IsChildOf(head)||bones[i].name=="Bip01 Neck")?w:0;
            for(int s=0;s<mesh.subMeshCount;s++){var old=mesh.GetTriangles(s);var tri=new List<int>();for(int i=0;i<old.Length;i+=3)if(!Hide(old[i])&&!Hide(old[i+1])&&!Hide(old[i+2])){tri.Add(old[i]);tri.Add(old[i+1]);tri.Add(old[i+2]);}mesh.SetTriangles(tri,s);}
            AssetDatabase.CreateAsset(mesh,meshPath);
        }
        sk.sharedMesh=mesh;
        var follower=Get<ParkFirstPersonBody>(body);Set(follower,"head",camera);Set(follower,"animator",animator);Set(follower,"bodyRenderer",sk);SetArray(follower,"groundSurfaces",ground);
        body.position=new Vector3(camera.position.x,Floor(camera.position),camera.position.z-.22f);profile.idle.SampleAnimation(visual.gameObject,0);
        Transform FindBone(string name)=>visual.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
    }
    static void Emitter(string name,Vector3 pos,string clip,float volume,float near,float far,bool random,bool duck=false){
        var t=Child(group,name);t.position=pos;var source=Get<AudioSource>(t);source.spatialBlend=1;source.dopplerLevel=0;source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=near;source.maxDistance=far;source.playOnAwake=false;source.priority=180;source.clip=Audio(clip);source.loop=!random;source.volume=volume;
        var e=Get<ParkAmbientEmitter>(t);Set(e,"listener",camera);Set(e,"clip",Audio(clip));Set(e,"level",volume);Set(e,"nearDistance",near);Set(e,"farDistance",far);Set(e,"intermittent",random);Set(e,"duckDuringDialogue",duck);Set(e,"interactions",coordinator);
    }
    static float Floor(Vector3 p){float y=float.NegativeInfinity;foreach(var c in ground)if(c.Raycast(new Ray(new Vector3(p.x,6,p.z),Vector3.down),out var h,10))y=Mathf.Max(y,h.point.y);if(float.IsNegativeInfinity(y))throw new Exception("No floor at "+p);return y;}
    static AudioClip Audio(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/"+name+".wav");
    static ParkHumanoidProfile Profile(string name)=>AssetDatabase.LoadAssetAtPath<ParkHumanoidProfile>(Root+"Profiles/"+name+".asset");
    static T Get<T>(Transform t)where T:Component{var c=t.GetComponent<T>();return c?c:t.gameObject.AddComponent<T>();}
    static Transform Child(Transform parent,string name){var t=parent.Find(name);if(!t){t=new GameObject(name).transform;t.SetParent(parent,false);}return t;}
    static void Set(UnityEngine.Object obj,string name,object value){var so=new SerializedObject(obj);var p=so.FindProperty(name);if(p==null)throw new Exception(name);if(value is UnityEngine.Object o)p.objectReferenceValue=o;else if(value is float f)p.floatValue=f;else if(value is int i)p.intValue=i;else if(value is bool b)p.boolValue=b;else if(value==null)p.objectReferenceValue=null;so.ApplyModifiedPropertiesWithoutUndo();}
    static void SetArray(UnityEngine.Object obj,string name,UnityEngine.Object[] values){var so=new SerializedObject(obj);var p=so.FindProperty(name);p.arraySize=values.Length;for(int i=0;i<values.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=values[i];so.ApplyModifiedPropertiesWithoutUndo();}
}
