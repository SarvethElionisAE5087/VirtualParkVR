using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEngine.SceneManagement;using Newtonsoft.Json;
public static class Phase6Inspect {
 public static string Run(){
 UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/VirtualPark_Main.unity");
 Directory.CreateDirectory("Reports/SerenityPeaks/Phase6");
 var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
 var report=new{unity=Application.unityVersion,terrain=UnityEngine.Object.FindObjectsByType<Terrain>().Length,
 objects=all.Where(t=>t.GetComponent<MeshRenderer>()&&(!t.parent||!t.parent.name.Contains("Bip"))).Select(t=>new{t.name,position=t.position.ToString(),bounds=t.GetComponent<Renderer>().bounds.ToString(),mesh=AssetDatabase.GetAssetPath(t.GetComponent<MeshFilter>()?.sharedMesh),materials=t.GetComponent<Renderer>().sharedMaterials.Where(m=>m).Select(m=>new{path=AssetDatabase.GetAssetPath(m),shader=m.shader.name,color=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor").ToString():null,texture=AssetDatabase.GetAssetPath(m.mainTexture),tiling=m.mainTextureScale.ToString()})}),
 lighting=new{fog=RenderSettings.fog,density=RenderSettings.fogDensity,color=RenderSettings.fogColor.ToString(),ambient=RenderSettings.ambientMode.ToString(),sky=AssetDatabase.GetAssetPath(RenderSettings.skybox),sun=RenderSettings.sun?new{intensity=RenderSettings.sun.intensity,color=RenderSettings.sun.color.ToString(),rotation=RenderSettings.sun.transform.eulerAngles.ToString()}:null},
 volumes=UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>().Select(v=>new{v.name,profile=AssetDatabase.GetAssetPath(v.sharedProfile)}),
 origins=all.Where(t=>t.GetComponent<Unity.XR.CoreUtils.XROrigin>()).Select(t=>new{t.name,position=t.position.ToString()}),
 scripts=all.SelectMany(t=>t.GetComponents<MonoBehaviour>()).Where(b=>b&&b.GetType().Namespace=="SerenityPeaks").GroupBy(b=>b.GetType().Name).ToDictionary(g=>g.Key,g=>g.Count()),
 renderers=all.SelectMany(t=>t.GetComponents<Renderer>()).Count(),allocatedMB=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576f};
 File.WriteAllText("Reports/SerenityPeaks/Phase6/before.json",JsonConvert.SerializeObject(report,Formatting.Indented));return "Phase 6 baseline saved";
 }
}
