using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using SerenityPeaks;

public static class Phase4PatrolQA
{
    static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    public static async Task<string> Run(){
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var patrols=UnityEngine.Object.FindObjectsByType<ParkVisitorPatrol>().Where(p=>p.enabled).ToArray();
        var camera=Camera.main.transform;var states=patrols.ToDictionary(p=>p,p=>Field<Transform>(p,"viewer"));
        foreach(var p in patrols)p.GetType().GetField("viewer",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(p,null);
        var points=patrols.ToDictionary(p=>p,p=>new List<Vector3>());int unsupported=0;float timeScale=Time.timeScale;Time.timeScale=2;
        try{for(int i=0;i<65;i++){
            foreach(var p in patrols){var pos=p.transform.position;points[p].Add(pos);bool supported=Field<Collider[]>(p,"allowedPathSurfaces").Any(c=>c&&c.Raycast(new Ray(pos+Vector3.up*.2f,Vector3.down),out var h,.4f)&&h.normal.y>.8f);if(!supported)unsupported++;}
            await Task.Delay(200);
        }}finally{Time.timeScale=timeScale;foreach(var p in patrols)p.GetType().GetField("viewer",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(p,states[p]);}
        var report=new{method="26 simulated seconds, sampled every 0.4 seconds. Existing patrol movement/turns/ground checks; viewer distance culling temporarily bypassed.",unsupportedSamples=unsupported,patrols=points.Select(pair=>new{pair.Key.name,samples=pair.Value.Count,distance=pair.Value.Skip(1).Select((p,i)=>Vector3.Distance(p,pair.Value[i])).Sum(),boundsMetres=new Vector3(pair.Value.Max(p=>p.x)-pair.Value.Min(p=>p.x),pair.Value.Max(p=>p.y)-pair.Value.Min(p=>p.y),pair.Value.Max(p=>p.z)-pair.Value.Min(p=>p.z)).ToString()})};
        File.WriteAllText("Reports/SerenityPeaks/Phase4/patrol-safety.json",JsonConvert.SerializeObject(report,Formatting.Indented));return JsonConvert.SerializeObject(report);
    }
}
