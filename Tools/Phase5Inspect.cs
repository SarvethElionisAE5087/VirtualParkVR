using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

public static class Phase5Inspect
{
    public static string Run(){
        if(Application.isPlaying)throw new Exception("Inspect outside Play Mode.");
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/VirtualPark_Main.unity");
        var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        bool Relevant(Transform t)=>t.name.IndexOf("playground",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("swing",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("picnic",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("bench",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("ball",StringComparison.OrdinalIgnoreCase)>=0;
        var equipment=all.Where(t=>Relevant(t)||t.parent&&Relevant(t.parent)).Select(t=>new{t.name,parent=t.parent?t.parent.name:null,position=t.position.ToString(),local=t.localPosition.ToString(),scale=t.lossyScale.ToString(),rotation=t.eulerAngles.ToString(),components=t.GetComponents<Component>().Where(c=>c).Select(c=>c.GetType().FullName),colliders=t.GetComponents<Collider>().Select(c=>new{type=c.GetType().Name,c.enabled,c.isTrigger,bounds=c.bounds.ToString()}),materials=t.GetComponents<Renderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>AssetDatabase.GetAssetPath(m))});
        var rig=UnityEngine.Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        var report=new {scene=SceneManager.GetActiveScene().path,unity=Application.unityVersion,rig=rig?rig.name:null,eye=Camera.main.transform.position.ToString(),equipment,
            navigation=all.SelectMany(t=>t.GetComponents<Component>()).Where(c=>c&&(c.GetType().Namespace=="Unity.AI.Navigation"||c is UnityEngine.AI.NavMeshAgent)).Select(c=>new{c.name,type=c.GetType().Name}),
            locomotion=rig.GetComponentsInChildren<Behaviour>(true).Where(b=>b.GetType().Name.Contains("Provider")||b.GetType().Name.Contains("Simulator")||b is CharacterController).Select(b=>new{b.name,type=b.GetType().FullName,b.enabled}),
            bodies=all.SelectMany(t=>t.GetComponents<Rigidbody>()).Select(b=>new{b.name,b.isKinematic,b.mass}),
            renderers=all.Where(t=>Relevant(t)||t.parent&&Relevant(t.parent)).SelectMany(t=>t.GetComponents<MeshFilter>()).Select(m=>new {m.name,path=AssetDatabase.GetAssetPath(m.sharedMesh),vertices=m.sharedMesh?m.sharedMesh.vertexCount:0})};
        File.WriteAllText("Reports/SerenityPeaks/Phase5/inspection.json",JsonConvert.SerializeObject(report,Formatting.Indented));return "Inspected saved scene; detailed equipment, navigation and rig report written.";
    }
}
