using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using TMPro;using Newtonsoft.Json;using Newtonsoft.Json.Linq;
public static class StabilizationSignAudit {
 static string Path(Transform t)=>t.parent?Path(t.parent)+"/"+t.name:t.name;
 public static string Run(){
  var texts=UnityEngine.Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include);var before=JObject.Parse(File.ReadAllText("Reports/SerenityPeaks/Stabilization/baseline-inspection.json"));var checks=new List<object>();
  checks.Add(new{name="no duplicate world-text paths",pass=texts.GroupBy(t=>Path(t.transform)).All(g=>g.Count()==1)});
  foreach(var original in before["signs"]){string p=(string)original["path"];var current=texts.SingleOrDefault(t=>Path(t.transform)==p);checks.Add(new{name=p+" original wording preserved",pass=current&&current.text==(string)original["text"]});}
  foreach(var t in texts){t.ForceMeshUpdate(true,true);checks.Add(new{name=Path(t.transform)+" fits and positive scale",pass=!t.isTextOverflowing&&!t.isTextTruncated&&t.transform.lossyScale.x>0&&t.transform.lossyScale.y>0&&t.transform.lossyScale.z>0,fontSize=t.fontSize});}
  var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");var errors=ShaderUtil.GetShaderMessages(shader).Where(m=>m.severity.ToString()=="Error").Select(m=>m.message).ToArray();
  var data=new{checks,weatherShaderErrors=errors,worldTextCount=texts.Length};var json=JsonConvert.SerializeObject(data,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/Stabilization/sign-audit.json",json);return json;
 }
}
