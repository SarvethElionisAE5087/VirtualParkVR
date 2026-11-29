using System;using System.IO;using System.Linq;using UnityEditor;using UnityEditor.Animations;using UnityEngine;
namespace SerenityPeaks.EditorTools {
 public static class SerenityPhase6Wildlife {
  [MenuItem("Serenity Peaks/Phase 6/5 - Butterfly gardens")]
  public static void Run(){
   Phase6Authoring.Check();string root=Phase6Authoring.Root,path=root+"Wildlife/Butterfly.fbx";
   var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;importer.importAnimation=true;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
   var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
   var controllerPath=root+"Wildlife/Butterfly.controller";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);if(!controller){controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);foreach(var stateName in new[]{"Flight","Rest"}){var source=clips.First(c=>c.name.Contains(stateName=="Flight"?"Flying":"Sitting1"));var clip=UnityEngine.Object.Instantiate(source);clip.name=stateName;var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);clip=Phase6Authoring.Store(clip,root+"Wildlife/"+stateName+".anim");var state=controller.layers[0].stateMachine.AddState(stateName);state.motion=clip;}}
   var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Photographic butterfly wings",enableInstancing=true};material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Wildlife/butterfly-skin.png"));material.SetFloat("_Cull",0);material.SetFloat("_Smoothness",.15f);material.SetFloat("_AlphaClip",1);material.SetFloat("_Cutoff",.3f);material.EnableKeyword("_ALPHATEST_ON");material.SetOverrideTag("RenderType","TransparentCutout");material.renderQueue=2450;material=Phase6Authoring.Store(material,root+"Materials/Butterfly.mat");
   var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);var parent=Phase6Authoring.Child(Phase6Authoring.RootObject,"Butterfly gardens");if(parent.childCount>0){foreach(var b in parent.GetComponentsInChildren<ParkButterfly>()){var visual=b.transform.Find("Butterfly visual");if(visual)visual.localScale=Vector3.one*1.2f;}Phase6Authoring.Save();return;}
   var journal=UnityEngine.Object.FindAnyObjectByType<ParkActivityJournal>();
   var flowerPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(root+"Prefabs/flower_heliophila_0.prefab");
   for(int site=0;site<2;site++){
    var garden=Phase6Authoring.Child(parent,"Habitat "+site);var center=site==0?new Vector3(51,0,32):new Vector3(39,0,-23);var heads=new Transform[4];
    for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f;var p=center+new Vector3(Mathf.Cos(a)*1.25f,0,Mathf.Sin(a)*1.25f);var flower=(GameObject)PrefabUtility.InstantiatePrefab(flowerPrefab);flower.transform.SetParent(garden,false);flower.transform.position=Phase6Authoring.OnGround(p);flower.transform.localScale=Vector3.one*1.3f;var head=Phase6Authoring.Child(flower.transform,"Flower head");head.localPosition=new Vector3(0,flower.GetComponent<MeshFilter>().sharedMesh.bounds.max.y+.06f,0);heads[i]=head;}
    for(int i=0;i<2;i++){var g=new GameObject("Butterfly "+(site*2+i+1));g.transform.SetParent(garden,false);g.transform.position=heads[i].position;var visual=UnityEngine.Object.Instantiate(model,g.transform);visual.name="Butterfly visual";visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;visual.transform.localScale=Vector3.one*1.2f;var animator=Phase6Authoring.Get<Animator>(visual);animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;foreach(var r in visual.GetComponentsInChildren<Renderer>()){r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
     var b=g.AddComponent<ParkButterfly>();Phase6Authoring.Set(b,"viewer",Camera.main.transform);Phase6Authoring.Set(b,"animator",animator);Phase6Authoring.Set(b,"journal",journal);var so=new SerializedObject(b);var arr=so.FindProperty("flowers");arr.arraySize=heads.Length;for(int j=0;j<heads.Length;j++)arr.GetArrayElementAtIndex(j).objectReferenceValue=heads[j];so.ApplyModifiedPropertiesWithoutUndo();
    }
   }
   Phase6Authoring.Save();Debug.Log("Four native-animated butterflies and two planted habitats saved.");
  }
 }
}
