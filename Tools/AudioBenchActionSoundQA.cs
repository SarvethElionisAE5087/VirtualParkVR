using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;
using UnityEngine;using UnityEngine.InputSystem.XR;using Newtonsoft.Json;using SerenityPeaks;
public static class AudioBenchActionSoundQA{
    public static async Task<string> Run(){
        if(!Application.isPlaying)throw new Exception("Play Mode required");var head=Camera.main.transform;var driver=head.GetComponent<TrackedPoseDriver>();bool tracking=driver.enabled;var pos=head.position;var gravity=UnityEngine.Object.FindAnyObjectByType<UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider>();bool gravityEnabled=gravity.enabled;
        var sources=UnityEngine.Object.FindObjectsByType<AudioSource>();var mute=sources.Select(s=>s.mute).ToArray();foreach(var s in sources)s.mute=true;
        var ball=UnityEngine.Object.FindAnyObjectByType<ParkBall>();var ballPos=ball.Body.position;var swing=UnityEngine.Object.FindObjectsByType<ParkSwing>().Single(s=>s.name.EndsWith("2"));var seat=swing.GetComponent<ParkSeat>();var dummy=new GameObject("Temporary audio QA occupant");var results=new List<object>();
        var children=UnityEngine.Object.FindObjectsByType<ParkChildActivity>();var childEnabled=children.Select(c=>c.enabled).ToArray();foreach(var c in children.Where(c=>c.name!="Playground child 3"))c.enabled=false;
        async Task<float> Listen(int count){float peak=0;var data=new float[1024];for(int i=0;i<count;i++){AudioListener.GetOutputData(data,0);peak=Mathf.Max(peak,Mathf.Sqrt(data.Sum(v=>v*v)/data.Length));await Task.Delay(40);}return peak;}
        try{
            driver.enabled=false;gravity.enabled=false;var source=ball.GetComponent<AudioSource>();source.mute=false;ball.Body.position=new Vector3(18,1.6f,-25.2f);ball.Body.linearVelocity=Vector3.zero;head.position=new Vector3(18,1.5f,-24);int impacts=ball.ImpactCount;
            float near=await Listen(40);head.position=new Vector3(100,1.5f,100);await Task.Delay(180);ball.Body.position=new Vector3(18,1.6f,-25.2f);ball.Body.linearVelocity=Vector3.zero;float far=await Listen(40);
            results.Add(new{name="collision-triggered ball audio and attenuation",pass=near>.00001f&&far<near*.01f&&ball.ImpactCount>impacts,near,far,impacts=ball.ImpactCount-impacts});source.mute=true;
            source=swing.GetComponent<AudioSource>();source.mute=false;seat.TryOccupy(dummy.transform);head.position=seat.Eye.position+Vector3.forward;near=await Listen(110);head.position=new Vector3(100,1.5f,100);await Task.Delay(180);far=await Listen(100);
            results.Add(new{name="motion-triggered swing audio and attenuation",pass=near>.00001f&&far<near*.01f,near,far});source.mute=true;
            var child=children.First(c=>c.name=="Playground child 1");child.enabled=true;source=child.GetComponent<AudioSource>();source.mute=false;head.position=child.transform.position+Vector3.up*1.5f+Vector3.back*2;near=await Listen(110);results.Add(new{name="child movement plays reused footfalls",pass=near>.000001f,rms=near});
            results.Add(new{name="one active listener",pass=UnityEngine.Object.FindObjectsByType<AudioListener>().Count(a=>a.enabled)==1});
        }finally{seat.Release(dummy.transform);swing.RequestStop();UnityEngine.Object.DestroyImmediate(dummy);ball.Body.position=ballPos;ball.Body.linearVelocity=Vector3.zero;for(int i=0;i<children.Length;i++)children[i].enabled=childEnabled[i];head.position=pos;driver.enabled=tracking;gravity.enabled=gravityEnabled;for(int i=0;i<sources.Length;i++)sources[i].mute=mute[i];}
        File.WriteAllText("Reports/SerenityPeaks/AudioBenchRepair/action-audio.json",JsonConvert.SerializeObject(results,Formatting.Indented));return JsonConvert.SerializeObject(results);
    }
}


