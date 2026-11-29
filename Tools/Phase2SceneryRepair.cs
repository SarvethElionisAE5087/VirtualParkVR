using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Reuses intact original meshes from a preview scene; never saves or activates that scene.
public static class Phase2SceneryRepair
{
    public static string Main() {
        var scene=SceneManager.GetActiveScene();
        var transforms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        var terrain=transforms.First(t=>t.name=="Park_Ground").GetComponent<Collider>();
        Func<float,float,float> ground=(x,z)=>terrain.Raycast(new Ray(new Vector3(x,25,z),Vector3.down),out var h,50)?h.point.y:0;
        var layout=JObject.Parse(File.ReadAllText("Reports/SerenityPeaks/Phase2/layout.json"));
        var routes=((JObject)layout["routes"]).Properties().SelectMany(p=>(JArray)p.Value["points"]).Select(p=>new Vector2((float)p[0],(float)p[1])).ToArray();
        var river=((JArray)layout["riverCenter"]).Select(p=>new Vector2((float)p[0],(float)p[1])).ToArray();
        var widths=((JArray)layout["riverWidths"]).Select(w=>(float)w).ToArray();
        var preview=EditorSceneManager.OpenPreviewScene("Assets/a.unity");int repaired=0;
        try {
            var sources=preview.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshFilter>(true)).ToArray();
            foreach(var t in transforms.Where(t=>t.name=="Meadow boulders and trail stones"||t.name=="Fern and berry shrubs"||t.name.StartsWith("Wildflower patch"))) {
                var filter=t.GetComponent<MeshFilter>();bool flower=t.name.StartsWith("Wildflower");
                // Names repeat for flower patches, so match their original mesh name and original centre.
                var source=flower?sources.Where(f=>f.name==t.name).OrderBy(f=>Vector3.Distance(f.sharedMesh.bounds.center,filter.sharedMesh.bounds.center)).First():sources.First(f=>f.name==t.name);
                var mesh=UnityEngine.Object.Instantiate(source.sharedMesh);var vertices=mesh.vertices;var triangles=mesh.triangles;
                int[] parent=Enumerable.Range(0,vertices.Length).ToArray();
                Func<int,int> root=null;root=i=>{while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;};
                for(int i=0;i<triangles.Length;i+=3){parent[root(triangles[i+1])]=root(triangles[i]);parent[root(triangles[i+2])]=root(triangles[i]);}
                var welded=new Dictionary<Vector3Int,int>();
                for(int i=0;i<vertices.Length;i++){
                    var key=Vector3Int.RoundToInt(vertices[i]*10000);if(welded.TryGetValue(key,out var j))parent[root(i)]=root(j);else welded[key]=i;
                }
                var groups=Enumerable.Range(0,vertices.Length).GroupBy(root).ToArray();var remove=new HashSet<int>();
                foreach(var group in groups) {
                    var b=new Bounds(vertices[group.First()],Vector3.zero);foreach(int i in group)b.Encapsulate(vertices[i]);var c=b.center;
                    // Relocate the existing flowers that used to occupy the newly carved river.
                    var delta=flower&&c.x< -12&&c.z<0?new Vector3(-10,0,-4):Vector3.zero;c+=delta;
                    var p=new Vector2(c.x,c.z);int nearest=Enumerable.Range(0,river.Length).OrderBy(i=>(river[i]-p).sqrMagnitude).First();
                    float radius=Mathf.Max(b.extents.x,b.extents.z);
                    bool unsafeWater=Vector2.Distance(p,river[nearest])<widths[nearest]*.5f+1.2f+radius;
                    bool unsafePath=routes.Any(r=>Vector2.Distance(p,r)<1.7f+radius);
                    bool play=c.x>8&&c.x<25.5f&&c.z> -36&&c.z< -20;
                    bool approach=c.x>14.5f&&c.x<19.5f&&c.z> -23&&c.z< -11;
                    bool lake=Mathf.Pow((c.x-24)/10,2)+Mathf.Pow((c.z-18)/8,2)<1;
                    if(unsafeWater||unsafePath||play||approach||lake){remove.Add(group.Key);continue;}
                    float height=ground(c.x,c.z);
                    foreach(int i in group)vertices[i]+=delta+Vector3.up*height;
                }
                var kept=new List<int>();for(int i=0;i<triangles.Length;i+=3)if(!remove.Contains(root(triangles[i]))) {kept.Add(triangles[i]);kept.Add(triangles[i+1]);kept.Add(triangles[i+2]);}
                mesh.vertices=vertices;mesh.triangles=kept.ToArray();mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
                string path="Assets/SerenityPeaks/Phase2/Meshes/WholeScenery_"+GlobalObjectId.GetGlobalObjectIdSlow(filter).targetObjectId+".asset";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing!=null){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);
                filter.sharedMesh=mesh;var collider=filter.GetComponent<MeshCollider>();if(collider!=null)collider.sharedMesh=mesh;repaired++;
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }finally{EditorSceneManager.ClosePreviewScene(preview);}
        return "Re-grounded and cleared "+repaired+" existing scenery meshes as whole connected pieces; originals preserved.";
    }
}
