using System.IO;using System.Linq;using UnityEditor;using UnityEngine;
public static class Phase6ExportFir {
 public static string Run(){
 var go=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SerenityPeaks/Phase6/Environment/fir_tree_01/fir_tree_01.fbx");var mf=go.GetComponentsInChildren<MeshFilter>().OrderBy(f=>f.sharedMesh.vertexCount).First();var mesh=mf.sharedMesh;var v=mesh.vertices;var uv=mesh.uv;var matrix=mf.transform.localToWorldMatrix;
 using(var f=new BinaryWriter(File.Create("SourceDownloads/Phase6/fir-raw.bin"))){f.Write(v.Length);f.Write(mesh.subMeshCount);for(int i=0;i<v.Length;i++){var p=matrix.MultiplyPoint3x4(v[i]);f.Write(p.x);f.Write(p.y);f.Write(p.z);f.Write(uv[i].x);f.Write(uv[i].y);}for(int j=0;j<mesh.subMeshCount;j++){var t=mesh.GetTriangles(j);f.Write(t.Length);foreach(int i in t)f.Write(i);}}
 return "Tree geometry exported for offline LOD reduction: "+string.Join(",",Enumerable.Range(0,mesh.subMeshCount).Select(j=>mesh.GetTriangles(j).Length/3));
 }
}

