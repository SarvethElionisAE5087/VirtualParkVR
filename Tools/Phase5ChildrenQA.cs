using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;
using UnityEngine;using UnityEngine.AI;using UnityEngine.InputSystem.XR;using Newtonsoft.Json;using SerenityPeaks;
public static class Phase5ChildrenQA{
    public static async Task<string> Run(){
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var children=UnityEngine.Object.FindObjectsByType<ParkChildActivity>();var samples=new List<object>();var states=children.ToDictionary(c=>c,c=>new HashSet<string>());int outside=0;float minSeparation=999;
        int frame=Time.frameCount;
        for(int i=0;i<110;i++){
            foreach(var c in children){states[c].Add(c.State.ToString());var p=c.transform.position;if(p.x<10||p.x>24||p.z<-34.5||p.z>-23.4)outside++;}
            for(int a=0;a<children.Length;a++)for(int b=a+1;b<children.Length;b++)minSeparation=Mathf.Min(minSeparation,Vector3.Distance(children[a].transform.position,children[b].transform.position));
            if(i%10==0)samples.Add(new {time=Time.time,children=children.Select(c=>new{c.name,state=c.State.ToString(),position=c.transform.position.ToString(),c.Passes,c.SwingRides,nav=c.GetComponent<NavMeshAgent>().isOnNavMesh}).ToArray()});
            await Task.Delay(220);
        }
        var report=new{frames=Time.frameCount-frame,outside,minSeparation,children=children.Select(c=>new{c.name,c.Travelled,c.SwingRides,c.Passes,states=states[c].ToArray(),avatarValid=c.GetComponentInChildren<Animator>().avatar.isValid}),samples};File.WriteAllText("Reports/SerenityPeaks/Phase5/"+(UnityEngine.Object.FindAnyObjectByType<ParkBallGame>()?"ball-game-motion.json":"children-motion.json"),JsonConvert.SerializeObject(report,Formatting.Indented));return JsonConvert.SerializeObject(new{frames=Time.frameCount-frame,outside,minSeparation,children=children.Select(c=>new{c.name,c.Travelled,c.SwingRides,c.Passes,states=states[c].ToArray()})});
    }
    public static async Task<string> Capture(){
        var cam=Camera.main;var driver=cam.GetComponent<TrackedPoseDriver>();bool enabled=driver.enabled;driver.enabled=false;var pos=cam.transform.position;var rot=cam.transform.rotation;var rt=new RenderTexture(1280,800,24);var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);var old=cam.targetTexture;var active=RenderTexture.active;float aspect=cam.aspect;
        try{
            var shots=new[]{new {name="playground",position=new Vector3(17,1.8f,-22),look=new Vector3(17,1,-29)},new{name="child",position=new Vector3(18,1.6f,-22.8f),look=new Vector3(18,.9f,-25)},new{name="swing-child",position=new Vector3(11,1.65f,-26),look=new Vector3(13,1.1f,-29)}};
            foreach(var s in shots){cam.transform.SetPositionAndRotation(s.position,Quaternion.LookRotation(s.look-s.position));await Task.Delay(200);cam.targetTexture=rt;cam.aspect=1.6f;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();File.WriteAllBytes("Reports/SerenityPeaks/Phase5/"+s.name+".png",tex.EncodeToPNG());}
        }finally{cam.targetTexture=old;cam.aspect=aspect;RenderTexture.active=active;cam.transform.SetPositionAndRotation(pos,rot);driver.enabled=enabled;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
        return "Three real Unity camera renders saved.";
    }
}

