using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;using UnityEngine;using UnityEngine.InputSystem.XR;using Newtonsoft.Json;using SerenityPeaks;
public static class Phase6DiscoveryQA {
 public static async Task<string> Run(){if(!Application.isPlaying)throw new Exception("Play Mode required");var j=UnityEngine.Object.FindAnyObjectByType<ParkActivityJournal>();var head=Camera.main.transform;var driver=head.GetComponent<TrackedPoseDriver>();bool enabled=driver.enabled;var p=head.position;var q=head.rotation;var results=new List<object>();
  try{driver.enabled=false;foreach(var a in j.Activities.Where(a=>a.visit)){head.position=a.location.position+Vector3.up*1.65f;head.rotation=Quaternion.identity;await Task.Delay(350);results.Add(new{name=a.id,pass=j.IsComplete(a.id)});}results.Add(new{name="visits alone do not complete display or playground action",pass=!j.IsComplete("fountain-control")&&!j.IsComplete("playground")});}
  finally{head.SetPositionAndRotation(p,q);driver.enabled=enabled;}var json=JsonConvert.SerializeObject(results,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/Phase6/discovery-tests.json",json);return json;
 }
}
