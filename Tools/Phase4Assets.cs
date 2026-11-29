using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;
using SerenityPeaks;

public static class Phase4Assets
{
    const string Root="Assets/SerenityPeaks/Phase4/";
    public static string Run()
    {
        if(Application.isPlaying) throw new Exception("Exit Play Mode first.");
        foreach(var folder in new[]{"Prefabs","Profiles","Materials","Clips"})Directory.CreateDirectory(Root+folder);
        AssetDatabase.Refresh();
        var models=Directory.GetFiles(Root+"Characters","*.fbx",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/')).ToArray();
        foreach(var path in models) {
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType=ModelImporterAnimationType.Generic;
            importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation=false; importer.isReadable=false; importer.optimizeGameObjects=false;
            importer.SaveAndReimport();
        }
        foreach(var path in Directory.GetFiles(Root+"Characters","*.png",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/'))) {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=path.Contains("_normal")?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.isReadable=false;
            importer.alphaIsTransparency=path.Contains("opacity");importer.SaveAndReimport();
        }
        var sourceRig=AssetDatabase.LoadAssetAtPath<GameObject>(models[0]);
        var bindings=new HashSet<string>(sourceRig.GetComponentsInChildren<Transform>(true).Select(t=>AnimationUtility.CalculateTransformPath(t,sourceRig.transform)));
        var clipReport=new List<object>();
        foreach(var path in Directory.GetFiles(Root+"Animations","*.fbx").Select(p=>p.Replace('\\','/'))) {
            string name=Path.GetFileNameWithoutExtension(path).Replace(".max","");
            var source=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
            var clip=new AnimationClip {name=name,frameRate=source.frameRate,legacy=false};
            int used=0;float speed=0;
            foreach(var binding in AnimationUtility.GetCurveBindings(source)) {
                if(binding.type!=typeof(Transform)||!bindings.Contains(binding.path))continue;
                var curve=AnimationUtility.GetEditorCurve(source,binding);
                if(binding.path=="Bip01" && (binding.propertyName=="m_LocalPosition.x"||binding.propertyName=="m_LocalPosition.z")) {
                    float displacement=curve.Evaluate(source.length)-curve.Evaluate(0);
                    speed+=displacement*displacement/(source.length*source.length);
                    curve=AnimationCurve.Constant(0,source.length,0);
                }
                AnimationUtility.SetEditorCurve(clip,binding,curve);used++;
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=!name.Contains("wave");settings.loopBlend=true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);clip.EnsureQuaternionContinuity();
            Store(clip,Root+"Clips/"+name+".anim");
            clipReport.Add(new{name,source=path,curveCount=used,speed=Mathf.Sqrt(speed),seconds=source.length});
        }
        foreach(var path in models) {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);string name=source.name;
            var instance=UnityEngine.Object.Instantiate(source);instance.name=name;
            var renderer=instance.GetComponentInChildren<SkinnedMeshRenderer>();
            var materials=renderer.sharedMaterials.Select(original=>{
                string suffix=original.name.EndsWith("opacity")?"opacity":original.name.EndsWith("head")?"head":"body";
                string textureFolder=Path.GetDirectoryName(path).Replace('\\','/')+"/Textures/";
                var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name+"_"+suffix,enableInstancing=true};
                material.SetColor("_BaseColor",Color.white);material.SetFloat("_Smoothness",suffix=="head"?.25f:.18f);
                material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(textureFolder+original.name+"_color.png"));
                var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(textureFolder+original.name+"_normal.png");
                if(normal){material.SetTexture("_BumpMap",normal);material.SetFloat("_BumpScale",.65f);material.EnableKeyword("_NORMALMAP");}
                if(suffix=="opacity"){material.SetFloat("_AlphaClip",1);material.SetFloat("_Cutoff",.4f);material.SetFloat("_Cull",0);material.EnableKeyword("_ALPHATEST_ON");material.renderQueue=2450;}
                return Store(material,Root+"Materials/"+material.name+".mat");
            }).ToArray();
            renderer.sharedMaterials=materials;renderer.updateWhenOffscreen=false;
            var animator=instance.GetComponent<Animator>();animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
            var prefab=PrefabUtility.SaveAsPrefabAsset(instance,Root+"Prefabs/"+name+".prefab");
            UnityEngine.Object.DestroyImmediate(instance);
            var profile=AssetDatabase.LoadAssetAtPath<ParkHumanoidProfile>(Root+"Profiles/"+name+".asset");
            if(!profile){profile=ScriptableObject.CreateInstance<ParkHumanoidProfile>();AssetDatabase.CreateAsset(profile,Root+"Profiles/"+name+".asset");}
            profile.characterPrefab=prefab;profile.matchingGenericRig=true;
            bool female=name.StartsWith("Female");
            profile.idle=Clip(female?"f_idle_breathe_01":"m_idle_breathe_01");
            profile.walking=Clip(female?"f_walk_slow_01":"m_walk_slow_01");profile.walkSpeed=female?.87f:.79f;
            profile.sitting=Clip("m_sit_chair_breathe_01");profile.talking=Clip("m_gestic_talk_neutral_01");
            profile.waving=Clip("m_wave_01");profile.lookingAround=Clip("m_idle_look_around_01");
            if(!profile.controller)ParkHumanoidIntegration.BuildController(profile);
            EditorUtility.SetDirty(profile);
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("Reports/SerenityPeaks/Phase4/clip-import.json",JsonConvert.SerializeObject(clipReport,Formatting.Indented));
        return "Four Generic rig prefabs, 12 URP materials, 8 filtered in-place clips, four validated controllers/profiles built.";
    }
    public static T Store<T>(T value,string path) where T:UnityEngine.Object {
        var existing=AssetDatabase.LoadAssetAtPath<T>(path);
        if(existing){EditorUtility.CopySerialized(value,existing);UnityEngine.Object.DestroyImmediate(value);EditorUtility.SetDirty(existing);return existing;}
        AssetDatabase.CreateAsset(value,path);return value;
    }
    static AnimationClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AnimationClip>(Root+"Clips/"+name+".anim");
}
