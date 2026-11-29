using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Run with the Unity plugin's run_script command. No runtime dependency.
public static class Phase2EditorPolish
{
    const string Root = "Assets/SerenityPeaks/Phase2/";
    static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Phase2_"+name+".mat");
    static Transform Find(string name) => SceneManager.GetActiveScene().GetRootGameObjects()
        .SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name==name);
    static float Ground(float x,float z) {
        var c=Find("Park_Ground").GetComponent<Collider>();
        return c.Raycast(new Ray(new Vector3(x,25,z),Vector3.down),out var hit,50)?hit.point.y:0;
    }
    static void Assign(string material,string source,float tile) {
        string prefix=Root+"ScannedTextures/"+source;
        foreach (var suffix in new[]{"_diff.jpg","_nor_gl.jpg","_metallic_smoothness.png"}) {
            var ti=(TextureImporter)AssetImporter.GetAtPath(prefix+suffix);
            ti.textureType=suffix.Contains("nor_gl")?TextureImporterType.NormalMap:TextureImporterType.Default;
            ti.sRGBTexture=suffix.Contains("diff"); ti.maxTextureSize=1024;
            ti.mipmapEnabled=true; ti.anisoLevel=4; ti.wrapMode=TextureWrapMode.Repeat;
            ti.SaveAndReimport();
        }
        var m=Mat(material);
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_diff.jpg"));
        m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_nor_gl.jpg"));
        m.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_metallic_smoothness.png"));
        m.SetColor("_BaseColor",Color.white); m.SetFloat("_Smoothness",1); m.SetFloat("_BumpScale",.65f);
        m.SetTextureScale("_BaseMap",Vector2.one*tile); m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.enableInstancing=true; EditorUtility.SetDirty(m);
    }
    public static string ApplyMaterials() {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Assign("Timber","wood_planks_grey",1);
        Assign("Rock","rock_boulder_dry",1.5f);
        Assign("SnowRock","rock_boulder_dry",1.5f);
        Mat("SnowRock").SetColor("_BaseColor",new Color(1.3f,1.32f,1.33f));
        Assign("Gravel","gravel_floor_02",1);
        Assign("Bank","gravel_floor_02",1.3f);
        Assign("Meadow","sparse_grass",1.5f);
        Mat("Rock").SetColor("_BaseColor",new Color(.62f,.67f,.70f));
        // Retained gate/bench geometry also receives the textured timber finish.
        var originalWood=AssetDatabase.LoadAssetAtPath<Material>("Assets/SerenityPeaks/Materials/SerenityCedar.mat");
        if(originalWood!=null) foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>()) {
            var a=r.sharedMaterials; bool changed=false;
            for(int i=0;i<a.Length;i++)if(a[i]==originalWood){a[i]=Mat("Timber");changed=true;}
            if(changed)r.sharedMaterials=a;
        }
        foreach(var t in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true))) {
            if(t.name.StartsWith("Misty far range")&&!t.name.Contains("snow crown")) {
                var specs=new[]{new Vector2(-760,920),new Vector2(-430,1120),new Vector2(-25,1180),new Vector2(425,1050),new Vector2(780,680),new Vector2(-940,490)};
                int n=int.Parse(t.name.Substring("Misty far range ".Length))-1;
                t.position=new Vector3(specs[n].x*1.8f,-30,specs[n].y*1.8f);t.localScale=new Vector3(1.6f,.75f,1.6f);
            }
            if(t.name.StartsWith("Alpine ridge")&&!t.name.Contains("snow crown")) {
                // Absolute placement derived from the saved construction layout; repeatable.
                var specs=new[]{new Vector4(-210,160,165,220),new Vector4(-145,280,180,290),new Vector4(15,320,190,330),new Vector4(215,260,200,300),new Vector4(300,70,195,240),new Vector4(270,-165,190,210),new Vector4(125,-320,220,220),new Vector4(-90,-340,230,210),new Vector4(-280,-220,200,250),new Vector4(-320,15,215,260)};
                int n=int.Parse(t.name.Substring("Alpine ridge ".Length))-1;
                t.position=new Vector3(specs[n].x*1.8f,-12,specs[n].y*1.8f);
                t.localScale=new Vector3(1.4f,.85f,1.4f);
            }
        }
        foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"Meshes"})) {
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
            if(!m.name.StartsWith("Alpine")&&!m.name.StartsWith("Misty")&&!m.name.Contains("escarpment")&&!m.name.Contains("shoulder"))continue;
            m.uv=m.vertices.Select(v=>new Vector2(v.x/8,(v.z+v.y*.65f)/8)).ToArray();m.RecalculateTangents();EditorUtility.SetDirty(m);
        }
        var sun=RenderSettings.sun; if(sun!=null) {sun.shadowStrength=.82f;sun.intensity=1.2f;}
        RenderSettings.ambientIntensity=1.1f;
        Mat("Water").SetFloat("_Smoothness",.78f);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        return "Assigned scanned timber, rock, gravel and grass; adjusted ridge composition; scene saved.";
    }
    static GameObject Box(Transform parent,string name,Vector3 pos,Vector3 size,Material mat) {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
        go.transform.SetParent(parent,false); go.transform.localPosition=pos;go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=mat; go.isStatic=true;return go;
    }
    static void Beam(Transform parent,string name,Vector3 a,Vector3 b,float width,Material mat) {
        var go=Box(parent,name,(a+b)*.5f,new Vector3(width,(b-a).magnitude,width),mat);
        go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
    }
    public static string ClearScenery() {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
        var layout=JObject.Parse(File.ReadAllText("Reports/SerenityPeaks/Phase2/layout.json"));
        var routes=((JObject)layout["routes"]).Properties().SelectMany(p=>(JArray)p.Value["points"]).Select(p=>new Vector2((float)p[0],(float)p[1])).ToArray();
        int removed=0;
        var entranceStone=Find("Entrance stone west");
        entranceStone.position=new Vector3(-3,0,-25);
        var stoneRenderer=entranceStone.GetComponent<Renderer>();
        entranceStone.position+=Vector3.up*(Ground(-3,-25)-stoneRenderer.bounds.min.y-.03f);
        foreach(var name in new[]{"Pine tree trunks","Pine crowns","Fern and berry shrubs","Meadow boulders and trail stones"}) {
            var filter=Find(name).GetComponent<MeshFilter>();var m=filter.sharedMesh;var v=m.vertices;var tris=m.triangles;
            var ids=Enumerable.Range(0,v.Length).ToArray();
            Func<int,int> root=null;root=i=>{while(ids[i]!=i){ids[i]=ids[ids[i]];i=ids[i];}return i;};
            for(int i=0;i<tris.Length;i+=3){ids[root(tris[i+1])]=root(tris[i]);ids[root(tris[i+2])]=root(tris[i]);}
            var bounds=new Dictionary<int,Bounds>();
            for(int i=0;i<v.Length;i++){int r=root(i);var w=filter.transform.TransformPoint(v[i]);if(bounds.TryGetValue(r,out var b)){b.Encapsulate(w);bounds[r]=b;}else bounds[r]=new Bounds(w,Vector3.zero);}
            var reject=new HashSet<int>();
            foreach(var kv in bounds) {
                var b=kv.Value;var c=b.center;
                bool playground=b.max.x>8&&b.min.x<25.5f&&b.max.z> -36&&b.min.z< -20;
                bool approach=c.x>14.5f&&c.x<19.5f&&c.z> -23&&c.z< -11;
                bool pathShrub=name.Contains("shrubs")&&routes.Any(p=>Vector2.Distance(p,new Vector2(c.x,c.z))<3.2f);
                if(playground||approach||pathShrub)reject.Add(kv.Key);
            }
            var keep=new List<int>();for(int i=0;i<tris.Length;i+=3)if(!reject.Contains(root(tris[i]))) {keep.Add(tris[i]);keep.Add(tris[i+1]);keep.Add(tris[i+2]);}
            removed+=(tris.Length-keep.Count)/3;m.triangles=keep.ToArray();m.RecalculateBounds();EditorUtility.SetDirty(m);
            var collider=filter.GetComponent<MeshCollider>();if(collider!=null){collider.sharedMesh=null;collider.sharedMesh=m;}
        }
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return "Cleared "+removed+" conflicting scenery triangles from generated meshes; original source assets retained.";
    }
    public static string Playground() {
        const string name="Phase 2 - playground equipment (interim procedural)";
        if(GameObject.Find(name)!=null)return "Playground already exists; preserved without duplication.";
        var parent=new GameObject(name).transform; parent.SetParent(Find("SERENITY PEAKS - Virtual Mountain Park"),false);
        parent.position=new Vector3(17,.04f,-29);
        var wood=Mat("Timber"); var gravel=Mat("Gravel");
        var metal=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Phase2_PlaygroundMetal"};
        metal.SetColor("_BaseColor",new Color(.28f,.31f,.32f));metal.SetFloat("_Metallic",.75f);metal.SetFloat("_Smoothness",.48f);
        AssetDatabase.CreateAsset(metal,Root+"Materials/Phase2_PlaygroundMetal.mat");
        Box(parent,"Compacted playground surface",new Vector3(0,.06f,0),new Vector3(14,.16f,11),gravel);
        // Swing clearance: seats are scenery; no physics or animation in this phase.
        foreach(float x in new[]{-5f,-1f}) {
            Beam(parent,"Swing A-frame",new Vector3(x,.14f,-1.5f),new Vector3(x,2.9f,0),.18f,wood);
            Beam(parent,"Swing A-frame",new Vector3(x,.14f,1.5f),new Vector3(x,2.9f,0),.18f,wood);
            Beam(parent,"Swing brace",new Vector3(x,1,-1),new Vector3(x,1,1),.12f,wood);
        }
        Beam(parent,"Swing crossbeam",new Vector3(-5.3f,2.9f,0),new Vector3(-.7f,2.9f,0),.22f,wood);
        foreach(float x in new[]{-4f,-2f}) {
            Box(parent,"Swing seat",new Vector3(x,.58f,0),new Vector3(.65f,.075f,.36f),wood);
            foreach(float dx in new[]{-.26f,.26f})Beam(parent,"Swing suspension",new Vector3(x+dx,.62f,0),new Vector3(x+dx,2.8f,0),.025f,metal);
        }
        // Small slide platform; equipment is separated from the swing sweep by >3m.
        foreach(float x in new[]{3.2f,4.6f})foreach(float z in new[]{-.7f,.7f})
            Box(parent,"Slide support post",new Vector3(x,1.12f,z),new Vector3(.16f,2,.16f),wood);
        Box(parent,"Slide platform",new Vector3(3.9f,1.6f,0),new Vector3(1.6f,.16f,1.6f),wood);
        foreach(float x in new[]{3.1f,4.7f}) {
            Beam(parent,"Platform handrail",new Vector3(x,2.3f,-.8f),new Vector3(x,2.3f,.8f),.10f,wood);
            Beam(parent,"Slide side rail",new Vector3(x==3.1f?3.42f:4.38f,1.82f,.85f),new Vector3(x==3.1f?3.42f:4.38f,.42f,3.8f),.11f,metal);
        }
        var chute=Box(parent,"Slide chute",new Vector3(3.9f,.92f,2.3f),new Vector3(.9f,.08f,3.32f),metal);
        chute.transform.localRotation=Quaternion.Euler(25.4f,0,0);
        for(int i=0;i<5;i++)Box(parent,"Access stair",new Vector3(3.9f,.29f+i*.29f,-2.5f+i*.34f),new Vector3(1.2f,.27f,.42f),wood);
        // Wide, gently sloped link overlaps the existing garden trail and surface.
        var verts=new Vector3[42];var uvs=new Vector2[42];var tris=new int[120];
        for(int i=0;i<=20;i++) {
            float z=Mathf.Lerp(-11.5f,-24,i/20f);
            for(int j=0;j<2;j++){float x=17+(j==0?-1.3f:1.3f);float h=Mathf.Lerp(Ground(x,z)+.055f,.2f,Mathf.Clamp01((-z-20)/4));verts[i*2+j]=new Vector3(x,h,z);uvs[i*2+j]=new Vector2(x,z)/1.8f;}
            if(i<20){int b=i*2,k=i*6;tris[k]=b;tris[k+1]=b+1;tris[k+2]=b+2;tris[k+3]=b+1;tris[k+4]=b+3;tris[k+5]=b+2;}
        }
        var mesh=new Mesh{name="Playground approach"};mesh.vertices=verts;mesh.uv=uvs;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,Root+"Meshes/PlaygroundApproach.asset");
        var route=new GameObject("Phase 2 - playground approach");route.transform.SetParent(parent.parent,false);
        route.AddComponent<MeshFilter>().sharedMesh=mesh;route.AddComponent<MeshRenderer>().sharedMaterial=gravel;route.AddComponent<MeshCollider>().sharedMesh=mesh;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        return "Constructed playground scenery with swing, slide, collision and connected 2.6m path. Interim models; no animated play.";
    }
}
