using System;using System.IO;using System.Linq;using UnityEngine;using UnityEngine.AI;using Unity.AI.Navigation;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using SerenityPeaks;
public static class Phase5Playground{
    const string Root="Assets/SerenityPeaks/Phase5/";
    public static string Run(){
        if(Application.isPlaying)throw new Exception("Exit Play Mode");
        var playground=GameObject.Find("Phase 2 - playground equipment (interim procedural)").transform;
        var group=Child(playground,"Phase 5 - active children");group.position=Vector3.zero;group.rotation=Quaternion.identity;
        var surface=Get<NavMeshSurface>(group);surface.collectObjects=CollectObjects.Volume;surface.center=new Vector3(17,1,-29);surface.size=new Vector3(13.6f,2.4f,10.6f);surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.agentTypeID=0;surface.overrideVoxelSize=true;surface.voxelSize=.08f;
        var exclusion=Child(group,"Swing clearance - no walking");exclusion.position=new Vector3(14,1,-29);var volume=Get<NavMeshModifierVolume>(exclusion);volume.size=new Vector3(5,3,2);volume.area=1;
        var ball=UnityEngine.Object.FindAnyObjectByType<ParkBall>();Get<NavMeshModifier>(ball.transform).ignoreFromBuild=true;
        foreach(var swing in UnityEngine.Object.FindObjectsByType<ParkSwing>()){var seat=swing.GetComponent<ParkSeat>();var p=seat.Exit.position;p.z=-27.1f;seat.Exit.position=p;}
        var children=new ParkChildActivity[3];
        for(int i=0;i<3;i++){
            string model=i==1?"Male_Child_01":"Female_Child_01";var t=Child(group,"Playground child "+(i+1));t.position=i==0?new Vector3(18,.18f,-24.6f):i==1?new Vector3(18.5f,.18f,-32):new Vector3(11.3f,.18f,-25);
            var visual=t.Find("Child visual");if(!visual){visual=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Prefabs/"+model+".prefab"),t)).transform;visual.name="Child visual";}
            visual.localPosition=Vector3.zero;visual.localRotation=Quaternion.identity;visual.localScale=Vector3.one;
            var animator=visual.GetComponent<Animator>();var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>(Root+"Clips/"+model+"_idle.anim");idle.SampleAnimation(visual.gameObject,0);
            var skin=visual.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();skin.BakeMesh(mesh);float low=mesh.vertices.Min(v=>skin.transform.TransformPoint(v).y)-t.position.y;visual.localPosition-=Vector3.up*low;UnityEngine.Object.DestroyImmediate(mesh);
            var agent=Get<NavMeshAgent>(t);agent.agentTypeID=0;agent.radius=.24f;agent.height=1.45f;agent.baseOffset=0;agent.speed=.55f;agent.acceleration=3;agent.angularSpeed=220;agent.stoppingDistance=.07f;agent.autoBraking=true;agent.avoidancePriority=40+i*10;
            var collider=Get<CapsuleCollider>(t);collider.radius=.18f;collider.height=1.35f;collider.center=new Vector3(0,.7f,0);var rigid=Get<Rigidbody>(t);rigid.isKinematic=true;rigid.useGravity=false;
            children[i]=Get<ParkChildActivity>(t);Set(children[i],"animator",animator);Set(children[i],"viewer",Camera.main.transform);
            var home=Child(group,"Child home "+(i+1));home.position=t.position;Set(children[i],"home",home);
            Set(children[i],"leftFoot",visual.GetComponentsInChildren<Transform>().First(b=>b.name.EndsWith(" L Foot")));Set(children[i],"rightFoot",visual.GetComponentsInChildren<Transform>().First(b=>b.name.EndsWith(" R Foot")));
            var positions=i==2?new[]{new Vector3(11.2f,.18f,-24.7f),new Vector3(16.5f,.18f,-24.6f)}:i==0?new[]{new Vector3(17.5f,.18f,-25),new Vector3(19,.18f,-25.5f)}:new[]{new Vector3(18,.18f,-32.5f),new Vector3(18.7f,.18f,-30)};
            var points=positions.Select((p,n)=>{var w=Child(group,"Child "+i+" wander "+n);w.position=p;return w;}).ToArray();Array(children[i],"wanderPoints",points);
            if(i==2){var seat=UnityEngine.Object.FindObjectsByType<ParkSeat>().Single(s=>s.name=="Phase 5 - swing pivot 1");Set(children[i],"swingSeat",seat);var anchor=Child(seat.transform,"Phase 5 - child seated anchor");anchor.rotation=seat.Body.rotation;
                var sit=AssetDatabase.LoadAssetAtPath<AnimationClip>(Root+"Clips/"+model+"_sit.anim");sit.SampleAnimation(visual.gameObject,.1f);var pelvis=visual.GetComponentsInChildren<Transform>().First(b=>b.name.EndsWith(" Pelvis"));var top=seat.transform.Find("Swing seat").GetComponent<Collider>().bounds.max.y;
                anchor.position=t.position+(new Vector3(seat.transform.position.x,top+.08f,-28.97f)-pelvis.position);Set(children[i],"swingBodyAnchor",anchor);idle.SampleAnimation(visual.gameObject,0);
            }
        }
        surface.BuildNavMesh();Directory.CreateDirectory(Root+"Navigation");string path=Root+"Navigation/PlaygroundNavMesh.asset";
        var old=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);if(old){EditorUtility.CopySerialized(surface.navMeshData,old);surface.RemoveData();surface.navMeshData=old;surface.AddData();EditorUtility.SetDirty(old);}else AssetDatabase.CreateAsset(surface.navMeshData,path);
        foreach(var c in children){if(!NavMesh.SamplePosition(c.transform.position,out var h,1,NavMesh.AllAreas))throw new Exception("Child outside navmesh "+c.name);c.transform.position=h.position;}
        Save();return "Three native child visitors and one bounded playground NavMesh saved. Ball game not enabled until movement verification.";
    }
    public static string EnableGame(){
        var group=GameObject.Find("Phase 5 - active children").transform;var game=Get<ParkBallGame>(group);Set(game,"ball",UnityEngine.Object.FindAnyObjectByType<ParkBall>());
        var children=group.GetComponentsInChildren<ParkChildActivity>().Where(c=>c.name!="Playground child 3").OrderBy(c=>c.name).ToArray();Array(game,"children",children);foreach(var c in children)Set(c,"game",game);Save();return "Two-child alternating physical ball activity connected.";
    }
    static T Get<T>(Transform t)where T:Component{var c=t.GetComponent<T>();return c?c:t.gameObject.AddComponent<T>();}
    static Transform Child(Transform p,string n){var t=p.Find(n);if(!t){t=new GameObject(n).transform;t.SetParent(p,false);}return t;}
    static void Set(UnityEngine.Object o,string n,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
    static void Array(UnityEngine.Object o,string n,UnityEngine.Object[] v){var s=new SerializedObject(o);var p=s.FindProperty(n);p.arraySize=v.Length;for(int i=0;i<v.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=v[i];s.ApplyModifiedPropertiesWithoutUndo();}
    static void Save(){EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
}
