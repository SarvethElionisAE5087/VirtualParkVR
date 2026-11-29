using System;
using System.Linq;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

public static class Phase4Inspect
{
    public static string Run()
    {
        var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var models=AssetDatabase.FindAssets("t:Model",new[]{"Assets/SerenityPeaks/Phase4"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        var report=new {
            scene=SceneManager.GetActiveScene().path,
            rig=all.Where(t=>t.GetComponent<Unity.XR.CoreUtils.XROrigin>()||t.GetComponent<Camera>()||t.name.Contains("Controller")||t.name.Contains("Camera Offset")).Select(t=>new {t.name,pos=t.position.ToString(),local=t.localPosition.ToString(),components=t.GetComponents<Component>().Where(c=>c).Select(c=>c.GetType().Name)}),
            surfaces=all.Where(t=>t.GetComponent<Collider>()&&(t.name.Contains("Trail")||t.name.Contains("deck")||t.name.Contains("bench")||t.name.Contains("Bench"))).Select(t=>new {t.name,p=t.position.ToString(),scale=t.lossyScale.ToString(),bounds=t.GetComponent<Collider>().bounds.ToString()}),
            models=models.Select(p=>{var g=AssetDatabase.LoadAssetAtPath<GameObject>(p);var a=g.GetComponent<Animator>();return new {path=p,animator=a!=null,avatar=a&&a.avatar?a.avatar.isValid:false,bounds=g.GetComponentsInChildren<Renderer>(true).Select(r=>new {r.name,bounds=r.bounds.ToString(),materials=r.sharedMaterials.Select(m=>m?m.name:"null"),mesh=r is SkinnedMeshRenderer sk?sk.sharedMesh.vertexCount:0}),clips=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).Select(c=>new {c.name,c.length,c.isHumanMotion,bindings=AnimationUtility.GetCurveBindings(c).Take(10).Select(b=>b.path)}),bones=g.GetComponentsInChildren<Transform>().Take(30).Select(t=>t.name)};})
        };
        string json=JsonConvert.SerializeObject(report,Formatting.Indented); File.WriteAllText("Reports/SerenityPeaks/Phase4/inspection.json",json);return "Inspection written: "+models.Length+" imported model/animation files.";
    }
}
