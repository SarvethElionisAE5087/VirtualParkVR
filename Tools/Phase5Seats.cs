using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using SerenityPeaks;

public static class Phase5Seats
{
    public static string Ball(){
        if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/VirtualPark_Main.unity")throw new Exception("Open VirtualPark_Main outside Play Mode.");
        const string folder="Assets/SerenityPeaks/Phase5/Physics/";System.IO.Directory.CreateDirectory(folder);AssetDatabase.Refresh();
        var playground=GameObject.Find("Phase 2 - playground equipment (interim procedural)").transform;
        var root=Child(playground,"Phase 5 - playground ball");
        if(!root.GetComponent<MeshFilter>()){var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);Get<MeshFilter>(root).sharedMesh=sphere.GetComponent<MeshFilter>().sharedMesh;Get<MeshRenderer>(root);UnityEngine.Object.DestroyImmediate(sphere);}
        root.position=new Vector3(18,.5f,-25.2f);root.localScale=Vector3.one*.26f;
        var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"RubberBall.mat");
        if(!material){
            var texture=new Texture2D(512,256,TextureFormat.RGB24,true);var colors=new Color[512*256];
            for(int y=0;y<256;y++)for(int x=0;x<512;x++){
                float u=(x+.5f)/512f,v=(y+.5f)/256f;bool seam=Mathf.Abs(Mathf.Sin(u*Mathf.PI*8))<.045f||Mathf.Abs(v-.5f)<.009f;
                float grain=.88f+.12f*Mathf.PerlinNoise(x*1.7f,y*1.7f);colors[y*512+x]=(seam?new Color(.045f,.037f,.028f):new Color(.82f,.28f,.055f))*grain;
            }
            texture.SetPixels(colors);texture.Apply();System.IO.File.WriteAllBytes(folder+"RubberBall.png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(folder+"RubberBall.png");
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Rubber ball"};material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"RubberBall.png"));material.SetFloat("_Smoothness",.22f);AssetDatabase.CreateAsset(material,folder+"RubberBall.mat");
        }
        root.GetComponent<MeshRenderer>().sharedMaterial=material;
        var physics=AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(folder+"Ball.physicsMaterial");if(!physics){physics=new PhysicsMaterial("Modest rubber bounce"){bounciness=.48f,dynamicFriction=.42f,staticFriction=.5f,bounceCombine=PhysicsMaterialCombine.Average};AssetDatabase.CreateAsset(physics,folder+"Ball.physicsMaterial");}
        var collider=Get<SphereCollider>(root);collider.radius=.5f;collider.sharedMaterial=physics;
        var rigid=Get<Rigidbody>(root);rigid.mass=.32f;rigid.linearDamping=.18f;rigid.angularDamping=.3f;rigid.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;rigid.interpolation=RigidbodyInterpolation.Interpolate;rigid.maxAngularVelocity=35;
        var grab=Get<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>(root);grab.movementType=UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable.MovementType.VelocityTracking;grab.enabled=true;grab.throwOnDetach=true;grab.throwVelocityScale=1;grab.throwAngularVelocityScale=1;grab.colliders.Clear();grab.colliders.Add(collider);
        var reset=Child(playground,"Phase 5 - ball reset");reset.position=new Vector3(18,.5f,-25.2f);
        var ball=Get<ParkBall>(root);Set(ball,"coordinator",UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>());Set(ball,"player",UnityEngine.Object.FindAnyObjectByType<ParkSeatedPlayer>());Set(ball,"resetPoint",reset);Set(ball,"prompt","Pick up ball");Set(ball,"interactionRange",2.4f);
        Save();return "Saved one physics ball with XR grab, desktop hold/throw and bounded recovery.";
    }
    public static string Swings(){
        if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/VirtualPark_Main.unity")throw new Exception("Open VirtualPark_Main outside Play Mode.");
        var playground=GameObject.Find("Phase 2 - playground equipment (interim procedural)").transform;
        var player=UnityEngine.Object.FindAnyObjectByType<ParkSeatedPlayer>();var body=player.GetComponentInChildren<ParkFirstPersonBody>();
        var coordinator=UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();
        for(int i=0;i<2;i++){
            float x=13+i*2;var pivot=Child(playground,"Phase 5 - swing pivot "+(i+1));pivot.position=new Vector3(x,2.84f,-29);
            foreach(var t in playground.GetComponentsInChildren<Transform>().Where(t=>t.parent==playground&&(t.name=="Swing seat"||t.name=="Swing suspension")&&Mathf.Abs(t.position.x-x)<.4f).ToArray()) {t.gameObject.isStatic=false;t.SetParent(pivot,true);}
            var rigid=Get<Rigidbody>(pivot);rigid.isKinematic=true;rigid.useGravity=false;rigid.interpolation=RigidbodyInterpolation.Interpolate;
            var swing=Get<ParkSwing>(pivot);var seat=Get<ParkSeat>(pivot);Set(swing,"seat",seat);
            var surface=pivot.Find("Swing seat");var top=surface.position;top.y=surface.GetComponent<Collider>().bounds.max.y;
            var oldExit=playground.Find("Phase 5 - swing exit "+(i+1));if(oldExit){oldExit.SetParent(pivot,true);oldExit.name="Phase 5 - safe exit";}
            Configure(seat,top,Vector3.forward,pivot,body);
            // Exit anchor must stay on fixed ground while the pivot moves.
            seat.Exit.SetParent(playground,true);seat.Exit.name="Phase 5 - swing exit "+(i+1);var safe=seat.Exit.position;safe.z=-27.1f;seat.Exit.position=safe;
            var xr=Get<XRSimpleInteractable>(pivot);xr.colliders.Clear();xr.colliders.Add(surface.GetComponent<Collider>());
            var target=Get<BenchRestPoint>(pivot);Set(target,"seat",seat);Set(target,"player",player);Set(target,"coordinator",coordinator);Set(target,"focusPoint",seat.Eye);Set(target,"visibilityRoot",pivot);Set(target,"prompt","Use swing");
        }
        Save();return "Two existing seats and four suspension ropes reused as controlled swings.";
    }
    public static string Run(){
        if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/VirtualPark_Main.unity")throw new Exception("Open VirtualPark_Main outside Play Mode.");
        var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var origin=UnityEngine.Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var player=Get<ParkSeatedPlayer>(origin.transform);var body=origin.GetComponentInChildren<ParkFirstPersonBody>();
        Set(player,"origin",origin);Set(player,"character",origin.GetComponent<CharacterController>());Set(player,"body",body);Set(player,"footsteps",origin.GetComponent<ParkPlayerFootsteps>());
        var coordinator=UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();Set(coordinator,"seatedPlayer",player);
        int count=0;
        foreach(var bench in all.Where(t=>t.Find("Bench seat")&&t.Find("Bench back"))){
            var seatSurface=bench.Find("Bench seat");var back=bench.Find("Bench back");
            var facing=Vector3.ProjectOnPlane(seatSurface.position-back.position,Vector3.up).normalized;
            var top=seatSurface.position;top.y=seatSurface.GetComponent<Collider>().bounds.max.y;
            var seat=Get<ParkSeat>(bench);Configure(seat,top,facing,bench,body);
            Get<XRSimpleInteractable>(bench);
            var rest=Get<BenchRestPoint>(bench);Set(rest,"seat",seat);Set(rest,"player",player);Set(rest,"coordinator",coordinator);Set(rest,"focusPoint",seat.Eye);Set(rest,"visibilityRoot",bench);Set(rest,"prompt","Sit and enjoy the view");
            var npc=all.FirstOrDefault(t=>t.name.StartsWith("Visitor -")&&t.GetComponent<ParkVisitorController>()&&Vector3.Distance(t.position,top)<1.5f&&t.GetComponent<ParkVisitorController>().GetComponentInChildren<Animator>()?.GetInteger("Activity")==1);
            // Known existing sitters have authored seating, including editor animation previews.
            string occupantName=bench.name=="Lake east bank bench"?"Visitor - lake bench reader":bench.name=="Garden north bench"?"Visitor - garden bench rest":null;
            if(occupantName!=null){npc=all.First(t=>t.name==occupantName);Set(seat,"occupant",npc);rest.SetOccupant(npc);}
            count++;
        }
        Save();return "Configured "+count+" existing benches; two retain NPC occupancy. Existing Origin and UI extended.";
    }
    public static void Configure(ParkSeat seat,Vector3 top,Vector3 facing,Transform anchorParent,ParkFirstPersonBody body){
        var eye=Child(anchorParent,"Phase 5 - seated eye");eye.SetPositionAndRotation(top+Vector3.up*.88f+facing*.20f,Quaternion.LookRotation(facing));
        var bodyAnchor=Child(anchorParent,"Phase 5 - seated body");bodyAnchor.SetPositionAndRotation(top,Quaternion.LookRotation(facing));
        // Calibrate against the actual headless body's sitting animation, then restore its editor pose.
        var visual=body.transform.Find("Body visual");var clone=UnityEngine.Object.Instantiate(visual.gameObject);clone.name="Temporary seat calibration";
        clone.transform.SetPositionAndRotation(top,Quaternion.LookRotation(facing));clone.transform.localScale=visual.lossyScale;
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/SerenityPeaks/Phase4/Clips/m_sit_chair_breathe_01.anim");clip.SampleAnimation(clone,.1f);
        var pelvis=clone.GetComponentsInChildren<Transform>().First(t=>t.name=="Bip01 Pelvis");bodyAnchor.position+=top+Vector3.up*.105f+facing*.07f-pelvis.position;
        UnityEngine.Object.DestroyImmediate(clone);
        var exit=Child(seat.transform,"Phase 5 - safe exit");var p=top+facing*1.55f;
        var hits=Physics.RaycastAll(p+Vector3.up*3,Vector3.down,8,~0,QueryTriggerInteraction.Ignore).Where(h=>h.normal.y>.7f&&!h.transform.IsChildOf(seat.transform)&&!h.transform.GetComponentInParent<ParkVisitorController>()).OrderByDescending(h=>h.point.y).ToArray();
        if(hits.Length==0)throw new Exception("No exit ground for "+seat.name);p.y=hits[0].point.y+.025f;exit.SetPositionAndRotation(p,Quaternion.LookRotation(facing));
        Set(seat,"eyeAnchor",eye);Set(seat,"bodyAnchor",bodyAnchor);Set(seat,"exitAnchor",exit);
    }
    public static void Save(){EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();}
    public static T Get<T>(Transform t)where T:Component{var c=t.GetComponent<T>();return c?c:t.gameObject.AddComponent<T>();}
    public static Transform Child(Transform parent,string name){var t=parent.Find(name);if(!t){t=new GameObject(name).transform;t.SetParent(parent,false);}return t;}
    public static void Set(UnityEngine.Object obj,string name,object value){var so=new SerializedObject(obj);var p=so.FindProperty(name);if(p==null)throw new Exception(name);if(value is UnityEngine.Object o)p.objectReferenceValue=o;else if(value is float f)p.floatValue=f;else if(value is int i)p.intValue=i;else if(value is bool b)p.boolValue=b;else if(value is string s)p.stringValue=s;else if(value==null)p.objectReferenceValue=null;so.ApplyModifiedPropertiesWithoutUndo();}
}


