using System;using System.IO;using System.Linq;using System.Threading.Tasks;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;using Unity.XR.CoreUtils;using SerenityPeaks;using Newtonsoft.Json;
#pragma warning disable CS0618
public static class AudioBenchExplorationQA {
 public static string Start(){_ = Run();return "Started 3-minute focused simulator keyboard walk; result in exploration.json";}
 static async Task Run(){
  var o=UnityEngine.Object.FindAnyObjectByType<XROrigin>();var sim=UnityEngine.Object.FindAnyObjectByType<XRDeviceSimulator>();var cc=o.GetComponent<CharacterController>();var steps=o.GetComponent<ParkPlayerFootsteps>();
  var start=o.transform.position;var rotation=o.transform.rotation;var targets=sim.axis2DTargets;bool toggled=false;float t=Time.realtimeSinceStartup;var h=o.Camera.transform;var local=h.localPosition;int frame=Time.frameCount,stepStart=steps.StepsPlayed;float minY=99,maxY=-99;int laps=0;float travelled=0;
  async Task Key(Key k,int ms){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(k));for(int elapsed=0;elapsed<ms;elapsed+=100){await Task.Delay(100);minY=Mathf.Min(minY,o.transform.position.y);maxY=Mathf.Max(maxY,o.transform.position.y);}InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(100);}
  try{
   UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
   cc.enabled=false;o.transform.position=new Vector3(0,.116f,-22);o.transform.Rotate(0,-h.eulerAngles.y,0,UnityEngine.Space.World);cc.enabled=true;
   if(!sim.manipulatingLeftController){await Key(UnityEngine.InputSystem.Key.T,100);toggled=true;}sim.axis2DTargets=XRDeviceSimulator.Axis2DTargets.Primary2DAxis;
   if(!sim.manipulatingLeftController)throw new Exception("Simulator did not enter left controller mode; aborting instead of counting idle frames as movement.");
   for(int i=0;i<15;i++){var pos=o.transform.position;await Key(UnityEngine.InputSystem.Key.W,6000);float leg=Vector3.Distance(pos,o.transform.position);if(leg<1)throw new Exception("W input did not move the Origin.");travelled+=leg;pos=o.transform.position;await Key(UnityEngine.InputSystem.Key.S,6000);travelled+=Vector3.Distance(pos,o.transform.position);laps++;File.WriteAllText("Reports/SerenityPeaks/AudioBenchRepair/exploration-progress.json",JsonConvert.SerializeObject(new{laps,seconds=Time.realtimeSinceStartup-t,travelled,steps=steps.StepsPlayed-stepStart,position=o.transform.position.ToString()}));}
   File.WriteAllText("Reports/SerenityPeaks/AudioBenchRepair/exploration.json",JsonConvert.SerializeObject(new{pass=travelled>300&&minY>-.1f&&maxY<.3f&&steps.StepsPlayed>stepStart,seconds=Time.realtimeSinceStartup-t,frames=Time.frameCount-frame,laps,travelled,minY,maxY,steps=steps.StepsPlayed-stepStart,localHeadChange=Vector3.Distance(local,h.localPosition),method="Queued T/W/S keyboard events through focused XR Device Simulator and existing move provider; tracking enabled; entrance trail laps."},Formatting.Indented));
  }catch(Exception e){File.WriteAllText("Reports/SerenityPeaks/AudioBenchRepair/exploration.json",JsonConvert.SerializeObject(new{pass=false,error=e.ToString()}));}
  finally{InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());if(toggled)await Key(UnityEngine.InputSystem.Key.T,100);sim.axis2DTargets=targets;cc.enabled=false;o.transform.SetPositionAndRotation(start,rotation);cc.enabled=true;}
 }
}
