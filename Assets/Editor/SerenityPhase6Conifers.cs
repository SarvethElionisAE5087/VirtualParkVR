using System;using System.Linq;using System.Collections.Generic;using UnityEditor;using UnityEngine;
namespace SerenityPeaks.EditorTools {
/// <summary>Lightweight authored branch cards using the licensed fir atlas; retains the original scenery.</summary>
public static class SerenityPhase6Conifers {
 static float Random(System.Random r,float a,float b)=>Mathf.Lerp(a,b,(float)r.NextDouble());
 static Mesh Crown(int variant,int lod){var rand=new System.Random(718+variant);var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();int levels=lod==0?15:9;
 for(int k=0;k<levels;k++){float t=k/(float)levels,y=1.2f+t*6.8f;float spread=(1-t)*2.15f+.15f;int arms=lod==0?7:5;
 for(int j=0;j<arms;j++){float angle=j*Mathf.PI*2/arms+k*2.39996f+Random(rand,-.22f,.22f);var outward=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));var sideways=Vector3.Cross(Vector3.up,outward);int sections=lod==0?5:3;
 for(int n=0;n<sections;n++){float f=.25f+n/(float)sections*.68f;var stem=new Vector3(.1f*Mathf.Sin(y*.5f),y,0)+outward*spread*f+Vector3.up*(n*.045f);float length=spread*.5f;float width=length*.72f;float lean=Random(rand,-.15f,.35f);var end=stem+outward*length+Vector3.up*lean;var side=sideways*width;int id=v.Count;v.AddRange(new[]{stem-side*.2f,stem+side*.2f,end+side,end-side});uv.AddRange(new[]{new Vector2(.25f,.24f),new Vector2(.61f,.24f),new Vector2(.61f,.73f),new Vector2(.25f,.73f)});tri.AddRange(new[]{id,id+2,id+1,id,id+3,id+2});
 // A second inclined card gives the branch volume from eye-level views.
 if(lod==0){var raised=sideways*width*.65f+Vector3.up*width*.55f;id=v.Count;v.AddRange(new[]{stem-raised*.18f,stem+raised*.18f,end+raised,end-raised});uv.AddRange(new[]{new Vector2(.25f,.24f),new Vector2(.61f,.24f),new Vector2(.61f,.73f),new Vector2(.25f,.73f)});tri.AddRange(new[]{id,id+2,id+1,id,id+3,id+2});}
 }}}
 return Phase6Authoring.Mesh("Fir branch crown "+variant+" LOD"+lod,v,tri,uv);
 }
 [MenuItem("Serenity Peaks/Phase 6/3c - Detailed conifers")]
 public static void Run(){
 Phase6Authoring.Check();var bark=SerenityPhase6Plants.Material("fir_tree_01","bark");var needles=SerenityPhase6Plants.Material("fir_tree_01","twig");var prefabs=new List<GameObject>();
 for(int variant=0;variant<3;variant++){var g=new GameObject("Detailed fir "+variant);var trunk=SerenityPhase6Fountain.Lathe("Fir trunk "+variant,new Vector2(.22f,0),new Vector2(.16f,1.5f),new Vector2(.11f,4),new Vector2(.06f,6),new Vector2(.01f,8.2f));var trunkObject=Phase6Authoring.Surface("Trunk",g.transform,trunk,bark,false);var capsule=g.AddComponent<CapsuleCollider>();capsule.radius=.22f;capsule.height=7;capsule.center=new Vector3(0,3.5f,0);var lods=new List<LOD>();for(int lod=0;lod<2;lod++){var crown=Phase6Authoring.Surface("Needles LOD "+lod,g.transform,Crown(variant,lod),needles,false);lods.Add(new LOD(lod==0?.12f:.018f,new Renderer[]{crown.GetComponent<Renderer>(),trunkObject.GetComponent<Renderer>()}));}var group=g.AddComponent<LODGroup>();group.SetLODs(lods.ToArray());group.RecalculateBounds();var p=PrefabUtility.SaveAsPrefabAsset(g,Phase6Authoring.Root+"Prefabs/DetailedFir"+variant+".prefab");prefabs.Add(p);UnityEngine.Object.DestroyImmediate(g);}
 var forest=Phase6Authoring.Child(Phase6Authoring.RootObject,"Detailed conifers");if(forest.childCount>0)return;
 var routePoints=UnityEngine.Object.FindObjectsByType<MeshFilter>().Where(m=>m.GetComponent<Collider>()&&(m.name.Contains("Trail")||m.transform.parent?.name=="Connected routes")).SelectMany(m=>m.sharedMesh.vertices.Where((v,i)=>i%5==0).Select(v=>m.transform.TransformPoint(v))).ToArray();var positions=new List<Vector3>();var random=new System.Random(643);int count=0;
 for(int attempt=0;attempt<1600&&count<68;attempt++){float x=Random(random,-68,70),z=Random(random,-63,65);var p=new Vector3(x,0,z);if(x>6&&x<28&&z>-38&&z<-17)continue;if(((x-24)/12)*((x-24)/12)+((z-18)/10)*((z-18)/10)<1)continue;if(Vector2.Distance(new Vector2(x,z),new Vector2(45,-12))<13)continue;if(Mathf.Abs(x)<8&&z<35&&z>-32)continue;if(routePoints.Any(t=>Vector3.ProjectOnPlane(t-p,Vector3.up).sqrMagnitude<15)||positions.Any(t=>Vector3.Distance(t,p)<5.8f))continue;float y=Phase6Authoring.Ground(x,z);if(y<0)continue;
 p.y=y-.04f;positions.Add(p);var tree=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[count%3]);tree.name="Fir "+(++count);tree.transform.SetParent(forest,false);tree.transform.SetPositionAndRotation(p,Quaternion.Euler(0,Random(random,0,360),0));tree.transform.localScale=new Vector3(Random(random,.85f,1.18f),Random(random,.85f,1.5f),Random(random,.85f,1.18f));}
 // Retain old cone geometry and its references inactive for rollback; only the new conifers render.
 foreach(string name in new[]{"Pine tree trunks","Pine crowns"}){var old=Phase6Authoring.Find(name);if(old)old.gameObject.SetActive(false);}
 Phase6Authoring.Save();Debug.Log("Saved "+count+" photo-textured conifers with two LODs; original cones retained inactive.");
 }
}
}
