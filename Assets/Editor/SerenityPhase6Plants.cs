using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEngine.Rendering;
namespace SerenityPeaks.EditorTools {
public static class SerenityPhase6Plants {
 static string R=>Phase6Authoring.Root;
 public static Material Material(string asset,string part=""){
 string path=R+"Materials/"+asset+part+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing)return existing;
 var dir=R+"Environment/"+asset+"/";string prefix=asset+(part.Length>0&&part!="trunk"?"_"+part:"");
 string file=Directory.GetFiles(dir).FirstOrDefault(f=>Path.GetFileName(f).StartsWith(prefix+"_diff_")&&!f.EndsWith(".meta"));if(file==null)throw new Exception("Diffuse missing: "+prefix);
 string packed=dir+prefix+"_cutout.png";if(File.Exists(packed))file=packed;
 var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=asset+part,enableInstancing=true};mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(file.Replace('\\','/')));mat.SetFloat("_Smoothness",.18f);mat.SetFloat("_Cull",0);
 string normal=Directory.GetFiles(dir).FirstOrDefault(f=>Path.GetFileName(f).StartsWith(prefix+"_nor_gl_")&&!f.EndsWith(".meta"));if(normal!=null){mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal.Replace('\\','/')));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.45f);}
 bool cut=part!="branch"&&part!="trunk"&&part!="bark";if(cut){mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cutoff",.38f);mat.EnableKeyword("_ALPHATEST_ON");mat.SetOverrideTag("RenderType","TransparentCutout");mat.renderQueue=2450;}
 AssetDatabase.CreateAsset(mat,path);return mat;
 }
 public static Mesh Bake(MeshFilter mf,string name){var m=UnityEngine.Object.Instantiate(mf.sharedMesh);m.name=name;var v=m.vertices;var matrix=mf.transform.localToWorldMatrix;for(int i=0;i<v.Length;i++)v[i]=matrix.MultiplyPoint3x4(v[i]);var min=v.Aggregate(Vector3.positiveInfinity,Vector3.Min);var max=v.Aggregate(Vector3.negativeInfinity,Vector3.Max);var offset=name.StartsWith("TreeLOD")||name.StartsWith("FirLOD")?Vector3.zero:new Vector3((min.x+max.x)/2,min.y,(min.z+max.z)/2);for(int i=0;i<v.Length;i++)v[i]-=offset;m.vertices=v;m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return Phase6Authoring.Store(m,R+"Meshes/"+name+".asset");}
 [MenuItem("Serenity Peaks/Phase 6/3a - Prepare vegetation")]
 public static void Prepare(){
 Phase6Authoring.Check();Phase6Authoring.Folders();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
 foreach(var asset in new[]{"fern_02","grass_medium_01","shrub_01","dandelion_01","flower_heliophila"}){
 var source=AssetDatabase.LoadAssetAtPath<GameObject>(R+"Environment/"+asset+"/"+asset+".fbx");var filters=source.GetComponentsInChildren<MeshFilter>(true);
 var chosen=filters.Where(f=>asset=="dandelion_01"?f.name.EndsWith("_LOD2"):asset=="flower_heliophila"?f.name.EndsWith("_LOD3")&&f.name.Contains("small"):asset=="grass_medium_01"?!f.name.Contains("tiny")&&f.name.EndsWith("_LOD0"):!f.name.Contains("LOD")||f.name.EndsWith("_LOD0")).OrderBy(f=>f.sharedMesh.vertexCount).Take(asset=="grass_medium_01"?4:3).ToArray();
 int i=0;foreach(var f in chosen){var g=new GameObject(asset+"_"+i);var mesh=Bake(f,g.name);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=Material(asset);PrefabUtility.SaveAsPrefabAsset(g,R+"Prefabs/"+g.name+".prefab");UnityEngine.Object.DestroyImmediate(g);i++;}
 }
 var tree=new GameObject("Broadleaf tree");var lods=new List<LOD>();
 for(int i=0;i<3;i++){
 var source=AssetDatabase.LoadAssetAtPath<GameObject>(R+"Environment/OptimizedTree/TreeLOD"+i+".obj");var child=new GameObject("LOD "+i);child.transform.SetParent(tree.transform,false);var renders=new List<Renderer>();
 foreach(var mf in source.GetComponentsInChildren<MeshFilter>()){
 var g=new GameObject(mf.name);g.transform.SetParent(child.transform,false);g.AddComponent<MeshFilter>().sharedMesh=Bake(mf,"TreeLOD"+i+"_"+mf.name);var mr=g.AddComponent<MeshRenderer>();
 mr.sharedMaterial=Material("tree_small_02",mf.name=="part0"?"branch":mf.name=="part1"?"leaves":"trunk");renders.Add(mr);}
 lods.Add(new LOD(i==0?.16f:i==1?.07f:.015f,renders.ToArray()));}
 tree.AddComponent<LODGroup>().SetLODs(lods.ToArray());tree.GetComponent<LODGroup>().RecalculateBounds();var capsule=tree.AddComponent<CapsuleCollider>();capsule.radius=.15f;capsule.height=2.5f;capsule.center=new Vector3(0,1.25f,0);PrefabUtility.SaveAsPrefabAsset(tree,R+"Prefabs/BroadleafTree.prefab");UnityEngine.Object.DestroyImmediate(tree);
 Phase6Authoring.Save();
 }
 static List<Vector3> routePoints;
 static Collider[] obstacles;
 static bool Clear(Vector3 p,float radius){if(p.x>8&&p.x<26&&p.z>-36&&p.z<-20)return false;if(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(45,-12))<11.5f)return false;if(((p.x-24)/11)*((p.x-24)/11)+((p.z-18)/9)*((p.z-18)/9)<1)return false;if(routePoints.Any(a=>Vector3.ProjectOnPlane(a-p,Vector3.up).sqrMagnitude<radius*radius))return false;if(Phase6Authoring.Ground(p.x,p.z)<-.1f)return false;return !obstacles.Any(c=>c&&c.enabled&&c.bounds.SqrDistance(p+Vector3.up*.5f)<radius*radius*.3f);}
 static float Rand(System.Random r,float a,float b)=>Mathf.Lerp(a,b,(float)r.NextDouble());
 [MenuItem("Serenity Peaks/Phase 6/3b - Plant connected zones")]
 public static void Plant(){
 Phase6Authoring.Check();var root=Phase6Authoring.Child(Phase6Authoring.RootObject,"Living vegetation");
 // Refuse to duplicate authored placements. Rebuild only by deliberately removing this generated root.
 if(root.Find("Planting configuration version 3")){Debug.Log("Existing Phase 6 planting retained.");return;}
 routePoints=UnityEngine.Object.FindObjectsByType<MeshFilter>().Where(m=>m.GetComponent<Collider>()&&(m.name.Contains("Trail")||m.transform.parent?.name=="Connected routes")).SelectMany(m=>m.sharedMesh.vertices.Where((v,i)=>i%3==0).Select(v=>m.transform.TransformPoint(v))).ToList();
 obstacles=UnityEngine.Object.FindObjectsByType<Collider>().Where(c=>!c.name.Contains("Ground")&&!c.name.Contains("Trail")&&c.transform.parent?.name!="Connected routes"&&c.bounds.size.y>.4f&&c.bounds.size.x<15&&c.bounds.size.z<15).ToArray();
 var random=new System.Random(619);var tree=AssetDatabase.LoadAssetAtPath<GameObject>(R+"Prefabs/BroadleafTree.prefab");var treePositions=new List<Vector3>();
 var zones=new[]{new Vector3(-44,0,-11),new Vector3(-45,0,20),new Vector3(48,0,34),new Vector3(54,0,8),new Vector3(22,0,43),new Vector3(4,0,-12)};if(root.GetComponentsInChildren<Transform>().Any(t=>t.name.StartsWith("Broadleaf ")))zones=Array.Empty<Vector3>();
 int index=0;foreach(var zone in zones){int target=zone.x==4?5:9;for(int tries=0,placed=0;tries<150&&placed<target;tries++){var p=zone+new Vector3(Rand(random,-13,13),0,Rand(random,-14,14));if(!Clear(p,3.3f)||treePositions.Any(t=>Vector3.Distance(t,p)<4.8f))continue;p=Phase6Authoring.OnGround(p,-.04f);var g=(GameObject)PrefabUtility.InstantiatePrefab(tree);g.name="Broadleaf "+(++index);g.transform.SetParent(root,false);g.transform.SetPositionAndRotation(p,Quaternion.Euler(0,Rand(random,0,360),0));g.transform.localScale=Vector3.one*Rand(random,1.8f,2.8f);treePositions.Add(p);placed++;}}
 // Dense small vegetation is combined into spatial patches, not one GameObject per blade.
 var gardens=new[]{new Vector3(5,0,-24),new Vector3(-4,0,-27),new Vector3(39,0,-22),new Vector3(53,0,-19),new Vector3(52,0,-3),new Vector3(37,0,-5),new Vector3(49,0,31),new Vector3(36,0,48),new Vector3(-48,0,16),new Vector3(-39,0,-23),new Vector3(26,0,-31)};
 int patch=0;foreach(var garden in gardens)foreach(var asset in new[]{"grass_medium_01","dandelion_01","flower_heliophila","fern_02","shrub_01"}){
 var prefabs=Directory.GetFiles(R+"Prefabs",asset+"_*.prefab").Where(p=>asset!="flower_heliophila"||p.EndsWith("_0.prefab")).Select(p=>AssetDatabase.LoadAssetAtPath<GameObject>(p.Replace('\\','/'))).ToArray();var combines=new List<CombineInstance>();int count=asset=="grass_medium_01"?70:asset=="shrub_01"?8:asset=="fern_02"?9:asset=="flower_heliophila"?9:22;
 for(int j=0;j<count*3&&combines.Count<count;j++){var p=garden+new Vector3(Rand(random,-4,4),0,Rand(random,-3,3));if(!Clear(p,asset=="shrub_01"?2.5f:1.9f))continue;p=Phase6Authoring.OnGround(p,-.01f);var prefab=prefabs[random.Next(prefabs.Length)];float s=asset=="shrub_01"?Rand(random,3.5f,5f):asset=="grass_medium_01"?Rand(random,1.7f,3.5f):Rand(random,.8f,1.5f);combines.Add(new CombineInstance{mesh=prefab.GetComponent<MeshFilter>().sharedMesh,transform=Matrix4x4.TRS(p,Quaternion.Euler(0,Rand(random,0,360),0),Vector3.one*s)});}
 if(combines.Count==0)continue;var m=new Mesh{indexFormat=IndexFormat.UInt32,name="Plant patch "+patch};m.CombineMeshes(combines.ToArray(),true,true);m.RecalculateBounds();m=Phase6Authoring.Store(m,R+"Meshes/PlantPatch"+patch+".asset");var old=root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.StartsWith("Plant patch "+patch+" - "));if(old)old.name="Plant patch "+patch+" - "+asset;var g=Phase6Authoring.Surface("Plant patch "+patch+" - "+asset,root,m,Material(asset),false);g.SetActive(true);var renderer=g.GetComponent<MeshRenderer>();renderer.shadowCastingMode=asset=="shrub_01"?ShadowCastingMode.On:ShadowCastingMode.Off;var lod=Phase6Authoring.Get<LODGroup>(g);lod.SetLODs(new[]{new LOD(.045f,new[]{renderer})});lod.RecalculateBounds();patch++;
 }
 foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Plant patch ")))if(int.Parse(t.name.Split(' ')[2])>=patch)t.gameObject.SetActive(false);
 Phase6Authoring.Child(root,"Planting configuration version 3");Phase6Authoring.Save();Debug.Log("Planted "+index+" trees and "+patch+" combined vegetation patches.");
 }
}
}
