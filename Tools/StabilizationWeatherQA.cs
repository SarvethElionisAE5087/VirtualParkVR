using System;using System.IO;using System.Linq;using System.Reflection;using System.Collections.Generic;using System.Threading.Tasks;using UnityEngine;using UnityEngine.Profiling;using Newtonsoft.Json;using SerenityPeaks;
public static class StabilizationWeatherQA {
 const string Folder="Reports/SerenityPeaks/Stabilization/";
 static FieldInfo Field(string n)=>typeof(ParkDrizzleController).GetField(n,BindingFlags.Instance|BindingFlags.NonPublic);
 public static async Task<string> Run(){
  if(!Application.isPlaying)throw new Exception("Play Mode required");var w=UnityEngine.Object.FindAnyObjectByType<ParkDrizzleController>();var ps=w.Droplets;var results=new List<object>();int systems=UnityEngine.Object.FindObjectsByType<ParticleSystem>().Length;int max=0;float maxStep=0,last=0;
  void Check(string n,bool p,object detail=null)=>results.Add(new{name=n,pass=p,detail});
  bool automatic=(bool)Field("automaticWeather").GetValue(w);Field("automaticWeather").SetValue(w,false);
  long before=Profiler.GetTotalAllocatedMemoryLong();int frames=Time.frameCount;
  try{
   w.enabled=false;w.enabled=true;Check("clear startup",w.State==ParkDrizzleController.WeatherState.Clear&&ps.particleCount==0);
   w.StartDrizzle();w.StartDrizzle();
   for(int i=0;i<50;i++){await Task.Delay(100);max=Math.Max(max,ps.particleCount);maxStep=Mathf.Max(maxStep,Mathf.Abs(w.Intensity-last));last=w.Intensity;}
   Check("fade in and bounded visible particles",w.Intensity>.99f&&max>30&&max<=ps.main.maxParticles,new{max,maxStep,intensity=w.Intensity});
   var a=new ParticleSystem.Particle[600];int count=ps.GetParticles(a);await Task.Delay(130);var b=new ParticleSystem.Particle[600];int count2=ps.GetParticles(b);var old=a.Take(count).ToDictionary(p=>p.randomSeed,p=>p.position);var drops=b.Take(count2).Where(p=>old.ContainsKey(p.randomSeed)).Select(p=>p.position.y-old[p.randomSeed].y).ToArray();
   Check("droplets fall in world space",drops.Length>10&&drops.Average()<-.1f&&ps.main.simulationSpace==ParticleSystemSimulationSpace.World,new{tracked=drops.Length,meanDeltaY=drops.Length>0?drops.Average():0});
   Capture("drizzle-active");
   w.ReturnToClear();float start=w.Intensity;await Task.Delay(1000);Check("gradual fade out",w.Intensity>0&&w.Intensity<start,new{start,current=w.Intensity});
   await Task.Delay(6900);Check("clear returns and particles expire",w.State==ParkDrizzleController.WeatherState.Clear&&ps.particleCount==0,new{state=w.State.ToString(),particles=ps.particleCount});
   Capture("drizzle-clear");
   for(int i=0;i<3;i++){w.StartDrizzle();await Task.Delay(250);w.enabled=false;Check("disable immediately stops owned effect "+i,ps.particleCount==0&&!ps.isPlaying&&w.Intensity==0);w.enabled=true;}
   // Exercise the scheduler itself with a guaranteed probability, then restore all settings.
   var interval=Field("checkInterval").GetValue(w);var probability=Field("drizzleProbability").GetValue(w);Field("checkInterval").SetValue(w,new Vector2(.1f,.1f));Field("drizzleProbability").SetValue(w,1f);Field("automaticWeather").SetValue(w,true);w.enabled=false;w.enabled=true;await Task.Delay(450);
   Check("eligible random scheduler starts rain",w.State==ParkDrizzleController.WeatherState.Drizzle);
   Field("checkInterval").SetValue(w,interval);Field("drizzleProbability").SetValue(w,probability);
   Check("one reused controller and emitter",UnityEngine.Object.FindObjectsByType<ParkDrizzleController>().Length==1&&UnityEngine.Object.FindObjectsByType<ParticleSystem>().Length==systems);
   Check("no duplicate player or listener",UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>().Length==1&&UnityEngine.Object.FindObjectsByType<AudioListener>().Length==1);
   results.Add(new{name="memory observation",beforeMB=before/1048576.0,afterMB=Profiler.GetTotalAllocatedMemoryLong()/1048576.0,frames=Time.frameCount-frames,particleCap=ps.main.maxParticles});
  }finally{Field("automaticWeather").SetValue(w,automatic);w.enabled=false;w.enabled=true;}
  string json=JsonConvert.SerializeObject(results,Formatting.Indented);File.WriteAllText(Folder+"weather-tests.json",json);return json;
 }
 static void Capture(string name){var cam=Camera.main;var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var old=cam.targetTexture;var active=RenderTexture.active;float aspect=cam.aspect;
  try{cam.targetTexture=rt;cam.aspect=1.6f;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes(Folder+name+".png",tex.EncodeToPNG());}
  finally{cam.targetTexture=old;cam.aspect=aspect;RenderTexture.active=active;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
 }
}
