using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;using UnityEngine;using UnityEditor;using UnityEngine.InputSystem.XR;using Unity.XR.CoreUtils;using SerenityPeaks;using Newtonsoft.Json;
public static class AudioBenchSoundQA {
 public static string Start(){_ = Run();return "Spatial audio test started; results in spatial-audio.json";}
 public static async Task<string> Run(){
  var o=UnityEngine.Object.FindAnyObjectByType<XROrigin>();var cc=o.GetComponent<CharacterController>();var head=o.Camera.transform;var driver=head.GetComponent<TrackedPoseDriver>();var g=o.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider>();bool tracking=driver.enabled,grav=g.enabled;var pos=o.transform.position;var rot=o.transform.rotation;var hp=head.localPosition;
  var sources=UnityEngine.Object.FindObjectsByType<AudioSource>();var muted=sources.Select(s=>s.mute).ToArray();var results=new List<object>();
  async Task<float> Listen(int count){var data=new float[1024];float rms=0;for(int i=0;i<count;i++){AudioListener.GetOutputData(data,0);rms=Mathf.Max(rms,Mathf.Sqrt(data.Sum(x=>x*x)/data.Length));await Task.Delay(50);}return rms;}
  void Place(Vector3 eye){cc.enabled=false;o.transform.position+=eye-head.position;cc.enabled=true;Physics.SyncTransforms();}
  try{driver.enabled=false;g.enabled=false;foreach(var s in sources)s.mute=true;
   foreach(var emitter in UnityEngine.Object.FindObjectsByType<ParkAmbientEmitter>()){
    var s=emitter.GetComponent<AudioSource>();s.mute=false;Place(s.transform.position+Vector3.up*1.5f+Vector3.back*2);await Task.Delay(1200);
    var call=typeof(ParkAmbientEmitter).GetField("nextCall",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);call.SetValue(emitter,Time.time);
    float near=await Listen(30);Place(s.transform.position+Vector3.right*(s.maxDistance+10));await Task.Delay(1200);float far=await Listen(5);results.Add(new{name=s.name,pass=near>.000001f&&far<near*.01f,near,far,clip=s.clip?s.clip.name:null,spatial=s.spatialBlend});s.mute=true;
   }
   var waterfall=UnityEngine.Object.FindAnyObjectByType<WaterfallAudioProximity>();
   if(waterfall){var s=waterfall.GetComponent<AudioSource>();s.mute=false;Place(s.transform.position+Vector3.up*1.5f+Vector3.back*2);await Task.Delay(1200);float near=await Listen(30);Place(s.transform.position+Vector3.right*(s.maxDistance+60));await Task.Delay(1200);float far=await Listen(5);results.Add(new{name=s.name,pass=near>.000001f&&far<near*.01f,near,far,clip=s.clip?s.clip.name:null,spatial=s.spatialBlend});s.mute=true;}
  }finally{for(int i=0;i<sources.Length;i++)if(sources[i])sources[i].mute=muted[i];cc.enabled=false;o.transform.SetPositionAndRotation(pos,rot);head.localPosition=hp;cc.enabled=true;driver.enabled=tracking;g.enabled=grav;g.ResetFallForce();}
  File.WriteAllText("Reports/SerenityPeaks/AudioBenchRepair/spatial-audio.json",JsonConvert.SerializeObject(results,Formatting.Indented));return JsonConvert.SerializeObject(results);
 }
}
