using System;using System.IO;using System.Linq;using System.Threading.Tasks;using UnityEngine;using UnityEngine.InputSystem.XR;using Unity.XR.CoreUtils;using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;using Newtonsoft.Json;
public static class StabilizationGravityDiagnosis {
 public static async Task<string> Run(){
  var o=UnityEngine.Object.FindAnyObjectByType<XROrigin>();var g=UnityEngine.Object.FindAnyObjectByType<GravityProvider>();var c=o.GetComponent<CharacterController>();var driver=o.Camera.GetComponent<TrackedPoseDriver>();var pos=o.transform.position;var hp=o.Camera.transform.localPosition;bool tracking=driver.enabled;int layer=o.gameObject.layer;
  object before=null,after=null;
  object Sample()=>new{originY=o.transform.position.y,headY=o.Camera.transform.position.y,gravityGrounded=g.isGrounded,controllerGrounded=c.isGrounded,hits=Physics.SphereCastAll(o.Camera.transform.position,g.sphereCastRadius,Vector3.down,o.CameraInOriginSpaceHeight+g.sphereCastDistanceBuffer,g.sphereCastLayerMask,QueryTriggerInteraction.Ignore).Select(h=>new{name=h.collider.name,distance=h.distance}).ToArray()};
  try {driver.enabled=false;c.enabled=false;o.Camera.transform.localPosition=Vector3.zero;o.transform.position=new Vector3(0,1.65f,-22);c.enabled=true;Physics.SyncTransforms();await Task.Delay(1200);before=Sample();o.gameObject.layer=2;await Task.Delay(1400);after=Sample();}
  finally{c.enabled=false;o.transform.position=pos;o.Camera.transform.localPosition=hp;o.gameObject.layer=layer;c.enabled=true;driver.enabled=tracking;g.ResetFallForce();}
  var json=JsonConvert.SerializeObject(new{before,after},Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/Stabilization/gravity-cause-reproduction.json",json);return json;
 }
}
