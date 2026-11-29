using System;using System.IO;using System.Linq;using UnityEngine;using UnityEngine.InputSystem.XR;using TMPro;using Newtonsoft.Json;
public static class StabilizationSignCapture {
 public static string Before()=>Capture("before");public static string After()=>Capture("after");
 static string Capture(string phase){
  var cam=Camera.main;var driver=cam.GetComponent<TrackedPoseDriver>();bool enabled=driver&&driver.enabled;if(driver)driver.enabled=false;var pos=cam.transform.position;var rot=cam.transform.rotation;var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var old=cam.targetTexture;var active=RenderTexture.active;float aspect=cam.aspect;
  var names=new[]{"Welcoming timber entrance","Welcome information board","To the waterfall","To the ridge","To the lake","To the garden","Garden welcome marker","Lake overlook marker","High valley viewpoint","Entrance discovery board","Fountain discovery board","Garden discovery board"};
  try{foreach(var name in names){var p=GameObject.Find(name).transform;var label=p.GetComponentsInChildren<TextMeshPro>().First();Vector3 look=label.transform.position;float distance=name.Contains("entrance")?8:name.Contains("discovery")?2.2f:4;Vector3 outward=-p.forward;if(name.Contains("discovery"))outward=p.forward;Vector3 eye=p.position+outward*distance;eye.y=p.position.y+1.65f;if(name=="High valley viewpoint"){eye=p.TransformPoint(new Vector3(-2.3f,1.65f,-2));look=label.transform.position;}
   if(name=="Welcoming timber entrance"){eye=new Vector3(0,1.7f,-22);look=p.position+Vector3.up*3.8f;}
   cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));cam.targetTexture=rt;cam.aspect=1.6f;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes("Reports/SerenityPeaks/Stabilization/sign-"+phase+"-"+name.Replace(' ','-')+".png",tex.EncodeToPNG());
  }}finally{cam.targetTexture=old;cam.aspect=aspect;RenderTexture.active=active;cam.transform.SetPositionAndRotation(pos,rot);if(driver)driver.enabled=enabled;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}return "Captured 12 sign approaches: "+phase;
 }
}
