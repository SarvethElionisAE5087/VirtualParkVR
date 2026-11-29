using System;using System.IO;using System.Linq;using System.Reflection;using System.Collections.Generic;using System.Threading.Tasks;using UnityEngine;using UnityEngine.Profiling;using Newtonsoft.Json;using SerenityPeaks;
public static class StabilizationPerformanceQA {
 public static async Task<string> Run(){
  var w=UnityEngine.Object.FindAnyObjectByType<ParkDrizzleController>();var game=UnityEngine.Object.FindAnyObjectByType<ParkBallGame>();var fields=new[]{"automaticWeather","fadeInSeconds","fadeOutSeconds"}.Select(n=>typeof(ParkDrizzleController).GetField(n,BindingFlags.Instance|BindingFlags.NonPublic)).ToArray();var old=fields.Select(f=>f.GetValue(w)).ToArray();
  var samples=new List<object>();int count=UnityEngine.Object.FindObjectsByType<ParticleSystem>().Length,frame=Time.frameCount,passes=game.TotalPasses;float start=Time.realtimeSinceStartup;long warm=0,last=0;int maxParticles=0;bool cleared=true;
  try{
   fields[0].SetValue(w,false);fields[1].SetValue(w,.3f);fields[2].SetValue(w,.5f);w.enabled=false;w.enabled=true;
   for(int cycle=0;cycle<5;cycle++){
    w.StartDrizzle();for(int i=0;i<12;i++){await Task.Delay(100);maxParticles=Math.Max(maxParticles,w.Droplets.particleCount);}
    w.ReturnToClear();await Task.Delay(2200);cleared &= w.Droplets.particleCount==0;
    last=Profiler.GetTotalAllocatedMemoryLong();if(cycle==0)warm=last;
    samples.Add(new{cycle,allocatedMB=last/1048576.0,managedMB=Profiler.GetMonoUsedSizeLong()/1048576.0,particles=w.Droplets.particleCount,systems=UnityEngine.Object.FindObjectsByType<ParticleSystem>().Length});
   }
  }finally{w.enabled=false;for(int i=0;i<fields.Length;i++)fields[i].SetValue(w,old[i]);w.enabled=true;}
  var report=new{method="Graphics-enabled batch Editor on existing laptop; five rapid weather cycles after the separate normal-duration transition test. No physical-headset or standalone-build performance claim.",pass=cleared&&maxParticles<=600&&UnityEngine.Object.FindObjectsByType<ParticleSystem>().Length==count&&last-warm<32*1048576L,cleared,maxParticles,systemCount=count,warmToEndAllocatedGrowthMB=(last-warm)/1048576.0,processWorkingSetMB=System.Diagnostics.Process.GetCurrentProcess().WorkingSet64/1048576.0,seconds=Time.realtimeSinceStartup-start,frames=Time.frameCount-frame,testFrameCap=Application.targetFrameRate,graphics=SystemInfo.graphicsDeviceName,systemRAMMB=SystemInfo.systemMemorySize,childBallPasses=game.TotalPasses-passes,samples};
  var json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/Stabilization/performance-observation.json",json);return json;
 }
}
