using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;
using SerenityPeaks;
public static class AudioBenchDiagnosis {
 public static string Audit(){
  var o=UnityEngine.Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
  var m=UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();
  var input=new SerializedObject(m).FindProperty("interactionInputs").objectReferenceValue as UnityEngine.InputSystem.InputActionAsset;
  var report=new { playing=Application.isPlaying, frame=Time.frameCount, muted=EditorUtility.audioMasterMute, listenerPause=AudioListener.pause, listenerVolume=AudioListener.volume,timeScale=Time.timeScale,
   listeners=UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Select(a=>new{a.name,a.enabled,active=a.gameObject.activeInHierarchy,onCamera=a.GetComponent<Camera>()!=null}).ToArray(),
   sources=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include).Select(a=>new{a.name,a.enabled,active=a.gameObject.activeInHierarchy,a.mute,a.volume,a.loop,a.isPlaying,a.spatialBlend,a.minDistance,a.maxDistance,rolloff=a.rolloffMode.ToString(),clip=a.clip?a.clip.name:null,mixer=a.outputAudioMixerGroup?a.outputAudioMixerGroup.name:null,distance=o?Vector3.Distance(o.Camera.transform.position,a.transform.position):0}).ToArray(),
   input=input.actionMaps.Select(map=>new{map.name,map.enabled,actions=map.actions.Select(a=>new{a.name,a.enabled,controls=a.controls.Select(c=>c.path).ToArray()}).ToArray()}).ToArray(),
   seats=UnityEngine.Object.FindObjectsByType<ParkSeat>().Select(s=>new{s.name,s.IsOccupied,occupant=s.Occupant?s.Occupant.name:null,available=s.GetComponent<BenchRestPoint>()?.Available,eye=s.Eye.position.ToString(),exit=s.Exit.position.ToString()}).ToArray(),
   active=m.Active?m.Active.name:null,candidate=m.Candidate?m.Candidate.name:null, keyboard=UnityEngine.InputSystem.Keyboard.current!=null,
   mixerAssets=AssetDatabase.FindAssets("t:AudioMixer").Select(AssetDatabase.GUIDToAssetPath).ToArray()};
  var json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/AudioBenchRepair/"+(Application.isPlaying?"runtime":"saved")+"-audit.json",json);return json;
 }
 public static async Task<string> Output(){float[] data=new float[1024];float rms=0;int frame=Time.frameCount;for(int i=0;i<30;i++){AudioListener.GetOutputData(data,0);rms=Mathf.Max(rms,Mathf.Sqrt(data.Sum(v=>v*v)/data.Length));await Task.Delay(40);}return JsonConvert.SerializeObject(new{rms,frames=Time.frameCount-frame,muted=EditorUtility.audioMasterMute});}
}
