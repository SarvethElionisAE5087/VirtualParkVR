using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading.Tasks;using UnityEditor;using UnityEngine;using UnityEngine.InputSystem.XR;using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;using Unity.XR.CoreUtils;using Newtonsoft.Json;
public static class StabilizationWalkQA {
 const string Folder="Reports/SerenityPeaks/Stabilization/";
 public static Task<string> Slope(){
  var v=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/SerenityPeaks/Phase6/Meshes/Meadow discovery loop.asset").vertices;var line=new List<Vector3>();for(int i=2;i<v.Length;i+=5)line.Add(v[i]);
  float best=0;int a=0,b=1;for(int i=0;i<line.Count;i++){float length=0;for(int j=i+1;j<line.Count;j++){length+=Vector3.Distance(line[j-1],line[j]);if(length>12)break;float dy=Mathf.Abs(line[j].y-line[i].y);if(dy>best){best=dy;a=i;b=j;}}}
  var route=line.GetRange(a,b-a+1);if(route[0].y<route.Last().y)route.Reverse();
  return Run("slope",new[]{("High to low with stop/resume",route,true),("Low to high",route.AsEnumerable().Reverse().ToList(),false)});
 }
 public static Task<string> Bridge(){var b=GameObject.Find("Crossing bridge - timber footbridge").transform;var p=new List<Vector3>{b.TransformPoint(new Vector3(-7.5f,.245f,0)),b.TransformPoint(new Vector3(0,.245f,0)),b.TransformPoint(new Vector3(7.5f,.245f,0))};return Run("bridge",new[]{("West bank - bridge - east bank",p,false),("East bank - bridge - west bank",p.AsEnumerable().Reverse().ToList(),false)});}
 public static Task<string> Flat()=>Run("level",new[]{("Entrance level path",new List<Vector3>{new Vector3(0,0,-23),new Vector3(0,0,-15.5f)},false)});
 public static Task<string> SlopeToLevel(){
  var vertices=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/SerenityPeaks/Phase6/Meshes/Meadow discovery loop.asset").vertices;var line=new List<Vector3>();for(int i=2;i<vertices.Length;i+=5)line.Add(vertices[i]);
  int start=Enumerable.Range(0,line.Count).OrderBy(i=>(new Vector2(line[i].x-44,line[i].z-44.6f)).sqrMagnitude).First();int end=start;float length=0;while(end+1<line.Count&&length<16){length+=Vector3.Distance(line[end],line[end+1]);end++;}
  return Run("slope-to-level",new[]{("Descending meadow slope onto level northern bank",line.GetRange(start,end-start+1),false)});
 }
 static async Task<string> Run(string name,(string label,List<Vector3> points,bool pause)[] routes){
  if(!Application.isPlaying)throw new Exception("Play Mode required");var o=UnityEngine.Object.FindAnyObjectByType<XROrigin>();var cc=o.GetComponent<CharacterController>();var m=UnityEngine.Object.FindAnyObjectByType<ContinuousMoveProvider>();var g=UnityEngine.Object.FindAnyObjectByType<GravityProvider>();var head=o.Camera.transform;var driver=head.GetComponent<TrackedPoseDriver>();
  var oldPos=o.transform.position;var oldRot=o.transform.rotation;var hp=head.localPosition;var hr=head.localRotation;bool tracking=driver.enabled;var lm=m.leftHandMoveInput.inputSourceMode;var rm=m.rightHandMoveInput.inputSourceMode;var lv=m.leftHandMoveInput.manualValue;var rv=m.rightHandMoveInput.manualValue;
  var body=UnityEngine.Object.FindAnyObjectByType<SerenityPeaks.ParkFirstPersonBody>();var array=new SerializedObject(body).FindProperty("groundSurfaces");var surfaces=new List<Collider>();for(int i=0;i<array.arraySize;i++)if(array.GetArrayElementAtIndex(i).objectReferenceValue is Collider col)surfaces.Add(col);
  float Floor(Vector3 p){float y=float.NegativeInfinity;foreach(var c in surfaces)if(c&&c.enabled&&c.Raycast(new Ray(new Vector3(p.x,p.y+3,p.z),Vector3.down),out var h,12)&&h.normal.y>.65f)y=Mathf.Max(y,h.point.y);return y;}
  var results=new List<object>();
  try{driver.enabled=false;m.leftHandMoveInput.inputSourceMode=XRInputValueReader.InputSourceMode.ManualValue;m.rightHandMoveInput.inputSourceMode=XRInputValueReader.InputSourceMode.ManualValue;m.rightHandMoveInput.manualValue=Vector2.zero;
   foreach(var route in routes){m.leftHandMoveInput.manualValue=Vector2.zero;cc.enabled=false;o.transform.rotation=Quaternion.identity;head.localPosition=Vector3.zero;var start=route.points[0];start.y=Floor(start)+.08f;o.transform.position=start;cc.enabled=true;Physics.SyncTransforms();g.ResetFallForce();await Task.Delay(350);
    int frames=Time.frameCount;float t0=Time.realtimeSinceStartup,maxGap=0,minGap=99;bool paused=false,timeout=false;float pauseGap=0;var samples=new List<object>();
    for(int i=1;i<route.points.Count;i++){
     while(Vector3.ProjectOnPlane(route.points[i]-o.transform.position,Vector3.up).magnitude>.09f){
      if(Time.realtimeSinceStartup-t0>11){timeout=true;break;}
      var delta=Vector3.ProjectOnPlane(route.points[i]-o.transform.position,Vector3.up);head.rotation=Quaternion.LookRotation(delta);m.leftHandMoveInput.manualValue=new Vector2(0,Mathf.Clamp01(delta.magnitude/.12f));
      await Task.Delay(16);float gap=o.transform.position.y-Floor(o.transform.position);maxGap=Mathf.Max(maxGap,gap);minGap=Mathf.Min(minGap,gap);
      if(route.pause&&!paused&&Time.realtimeSinceStartup-t0>2){m.leftHandMoveInput.manualValue=Vector2.zero;await Task.Delay(700);pauseGap=o.transform.position.y-Floor(o.transform.position);paused=true;}
     }
     samples.Add(new{position=o.transform.position.ToString("F3"),gap=o.transform.position.y-Floor(o.transform.position)});if(timeout)break;
    }
    m.leftHandMoveInput.manualValue=Vector2.zero;await Task.Delay(450);float endGap=o.transform.position.y-Floor(o.transform.position);
    results.Add(new{route=route.label,pass=!timeout&&maxGap<.22f&&minGap>-.12f&&Mathf.Abs(endGap)<.10f&&(!route.pause||Mathf.Abs(pauseGap)<.1f),timeout,verticalChange=o.transform.position.y-start.y,maxGap,minGap,endGap,pauseGap,frames=Time.frameCount-frames,seconds=Time.realtimeSinceStartup-t0,moveSpeed=m.moveSpeed,samples});
   }
  }finally{m.leftHandMoveInput.manualValue=lv;m.rightHandMoveInput.manualValue=rv;m.leftHandMoveInput.inputSourceMode=lm;m.rightHandMoveInput.inputSourceMode=rm;cc.enabled=false;o.transform.SetPositionAndRotation(oldPos,oldRot);head.SetLocalPositionAndRotation(hp,hr);cc.enabled=true;driver.enabled=tracking;g.ResetFallForce();}
  var json=JsonConvert.SerializeObject(results,Formatting.Indented);File.WriteAllText(Folder+"walk-"+name+".json",json);return json;
 }
}
