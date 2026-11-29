using System;using System.IO;using System.Threading.Tasks;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;using Unity.XR.CoreUtils;using Newtonsoft.Json;
#pragma warning disable CS0618
public static class StabilizationSimulatorQA {
 public static async Task<string> Run(){
  var sim=UnityEngine.Object.FindAnyObjectByType<XRDeviceSimulator>();var origin=UnityEngine.Object.FindAnyObjectByType<XROrigin>();var move=UnityEngine.Object.FindAnyObjectByType<ContinuousMoveProvider>();var cc=origin.GetComponent<CharacterController>();var old=origin.transform.position;var targets=sim.axis2DTargets;var head=origin.Camera.transform;bool switched=false;
  async Task Key(Key k){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k));await Task.Delay(150);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(150);}
  object result=null;
  try{
   // Read the simulator defaults. Toggle only when needed, exactly as the demonstration instructions say.
   if(!sim.manipulatingLeftController){await Key(UnityEngine.InputSystem.Key.T);switched=true;}
   sim.axis2DTargets=XRDeviceSimulator.Axis2DTargets.Primary2DAxis;
   var start=origin.transform.position;var local=head.localPosition;
   InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(UnityEngine.InputSystem.Key.W));await Task.Delay(1700);var stick=move.leftHandMoveInput.ReadValue();InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(400);
   float distance=Vector3.ProjectOnPlane(origin.transform.position-start,Vector3.up).magnitude;float headTranslation=Vector3.Distance(local,head.localPosition);
   result=new{pass=sim.manipulatingLeftController&&stick.y>.9f&&distance>1&&headTranslation<.03f,method="Queued T and W keyboard events through the existing XR Device Simulator and existing move provider; tracking remains enabled.",distance,headTranslation,stick=stick.ToString(),grounded=cc.isGrounded,defaultTargets=targets.ToString()};
  }finally{InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());if(switched)await Key(UnityEngine.InputSystem.Key.T);sim.axis2DTargets=targets;cc.enabled=false;origin.transform.position=old;cc.enabled=true;}
  var json=JsonConvert.SerializeObject(result,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/Stabilization/simulator-walking.json",json);return json;
 }
}
