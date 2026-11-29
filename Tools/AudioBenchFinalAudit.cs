using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEngine.SceneManagement;using UnityEngine.InputSystem;using UnityEngine.XR.Interaction.Toolkit.Inputs;using Unity.XR.CoreUtils;using SerenityPeaks;using Newtonsoft.Json;
public static class AudioBenchFinalAudit {
 public static string Run(){
  var scene=SceneManager.GetActiveScene();var objects=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
  var missingScripts=new List<string>();var brokenReferences=new List<string>();
  foreach(var t in objects)foreach(var c in t.GetComponents<Component>()){
   if(!c){missingScripts.Add(t.name);continue;}
   var so=new SerializedObject(c);var prop=so.GetIterator();
   while(prop.NextVisible(true))if(prop.propertyType==SerializedPropertyType.ObjectReference&&prop.objectReferenceValue==null&&!prop.objectReferenceEntityIdValue.Equals(default(UnityEngine.EntityId)))brokenReferences.Add(t.name+"/"+c.GetType().Name+"/"+prop.propertyPath);
  }
  var origins=UnityEngine.Object.FindObjectsByType<XROrigin>();var sources=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include);var manager=UnityEngine.Object.FindAnyObjectByType<InputActionManager>();
  var report=new{scene=scene.path,playing=Application.isPlaying,frame=Time.frameCount,muted=EditorUtility.audioMasterMute,listenerPause=AudioListener.pause,listenerVolume=AudioListener.volume,originCount=origins.Length,missingScripts,brokenReferences,
   listeners=UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Select(a=>new{a.name,a.enabled,active=a.gameObject.activeInHierarchy,onPlayerCamera=origins.Any(o=>o.Camera&&o.Camera.transform==a.transform)}).ToArray(),
   managedInputAssets=manager.actionAssets.Select(a=>AssetDatabase.GetAssetPath(a)).ToArray(),maps=manager.actionAssets.SelectMany(a=>a.actionMaps).Select(m=>new{m.name,m.enabled}).ToArray(),
   sourceCount=sources.Length,sources=sources.Select(s=>new{s.name,s.enabled,active=s.gameObject.activeInHierarchy,s.mute,s.volume,s.isPlaying,clip=s.clip?s.clip.name:null,s.spatialBlend,s.minDistance,s.maxDistance,rolloff=s.rolloffMode.ToString()}).ToArray(),
   audioReferences=objects.SelectMany(t=>t.GetComponents<MonoBehaviour>()).Where(c=>c&&c.GetType().Namespace=="SerenityPeaks").SelectMany(c=>{var list=new List<object>();var so=new SerializedObject(c);var p=so.GetIterator();while(p.NextVisible(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceValue is AudioClip clip)list.Add(new{component=c.GetType().Name,owner=c.name,field=p.propertyPath,clip=AssetDatabase.GetAssetPath(clip)});return list;}).ToArray()};
  var json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/AudioBenchRepair/final-"+(Application.isPlaying?"runtime":"saved")+"-audit.json",json);return JsonConvert.SerializeObject(new{scene=scene.path,missingScripts=missingScripts.Count,brokenReferences=brokenReferences.Count,origins=origins.Length,sources=sources.Length,muted=EditorUtility.audioMasterMute});
 }
}
