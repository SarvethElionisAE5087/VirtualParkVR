using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SerenityPeaks.EditorTools {
public static class Phase6Authoring {
 public const string Root="Assets/SerenityPeaks/Phase6/";
 public static Transform Find(string n)=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t=>t.name==n);
 public static T Get<T>(GameObject g) where T:Component {var c=g.GetComponent<T>();return c?c:g.AddComponent<T>();}
 public static Transform Child(Transform parent,string n){var t=parent.Find(n);if(t)return t;var g=new GameObject(n);g.transform.SetParent(parent,false);return g.transform;}
 public static Transform RootObject {get {Check();return Child(Find("SERENITY PEAKS - Virtual Mountain Park"),"Phase 6 - living park");}}
 public static void Check(){if(Application.isPlaying||SceneManager.GetActiveScene().path!="Assets/VirtualPark_Main.unity")throw new InvalidOperationException("Open the saved VirtualPark_Main scene outside Play Mode.");}
 public static void Folders(){foreach(var n in new[]{"Meshes","Materials","Prefabs","Dialogues","Navigation"})Directory.CreateDirectory(Root+n);AssetDatabase.Refresh();}
 public static T Store<T>(T item,string path) where T:UnityEngine.Object {var old=AssetDatabase.LoadAssetAtPath<T>(path);if(old){EditorUtility.CopySerialized(item,old);if(old is Mesh updated){updated.vertices=updated.vertices;updated.UploadMeshData(false);}UnityEngine.Object.DestroyImmediate(item);EditorUtility.SetDirty(old);return old;}AssetDatabase.CreateAsset(item,path);return item;}
 public static void Set(UnityEngine.Object o,string field,UnityEngine.Object value){var s=new SerializedObject(o);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
 public static void Set(UnityEngine.Object o,string field,float value){var s=new SerializedObject(o);s.FindProperty(field).floatValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
 public static void Set(UnityEngine.Object o,string field,string value){var s=new SerializedObject(o);s.FindProperty(field).stringValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
 public static float Ground(float x,float z){var c=Find("Park_Ground").GetComponent<Collider>();return c.Raycast(new Ray(new Vector3(x,50,z),Vector3.down),out var h,100)?h.point.y:0;}
 public static Vector3 OnGround(Vector3 p,float offset=0){p.y=Ground(p.x,p.z)+offset;return p;}
 public static void Save(){AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());}
 public static Mesh Mesh(string n,List<Vector3> v,List<int> tr,List<Vector2> uv){var m=new Mesh{name=n,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};m.SetVertices(v);m.SetTriangles(tr,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return Store(m,Root+"Meshes/"+n+".asset");}
 public static GameObject Surface(string name,Transform parent,Mesh mesh,Material mat,bool collision=true){var g=Child(parent,name).gameObject;Get<MeshFilter>(g).sharedMesh=mesh;Get<MeshRenderer>(g).sharedMaterial=mat;if(collision)Get<MeshCollider>(g).sharedMesh=mesh;g.isStatic=true;return g;}
 public static Material OldMat(string n)=>AssetDatabase.LoadAssetAtPath<Material>("Assets/SerenityPeaks/Phase2/Materials/Phase2_"+n+".mat");
 public static Texture2D Map(string asset,string kind){var files=Directory.GetFiles(Root+"Environment/"+asset).Where(p=>!p.EndsWith(".meta")&&p.ToLower().Contains("_"+kind.ToLower()+"_")).ToArray();if(files.Length==0)throw new Exception("Map missing: "+asset+" "+kind);return AssetDatabase.LoadAssetAtPath<Texture2D>(files[0].Replace('\\','/'));}
}

public static class SerenityPhase6Landscape {
 [MenuItem("Serenity Peaks/Phase 6/1 - Ground and daylight")]
 public static void GroundAndLight(){
 Phase6Authoring.Check();Phase6Authoring.Folders();
 foreach(var p in Directory.GetFiles(Phase6Authoring.Root+"Environment","*",SearchOption.AllDirectories).Where(p=>p.EndsWith(".png")||p.EndsWith(".jpg"))){var ti=(TextureImporter)AssetImporter.GetAtPath(p.Replace('\\','/'));if(!ti)continue;ti.maxTextureSize=1024;ti.mipmapEnabled=true;ti.anisoLevel=4;ti.isReadable=false;ti.textureCompression=TextureImporterCompression.Compressed;ti.textureType=(p.Contains("nor_gl")||p.Contains("NormalGL"))?TextureImporterType.NormalMap:TextureImporterType.Default;ti.sRGBTexture=p.Contains("diff")||p.Contains("Diffuse")||p.Contains("cutout")||p.Contains("Color");ti.alphaIsTransparency=p.Contains("cutout")||p.Contains("alpha");ti.SaveAndReimport();}
 var ground=Phase6Authoring.Find("Park_Ground");
 // Always derive from the retained Phase 2 mesh, never accumulate flattening or colour edits.
 var original=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/SerenityPeaks/Phase2/Meshes/ValleyTerrain.asset");var m=UnityEngine.Object.Instantiate(original);m.name="LivingValley";
 var v=m.vertices;var bank=new float[v.Length];var links=new List<int>[v.Length];for(int i=0;i<v.Length;i++)links[i]=new List<int>();
 var tris=m.triangles;for(int i=0;i<tris.Length;i+=3)for(int j=0;j<3;j++){links[tris[i+j]].Add(tris[i+(j+1)%3]);links[tris[i+j]].Add(tris[i+(j+2)%3]);}
 foreach(int i in m.GetTriangles(1))bank[i]=1;
 for(int pass=0;pass<7;pass++){var next=(float[])bank.Clone();for(int i=0;i<v.Length;i++)if(links[i].Count>0)next[i]=(bank[i]*2+links[i].Sum(j=>bank[j]))/(links[i].Count+2);bank=next;}
 var colors=new Color[v.Length];
 for(int i=0;i<v.Length;i++){float d=Vector2.Distance(new Vector2(v[i].x,v[i].z),new Vector2(45,-12));float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,14,d));v[i].y=Mathf.Lerp(v[i].y,.86f,blend);colors[i]=new Color(Mathf.SmoothStep(0,1,bank[i]),Mathf.PerlinNoise(v[i].x*.07f+8,v[i].z*.07f+8),Mathf.PerlinNoise(v[i].x*.025f+50,v[i].z*.025f+50),1);}
 m.vertices=v;m.colors=colors;m.subMeshCount=1;m.triangles=tris;m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();m=Phase6Authoring.Store(m,Phase6Authoring.Root+"Meshes/LivingValley.asset");
 var mat=new Material(Shader.Find("SerenityPeaks/MeadowBlend")){name="Living meadow",enableInstancing=true};mat.SetTexture("_BaseMap",Phase6Authoring.Map("grass_ground","diff"));mat.SetTexture("_LeafMap",Phase6Authoring.Map("leafy_grass","diff"));mat.SetTexture("_BankMap",Phase6Authoring.OldMat("Bank").mainTexture);mat.SetTexture("_BumpMap",Phase6Authoring.Map("grass_ground","nor_gl"));mat=Phase6Authoring.Store(mat,Phase6Authoring.Root+"Materials/LivingMeadow.mat");
 ground.GetComponent<MeshFilter>().sharedMesh=m;ground.GetComponent<MeshCollider>().sharedMesh=m;ground.GetComponent<Renderer>().sharedMaterials=new[]{mat};
 if(RenderSettings.sun){RenderSettings.sun.color=new Color(1,.975f,.94f);RenderSettings.sun.intensity=1.15f;RenderSettings.sun.shadowStrength=.8f;}
 RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=160;RenderSettings.fogEndDistance=3300;RenderSettings.fogColor=new Color(.65f,.73f,.79f);
 var lawn="Assets/SerenityPeaks/Phase6/Environment/Grass004/Grass004_1K-JPG_";
 foreach(var suffix in new[]{"Color.jpg","NormalGL.jpg"}){var ti=(TextureImporter)AssetImporter.GetAtPath(lawn+suffix);ti.textureType=suffix.StartsWith("Normal")?TextureImporterType.NormalMap:TextureImporterType.Default;ti.sRGBTexture=suffix.StartsWith("Color");ti.maxTextureSize=1024;ti.anisoLevel=4;ti.mipmapEnabled=true;ti.SaveAndReimport();}
 mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(lawn+"Color.jpg"));mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(lawn+"NormalGL.jpg"));EditorUtility.SetDirty(mat);
 Phase6Authoring.Save();Debug.Log("Phase 6 ground and daylight saved; original mesh/materials retained.");
 }
 static Vector3[] Smooth(Vector3[] points){var result=new List<Vector3>();for(int i=0;i<points.Length-1;i++){var a=points[Mathf.Max(0,i-1)];var b=points[i];var c=points[i+1];var d=points[Mathf.Min(points.Length-1,i+2)];int steps=Mathf.CeilToInt(Vector3.Distance(b,c)/.45f);for(int j=0;j<steps;j++){float t=j/(float)steps;result.Add(.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t));}}result.Add(points.Last());return result.ToArray();}
 public static GameObject Trail(string name,params Vector3[] anchors){
 var pts=Smooth(anchors);var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();
 for(int i=0;i<pts.Length;i++){var tangent=(pts[Mathf.Min(i+1,pts.Length-1)]-pts[Mathf.Max(0,i-1)]).normalized;var side=Vector3.Cross(Vector3.up,tangent);for(int j=0;j<5;j++){var p=pts[i]+side*((j/4f-.5f)*3.2f);p=Phase6Authoring.OnGround(p,.045f);v.Add(p);uv.Add(new Vector2(p.x,p.z)/1.8f);}if(i>0)for(int j=0;j<4;j++){int a=(i-1)*5+j,b=i*5+j;tr.AddRange(new[]{a,b,a+1,a+1,b,b+1});}}
 var m=Phase6Authoring.Mesh(name,v,tr,uv);return Phase6Authoring.Surface(name,Phase6Authoring.Child(Phase6Authoring.RootObject,"Connected routes"),m,Phase6Authoring.OldMat("Gravel"));
 }
 static Vector3 P(float x,float z)=>new Vector3(x,0,z);
 [MenuItem("Serenity Peaks/Phase 6/2 - Connect expanded destinations")]
 public static void Routes(){
 Phase6Authoring.Check();Phase6Authoring.Folders();
 Trail("Fountain approach",P(24,-12),P(31,-14),P(37,-12),P(39.5f,-12));
 Trail("Meadow discovery loop",P(50.5f,-12),P(59,-5),P(61,12),P(55,35),P(41,46),P(22,49),P(12,43),P(11,30),P(2,30),P(2,33.7f));
 Trail("Lake garden link",P(34,8),P(42,12),P(51,19),P(59,23));
 Trail("Woodland loop",P(-25,-23),P(-42,-30),P(-53,-19),P(-55,2),P(-43,22),P(-36,24),P(-35,17),P(-27,13.176f));
 Trail("Playground garden link",P(17,-24),P(25,-21),P(31,-14));
 // River trails extend downstream on their respective banks, joining the old endpoints.
 Trail("East downstream walk",P(-12.78265f,-43.38357f),P(-15,-52),P(-19,-62));
 Trail("West downstream walk",P(-25.0774f,-40.61643f),P(-29,-50),P(-33,-60));
 var plaza=Disk("Fountain plaza",new Vector3(45,0,-12),10.5f,Phase6Authoring.OldMat("Rock"));
 foreach(var t in new[]{new Vector3(-19,0,-62),new Vector3(-33,0,-60),new Vector3(41,0,46),new Vector3(-43,0,22)})Disk("Rest clearing "+t.x+" "+t.z,t,3.1f,Phase6Authoring.OldMat("Gravel"));
 // Extend the existing body and footstep floor registrations, retaining all old references.
 var extras=Phase6Authoring.RootObject.Find("Connected routes").GetComponentsInChildren<Collider>();
 foreach(var b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>().Where(b=>b is ParkPlayerFootsteps||b is ParkFirstPersonBody)){var so=new SerializedObject(b);var a=so.FindProperty("groundSurfaces");var list=Enumerable.Range(0,a.arraySize).Select(i=>a.GetArrayElementAtIndex(i).objectReferenceValue).Where(o=>o).Concat(extras).Distinct().ToArray();a.arraySize=list.Length;for(int i=0;i<list.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=list[i];so.ApplyModifiedPropertiesWithoutUndo();}
 Phase6Authoring.Save();Debug.Log("Seven connected trails, plaza and four rest clearings saved.");
 }
 public static GameObject Disk(string n,Vector3 center,float radius,Material mat){var v=new List<Vector3>();var uv=new List<Vector2>();var tr=new List<int>();int sides=96,rings=12;for(int r=0;r<=rings;r++)for(int i=0;i<=sides;i++){float a=2*Mathf.PI*i/sides;var p=center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius*r/rings;p=Phase6Authoring.OnGround(p,.065f);v.Add(p);uv.Add(new Vector2(p.x,p.z)*.4f);if(r>0&&i>0){int k=r*(sides+1)+i;tr.AddRange(new[]{k,k-sides-2,k-sides-1,k,k-1,k-sides-2});}}return Phase6Authoring.Surface(n,Phase6Authoring.Child(Phase6Authoring.RootObject,"Connected routes"),Phase6Authoring.Mesh(n,v,tr,uv),mat);}
}
}
