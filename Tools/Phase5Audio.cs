using System;using System.IO;using System.Linq;using System.Collections.Generic;using Newtonsoft.Json;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using SerenityPeaks;
public static class Phase5Audio{
    const string Root="Assets/SerenityPeaks/Phase5/Audio/";
    public static string Run(){
        if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/VirtualPark_Main.unity")throw new Exception("Open VirtualPark_Main outside Play Mode.");Directory.CreateDirectory(Root);AssetDatabase.Refresh();var report=new List<object>();
        foreach(var name in new[]{"ball-impact","swing-creak"}){
            var path="Assets/SerenityPeaks/Phase5/AudioSources/"+name+".mp3";var importer=(AudioImporter)AssetImporter.GetAtPath(path);importer.forceToMono=true;var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            var source=AssetDatabase.LoadAssetAtPath<AudioClip>(path);source.LoadAudioData();var samples=new float[source.samples*source.channels];if(!source.GetData(samples,0))throw new Exception("Audio decode failed");var data=Enumerable.Range(0,source.samples).Select(i=>Enumerable.Range(0,source.channels).Sum(c=>samples[i*source.channels+c])/source.channels).ToArray();
            int rate=source.frequency;int start=0;int length=data.Length;
            if(name=="swing-creak"){
                int block=rate/50;var energies=new List<(int pos,float rms)>();for(int i=rate/2;i<data.Length-rate;i+=block)energies.Add((i,data.Skip(i).Take(block).Sum(v=>v*v)/block));
                int peak=energies.OrderByDescending(e=>e.rms).First().pos;start=Mathf.Max(0,peak-(int)(rate*.15f));length=(int)(rate*.65f);
            }
            var cut=data.Skip(start).Take(length).ToArray();float peakValue=cut.Max(v=>Mathf.Abs(v));float gain=.6f/Mathf.Max(.001f,peakValue);for(int i=0;i<cut.Length;i++)cut[i]*=gain;int fade=(int)(rate*.008f);for(int i=0;i<fade&&i<cut.Length;i++){cut[i]*=i/(float)fade;cut[cut.Length-1-i]*=i/(float)fade;}
            using(var w=new BinaryWriter(File.Create(Root+name+".wav"))){w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+cut.Length*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(cut.Length*2);foreach(float v in cut)w.Write((short)(Mathf.Clamp(v,-1,1)*32767));}
            report.Add(new{name,source=path,startSeconds=start/(float)rate,seconds=cut.Length/(float)rate});
        }
        AssetDatabase.Refresh();foreach(var path in Directory.GetFiles(Root,"*.wav").Select(p=>p.Replace('\\','/'))){var importer=(AudioImporter)AssetImporter.GetAtPath(path);importer.forceToMono=true;var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;settings.sampleRateSetting=AudioSampleRateSetting.OverrideSampleRate;settings.sampleRateOverride=44100;importer.defaultSampleSettings=settings;importer.SaveAndReimport();}
        var ball=UnityEngine.Object.FindAnyObjectByType<ParkBall>();var audio=Source(ball.gameObject,12);Set(ball,"impactSource",audio);Set(ball,"impactClip",AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"ball-impact.wav"));
        foreach(var swing in UnityEngine.Object.FindObjectsByType<ParkSwing>()){audio=Source(swing.gameObject,10);Set(swing,"creakSource",audio);Set(swing,"creakClip",AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"swing-creak.wav"));}
        foreach(var child in UnityEngine.Object.FindObjectsByType<ParkChildActivity>()){audio=Source(child.gameObject,10);Set(child,"activityAudio",audio);var so=new SerializedObject(child);var p=so.FindProperty("footsteps");p.arraySize=4;for(int i=0;i<4;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/SerenityPeaks/Phase4/Audio/gravel-step-"+(i+1)+".wav");so.ApplyModifiedPropertiesWithoutUndo();}
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        File.WriteAllText("Reports/SerenityPeaks/Phase5/audio-derivation.json",JsonConvert.SerializeObject(report,Formatting.Indented));return "Real CC0 ball impact and swing foley assigned; three children reuse gravel footfalls. Optional child voices remain empty.";
    }
    static AudioSource Source(GameObject go,float far){var source=go.GetComponent<AudioSource>();if(!source)source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=1;source.dopplerLevel=0;source.minDistance=1.5f;source.maxDistance=far;source.rolloffMode=AudioRolloffMode.Linear;source.priority=110;return source;}
    static void Set(UnityEngine.Object o,string n,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
}

