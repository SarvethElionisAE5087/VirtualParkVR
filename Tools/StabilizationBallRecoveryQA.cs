using System;using System.IO;using System.Threading.Tasks;using System.Reflection;using UnityEngine;using UnityEngine.AI;using SerenityPeaks;using Newtonsoft.Json;
public static class StabilizationBallRecoveryQA {
 public static async Task<string> Run(){
  var game=UnityEngine.Object.FindAnyObjectByType<ParkBallGame>();var ball=game.Ball;var child=game.Current;var receiver=game.Receiver;
  var ap=child.transform.position;var bp=receiver.transform.position;var ballStart=ball.Body.position;var deadline=typeof(ParkChildActivity).GetField("nextDecision",BindingFlags.Instance|BindingFlags.NonPublic);var state=typeof(ParkChildActivity).GetProperty("State");object oldTime=deadline.GetValue(receiver);var oldState=receiver.State;
  int resets=ball.ResetCount,passes=game.TotalPasses;float start=Time.realtimeSinceStartup,recoveredAt=-1;float travelAtRecovery=0;object result=null;
  try{
   child.GetComponent<NavMeshAgent>().Warp(new Vector3(15.5f,.2f,-30.54f));receiver.GetComponent<NavMeshAgent>().Warp(new Vector3(18.7f,.2f,-30.02f));state.SetValue(receiver,ParkChildActivity.Activity.Rest);deadline.SetValue(receiver,Time.time+30);
   ball.Body.position=new Vector3(16.22f,.31f,-30.15f);ball.Body.linearVelocity=Vector3.zero;ball.Body.angularVelocity=Vector3.zero;
   while(Time.realtimeSinceStartup-start<24){await Task.Delay(100);if(ball.ResetCount>resets&&recoveredAt<0){recoveredAt=Time.realtimeSinceStartup-start;travelAtRecovery=child.Travelled;deadline.SetValue(receiver,oldTime);state.SetValue(receiver,oldState);}if(recoveredAt>=0&&Time.realtimeSinceStartup-start>recoveredAt+3)break;}
   result=new{pass=recoveredAt>=0&&ball.ResetCount==resets+1&&child.Travelled-travelAtRecovery>.5f,assertion="Bounded recovery of an inaccessible approach point, followed by resumed child movement; complete pass cycles are checked separately.",travelAfterRecovery=child.Travelled-travelAtRecovery,recoveredAtSeconds=recoveredAt,recoveries=ball.ResetCount-resets,passesAfterRecovery=game.TotalPasses-passes,seconds=Time.realtimeSinceStartup-start,ball=ball.Body.position.ToString(),child=child.transform.position.ToString(),childState=child.State.ToString()};
  }finally{deadline.SetValue(receiver,oldTime);state.SetValue(receiver,oldState);ball.RecoverLost();}
  var json=JsonConvert.SerializeObject(result,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/Stabilization/ball-stall-recovery.json",json);return json;
 }
}
