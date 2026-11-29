using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;

public static class Phase4Audio
{
    const string Root="Assets/SerenityPeaks/Phase4/Audio/";
    public static string Run()
    {
        Directory.CreateDirectory(Root+"ImportSources");
        foreach(string file in Directory.GetFiles("SourceDownloads/Phase4/Audio","*.mp3"))File.Copy(file,Root+"ImportSources/"+Path.GetFileName(file),true);
        AssetDatabase.Refresh();var report=new List<object>();
        foreach(string name in new[]{"river","wind","bird","conversation","gravel","wood"}) {
            string path=Root+"ImportSources/"+name+".mp3";
            var importer=(AudioImporter)AssetImporter.GetAtPath(path);importer.forceToMono=true;
            var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);clip.LoadAudioData();
            var samples=new float[clip.samples*clip.channels];if(!clip.GetData(samples,0))throw new Exception("Cannot decode "+path);
            float[] mono=Enumerable.Range(0,clip.samples).Select(i=>Enumerable.Range(0,clip.channels).Sum(c=>samples[i*clip.channels+c])/clip.channels).ToArray();
            int rate=clip.frequency;
            if(name=="gravel"||name=="wood") {
                int block=rate/100;var energies=new List<(int start,float energy)>();
                for(int i=block;i<mono.Length-rate/3;i+=block)energies.Add((i,mono.Skip(i).Take(block).Sum(v=>v*v)/block));
                var peaks=new List<int>();
                foreach(var e in energies.OrderByDescending(e=>e.energy)) {
                    if(peaks.Any(p=>Math.Abs(e.start-p)<rate*.48f))continue;
                    peaks.Add(e.start);if(peaks.Count==4)break;
                }
                for(int n=0;n<peaks.Count;n++) {
                    int start=Mathf.Max(0,peaks[n]-(int)(rate*.055f));int length=(int)(rate*.32f);
                    var cut=mono.Skip(start).Take(length).ToArray();Normalize(cut,.12f);Fade(cut,(int)(rate*.008f));
                    Save(name+"-step-"+(n+1),cut,rate,false);report.Add(new{source=name,startSeconds=start/(float)rate,seconds=cut.Length/(float)rate});
                }
            }else {
                float duration=name=="river"?24:name=="wind"?20:name=="bird"?Mathf.Min(clip.length,4):Mathf.Min(clip.length,9);
                var cut=mono.Take((int)(rate*duration)).ToArray();Normalize(cut,name=="bird"?.10f:.12f);
                bool loop=name=="river"||name=="wind";
                if(loop){int fade=rate/2;int length=cut.Length-fade;for(int i=0;i<fade;i++){float t=i/(float)fade;cut[length-fade+i]=cut[length-fade+i]*(1-t)+cut[i]*t;}cut=cut.Skip(fade).Take(length-fade).ToArray();}
                else Fade(cut,(int)(rate*.04f));
                Save(name,cut,rate,loop);report.Add(new{source=name,startSeconds=0f,seconds=cut.Length/(float)rate});
            }
        }
        AssetDatabase.Refresh();
        foreach(var path in Directory.GetFiles(Root,"*.wav")) {
            var importer=(AudioImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));importer.forceToMono=true;
            var s=importer.defaultSampleSettings;bool loop=path.EndsWith("river.wav")||path.EndsWith("wind.wav");
            s.loadType=loop?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat=loop?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;s.quality=.65f;
            s.sampleRateSetting=AudioSampleRateSetting.OverrideSampleRate;s.sampleRateOverride=44100;
            importer.defaultSampleSettings=s;importer.loadInBackground=true;importer.SaveAndReimport();
        }
        AssetDatabase.DeleteAsset(Root+"ImportSources"); // Source downloads are preserved outside Assets.
        File.WriteAllText("Reports/SerenityPeaks/Phase4/audio-derivation.json",JsonConvert.SerializeObject(report,Formatting.Indented));
        return "12 mono recordings authored: two streaming ambience loops, bird, conversation, 8 isolated footfalls. Originals preserved in SourceDownloads.";
    }
    static void Normalize(float[] data,float rms){float actual=Mathf.Sqrt(data.Sum(v=>(double)v*v)/data.Length>0?(float)(data.Sum(v=>(double)v*v)/data.Length):0);float peak=data.Max(v=>Mathf.Abs(v));float gain=Mathf.Min(rms/Mathf.Max(.0001f,actual),.75f/Mathf.Max(.0001f,peak));for(int i=0;i<data.Length;i++)data[i]*=gain;}
    static void Fade(float[] data,int n){for(int i=0;i<n&&i<data.Length;i++){data[i]*=i/(float)n;data[data.Length-1-i]*=i/(float)n;}}
    static void Save(string name,float[] data,int rate,bool loop){using(var w=new BinaryWriter(File.Create(Root+name+".wav"))){w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+data.Length*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(data.Length*2);foreach(float v in data)w.Write((short)(Mathf.Clamp(v,-1,1)*32767));}}
}
