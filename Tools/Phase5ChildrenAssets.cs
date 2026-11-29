using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.Animations;using Newtonsoft.Json;
public static class Phase5ChildrenAssets{
    const string Root="Assets/SerenityPeaks/Phase5/";
    public static string Run(){
        if(Application.isPlaying)throw new Exception("Exit Play Mode");
        foreach(var folder in new[]{"Materials","Clips","Prefabs","Controllers"})Directory.CreateDirectory(Root+folder);AssetDatabase.Refresh();
        var report=new List<object>();
        foreach(var path in Directory.GetFiles(Root+"Characters","*.png",SearchOption.AllDirectories).Select(p=>p.Replace('\\','/'))){var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=path.Contains("_normal")?TextureImporterType.NormalMap:TextureImporterType.Default;imp.maxTextureSize=1024;imp.mipmapEnabled=true;imp.alphaIsTransparency=path.Contains("opacity");imp.SaveAndReimport();}
        foreach(string name in new[]{"Female_Child_01","Male_Child_01"}){
            string modelPath=Root+"Characters/"+name+"/"+name+".fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(modelPath);
            importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;importer.importAnimation=false;importer.optimizeGameObjects=false;importer.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);var obj=UnityEngine.Object.Instantiate(model);obj.name=name;obj.hideFlags=HideFlags.HideAndDontSave;
            string prefix=obj.GetComponentsInChildren<Transform>().First(t=>t.parent==obj.transform && t.name.StartsWith("Bip")).name; var bones=obj.GetComponentsInChildren<Transform>().ToDictionary(t=>AnimationUtility.CalculateTransformPath(t,obj.transform).Replace(prefix,"Bip01"));
            string sex=name.StartsWith("Female")?"f":"m";
            var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/SerenityPeaks/Phase4/Clips/"+sex+"_idle_breathe_01.anim");
            var rootBinding=AnimationUtility.GetCurveBindings(idle).First(b=>b.path=="Bip01"&&b.propertyName=="m_LocalPosition.y");
            float ratio=bones["Bip01"].localPosition.y/AnimationUtility.GetEditorCurve(idle,rootBinding).Evaluate(0);
            if(ratio<.4f||ratio>1)throw new Exception("Unexpected child skeleton ratio: "+ratio);
            var clips=new Dictionary<string,AnimationClip>();
            foreach(var action in new[]{"idle","walk","run","sit"}){
                string clipName=action=="idle"?sex+"_idle_breathe_01":action=="walk"?sex+"_walk_slow_01":action=="run"?sex+"_run_slow_01":"m_sit_chair_breathe_01";
                var source=action=="run"?AssetDatabase.LoadAllAssetsAtPath(Root+"Animations/"+clipName+".max.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__")):AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/SerenityPeaks/Phase4/Clips/"+clipName+".anim");
                var clip=new AnimationClip{name=name+"_"+action,frameRate=source.frameRate};float speed=0;
                foreach(var binding in AnimationUtility.GetCurveBindings(source)){
                    if(binding.type!=typeof(Transform)||!bones.ContainsKey(binding.path))continue;
                    var curve=AnimationUtility.GetEditorCurve(source,binding);
                    if(binding.propertyName.StartsWith("m_LocalPosition.")){
                        int axis=binding.propertyName.EndsWith("x")?0:binding.propertyName.EndsWith("y")?1:2;
                        if(binding.path=="Bip01"){
                            if(axis!=1){float delta=curve.Evaluate(source.length)-curve.Evaluate(0);speed+=delta*delta/(source.length*source.length);curve=AnimationCurve.Constant(0,source.length,0);}
                            else {var keys=curve.keys;for(int k=0;k<keys.Length;k++){keys[k].value*=ratio;keys[k].inTangent*=ratio;keys[k].outTangent*=ratio;}curve=new AnimationCurve(keys);}
                        }else curve=AnimationCurve.Constant(0,source.length,bones[binding.path].localPosition[axis]);
                    }
                    var mapped=binding;mapped.path=binding.path.Replace("Bip01",prefix);AnimationUtility.SetEditorCurve(clip,mapped,curve);
                }
                var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;settings.loopBlend=true;AnimationUtility.SetAnimationClipSettings(clip,settings);clip.EnsureQuaternionContinuity();
                clips[action]=Store(clip,Root+"Clips/"+clip.name+".anim");report.Add(new{name,action,source=AssetDatabase.GetAssetPath(source),ratio,derivedRootSpeed=Mathf.Sqrt(speed)*ratio,note="Native child bone translations preserved; matching Generic rotations and scaled pelvis height."});
            }
            foreach(var renderer in obj.GetComponentsInChildren<SkinnedMeshRenderer>()){
                renderer.sharedMaterials=renderer.sharedMaterials.Select(original=>{
                    string folder=Root+"Characters/"+name+"/Textures/";var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name+"_"+original.name,enableInstancing=true};
                    var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+original.name+"_color.png");if(!texture)throw new Exception("Missing child texture "+original.name);
                    material.SetTexture("_BaseMap",texture);material.SetFloat("_Smoothness",.2f);var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+original.name+"_normal.png");if(normal){material.SetTexture("_BumpMap",normal);material.SetFloat("_BumpScale",.5f);material.EnableKeyword("_NORMALMAP");}
                    if(original.name.Contains("opacity")){material.SetFloat("_AlphaClip",1);material.SetFloat("_Cutoff",.4f);material.SetFloat("_Cull",0);material.EnableKeyword("_ALPHATEST_ON");material.renderQueue=2450;}
                    return Store(material,Root+"Materials/"+material.name+".mat");
                }).ToArray();
            }
            string controllerPath=Root+"Controllers/"+name+".controller";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(!controller){
                controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);controller.AddParameter("Activity",AnimatorControllerParameterType.Int);
                var machine=controller.layers[0].stateMachine;var move=machine.AddState("Idle walk run");machine.defaultState=move;
                var blend=new BlendTree{name="Grounded child speed",blendType=BlendTreeType.Simple1D,blendParameter="Speed",useAutomaticThresholds=false};AssetDatabase.AddObjectToAsset(blend,controller);
                blend.AddChild(clips["idle"],0);blend.AddChild(clips["walk"],.55f);blend.AddChild(clips["run"],1.6f);move.motion=blend;
                var sit=machine.AddState("Seated");sit.motion=clips["sit"];var enter=move.AddTransition(sit);enter.hasExitTime=false;enter.duration=.25f;enter.AddCondition(AnimatorConditionMode.Equals,1,"Activity");var leave=sit.AddTransition(move);leave.hasExitTime=false;leave.duration=.25f;leave.AddCondition(AnimatorConditionMode.Equals,0,"Activity");
            }
            var animator=obj.GetComponent<Animator>();animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            clips["idle"].SampleAnimation(obj,0);obj.hideFlags=HideFlags.None;PrefabUtility.SaveAsPrefabAsset(obj,Root+"Prefabs/"+name+".prefab");UnityEngine.Object.DestroyImmediate(obj);
        }
        AssetDatabase.SaveAssets();File.WriteAllText("Reports/SerenityPeaks/Phase5/child-clips.json",JsonConvert.SerializeObject(report,Formatting.Indented));return "Two native child prefabs, eight adapted real clips and two controllers saved.";
    }
    static T Store<T>(T value,string path)where T:UnityEngine.Object{var old=AssetDatabase.LoadAssetAtPath<T>(path);if(old){EditorUtility.CopySerialized(value,old);UnityEngine.Object.DestroyImmediate(value);EditorUtility.SetDirty(old);return old;}AssetDatabase.CreateAsset(value,path);return value;}
}

