using System;using System.IO;using System.Linq;using System.Threading.Tasks;using UnityEngine;using UnityEngine.InputSystem.XR;using SerenityPeaks;
public static class Phase6WildlifeCapture {
 public static async Task<string> Run(){var cam=Camera.main;var driver=cam.GetComponent<TrackedPoseDriver>();bool enabled=driver.enabled;var p=cam.transform.position;var q=cam.transform.rotation;var b=UnityEngine.Object.FindObjectsByType<ParkButterfly>().First();var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var old=cam.targetTexture;var active=RenderTexture.active;float aspect=cam.aspect;
  try{driver.enabled=false;cam.transform.position=b.transform.position+Vector3.back*.9f+Vector3.up*.3f;cam.transform.LookAt(b.transform);await Task.Delay(120);cam.targetTexture=rt;cam.aspect=1.6f;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes("Reports/SerenityPeaks/Phase6/butterfly-close-inspection.png",tex.EncodeToPNG());}
  finally{cam.targetTexture=old;cam.aspect=aspect;RenderTexture.active=active;cam.transform.SetPositionAndRotation(p,q);driver.enabled=enabled;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}return "Close inspection render, crouched camera; normal eye-level views are separate.";
 }
}
