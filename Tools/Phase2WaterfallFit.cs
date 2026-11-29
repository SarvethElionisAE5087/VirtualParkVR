using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Phase2WaterfallFit
{
    public static string Main() {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
        var cliff=GameObject.Find("Waterfall escarpment");var fall=GameObject.Find("Waterfall - animated mountain cascade");
        var filter=cliff.GetComponent<MeshFilter>();var collider=cliff.GetComponent<MeshCollider>();bool temporary=collider==null;
        if(temporary){collider=cliff.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;}
        Physics.SyncTransforms();
        var rock=filter.sharedMesh.vertices.Select(v=>cliff.transform.TransformPoint(v)).ToArray();
        const int rows=129,columns=17;
        var vertices=new Vector3[rows*columns];var uv=new Vector2[vertices.Length];var tris=new int[(rows-1)*(columns-1)*6];int misses=0;
        try {
            for(int col=0;col<columns;col++) {
                float x=-29+Mathf.Lerp(-1.35f,1.35f,col/(float)(columns-1));
                float top=rock.Where(v=>Mathf.Abs(v.x-x)<.5f).Max(v=>v.y)-.65f;
                float lastZ=23.2f;
                for(int row=0;row<rows;row++) {
                    float y=Mathf.Lerp(-.62f,top,row/(float)(rows-1));
                    if(collider.Raycast(new Ray(new Vector3(x,y,18),Vector3.forward),out var hit,30))lastZ=hit.point.z-.18f;
                    else misses++;
                    int i=row*columns+col;vertices[i]=fall.transform.InverseTransformPoint(new Vector3(x,y,lastZ));uv[i]=new Vector2(col/(float)(columns-1),(y+.62f)/2);
                }
            }
            for(int row=0;row<rows-1;row++)for(int col=0;col<columns-1;col++){
                int v=row*columns+col,i=(row*(columns-1)+col)*6;tris[i]=v;tris[i+1]=v+columns;tris[i+2]=v+1;tris[i+3]=v+1;tris[i+4]=v+columns;tris[i+5]=v+columns+1;
            }
            if(misses>9)throw new InvalidOperationException("Waterfall surface fit missed "+misses+" samples.");
            var path="Assets/SerenityPeaks/Phase2/Meshes/DrapedWaterfall.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh==null){mesh=new Mesh{name="DrapedWaterfall"};AssetDatabase.CreateAsset(mesh,path);}
            mesh.Clear();mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            fall.GetComponent<MeshFilter>().sharedMesh=mesh;EditorUtility.SetDirty(mesh);
            var material=fall.GetComponent<Renderer>().sharedMaterial;
            var water=AssetDatabase.LoadAssetAtPath<Material>("Assets/SerenityPeaks/Phase2/Materials/Phase2_Water.mat");
            material.SetTexture("_BumpMap",water.GetTexture("_BumpMap"));material.EnableKeyword("_NORMALMAP");
            material.SetColor("_BaseColor",new Color(.65f,.79f,.83f,.67f));material.SetFloat("_Smoothness",.5f);material.SetFloat("_Cull",0);
            var motion=fall.GetComponent<SerenityPeaks.RiverFlowSurface>();if(motion==null)motion=fall.AddComponent<SerenityPeaks.RiverFlowSurface>();
            var serialized=new SerializedObject(motion);serialized.FindProperty("uvSpeed").vector2Value=new Vector2(0,-.3f);serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();
        } finally {if(temporary)UnityEngine.Object.DestroyImmediate(collider);}
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        return "Waterfall fitted to the existing cliff face; "+misses+" fallback samples; original mesh retained.";
    }
}
