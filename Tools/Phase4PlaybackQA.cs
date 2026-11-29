using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using SerenityPeaks;

public static class Phase4PlaybackQA
{
    const string Folder="Reports/SerenityPeaks/Phase4/";
    static T Field<T>(object obj,string name)=>(T)obj.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);
    static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(obj,value);
    public static async Task<string> Audio(){
        if(!Application.isPlaying)throw new Exception("Requires Play Mode");
        var head=Camera.main.transform;var pos=head.position;var driver=head.GetComponent<TrackedPoseDriver>();bool enabled=driver.enabled;driver.enabled=false;
        var sources=UnityEngine.Object.FindObjectsByType<AudioSource>();var muted=sources.Select(a=>a.mute).ToArray();foreach(var a in sources)a.mute=true;
        var results=new List<object>();
        try{
            foreach(var name in new[]{"River south ambience","Pine wind ambience","Bird calls - west trees","Garden conversation ambience"}){
                var source=sources.Single(s=>s.name==name);source.mute=false;head.position=source.transform.position+Vector3.forward;
                var emitter=source.GetComponent<ParkAmbientEmitter>();Set(emitter,"nextCall",Time.time+.2f);
                await Task.Delay(600);int before=source.timeSamples;float rms=0;bool playing=false;
                for(int i=0;i<8;i++){var data=new float[1024];AudioListener.GetOutputData(data,0);rms=Mathf.Max(rms,Mathf.Sqrt(data.Sum(v=>v*v)/data.Length));playing|=source.isPlaying;await Task.Delay(50);}
                float near=source.volume;int advanced=source.timeSamples-before;
                head.position=source.transform.position+Vector3.forward*100;await Task.Delay(2300);float far=source.volume;
                results.Add(new{name,source.clip.length,playing,nearVolume=near,farVolume=far,listenerRms=rms,samplesAdvanced=advanced,passed=playing&&rms>.000001f&&near>far+.01f});source.mute=true;
            }
        }finally{head.position=pos;driver.enabled=enabled;for(int i=0;i<sources.Length;i++)sources[i].mute=muted[i];}
        File.WriteAllText(Folder+"audio-playback.json",JsonConvert.SerializeObject(results,Formatting.Indented));return JsonConvert.SerializeObject(results);
    }
    public static async Task<string> Footsteps(){
        if(!Application.isPlaying)throw new Exception("Requires Play Mode");
        var head=Camera.main.transform;var pos=head.position;var rot=head.rotation;var driver=head.GetComponent<TrackedPoseDriver>();bool enabled=driver.enabled;driver.enabled=false;
        var footsteps=UnityEngine.Object.FindAnyObjectByType<ParkPlayerFootsteps>();var results=new List<object>();
        try{
            head.position=new Vector3(0,1.8f,-22);await Task.Delay(350);int initial=footsteps.StepsPlayed;
            await Task.Delay(650);results.Add(new{test="No steps at rest",passed=footsteps.StepsPlayed==initial});
            for(int i=0;i<50;i++){head.position+=Vector3.forward*.045f;await Task.Delay(40);}
            int walked=footsteps.StepsPlayed-initial;results.Add(new{test="Gravel movement produces discrete steps",passed=walked>=2&&!footsteps.LastStepOnTimber,count=walked});
            initial=footsteps.StepsPlayed;await Task.Delay(700);results.Add(new{test="Stopping stops further footsteps",passed=footsteps.StepsPlayed==initial});
            head.position+=Vector3.right*8;await Task.Delay(100);results.Add(new{test="Teleport produces no footstep",passed=footsteps.StepsPlayed==initial});
            for(int i=0;i<10;i++){head.rotation*=Quaternion.Euler(0,9,0);await Task.Delay(30);}results.Add(new{test="Turning in place produces no footstep",passed=footsteps.StepsPlayed==initial});
            var deck=Field<Collider[]>(footsteps,"timberSurfaces").Single(c=>c.name=="Phase 2 - continuous bridge walking surface");
            var bridge=deck.transform.parent;head.position=bridge.TransformPoint(new Vector3(-2,1.895f,0));await Task.Delay(150);initial=footsteps.StepsPlayed;
            for(int i=0;i<50;i++){head.position+=bridge.right*.045f;await Task.Delay(40);}
            results.Add(new{test="Bridge movement selects timber recordings",passed=footsteps.StepsPlayed>initial&&footsteps.LastStepOnTimber,count=footsteps.StepsPlayed-initial});
        }finally{head.SetPositionAndRotation(pos,rot);driver.enabled=enabled;}
        File.WriteAllText(Folder+"footstep-check.json",JsonConvert.SerializeObject(results,Formatting.Indented));return JsonConvert.SerializeObject(results);
    }
}
