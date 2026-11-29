using System;using System.Linq;using System.IO;using UnityEngine;using UnityEditor;using TMPro;using Newtonsoft.Json;using Unity.XR.CoreUtils;
public static class StabilizationInspect {
 public static string Path(Transform t)=>t.parent?Path(t.parent)+"/"+t.name:t.name;
 public static string Run(){
  Directory.CreateDirectory("Reports/SerenityPeaks/Stabilization");
  var origin=UnityEngine.Object.FindAnyObjectByType<XROrigin>();
  var rig=origin.GetComponentsInChildren<Component>(true).Where(c=>c&&(c.GetType().Name.Contains("Provider")||c is CharacterController||c.GetType().Name.Contains("BodyTransformer")||c is XROrigin)).Select(c=>new{path=Path(c.transform),type=c.GetType().FullName,active=c.gameObject.activeInHierarchy,json=EditorJsonUtility.ToJson(c)}).ToArray();
  var signs=UnityEngine.Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include,FindObjectsSortMode.None).Select(t=>new{path=Path(t.transform),text=t.text,position=t.transform.position.ToString("F3"),localPosition=t.transform.localPosition.ToString("F3"),rotation=t.transform.localEulerAngles.ToString(),scale=t.transform.lossyScale.ToString(),forward=t.transform.forward.ToString("F3"),fontSize=t.fontSize,rect=t.rectTransform.sizeDelta.ToString(),active=t.gameObject.activeInHierarchy}).ToArray();
  var colliders=origin.GetComponentsInChildren<Collider>(true).Select(c=>new{path=Path(c.transform),type=c.GetType().Name,layer=c.gameObject.layer,enabled=c.enabled,trigger=c.isTrigger}).ToArray();
  var result=new{playing=Application.isPlaying,rig,signs,colliders};
  string json=JsonConvert.SerializeObject(result,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/Stabilization/baseline-inspection.json",json);return json;
 }
}
