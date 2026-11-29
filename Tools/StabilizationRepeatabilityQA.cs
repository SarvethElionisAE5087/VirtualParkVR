using System;using System.IO;using UnityEngine;using Newtonsoft.Json;using SerenityPeaks.EditorTools;using SerenityPeaks;
public static class StabilizationRepeatabilityQA {
 public static string Run(){
  if(Application.isPlaying)throw new Exception("Edit Mode required");
  SerenityFinalStabilization.Repair();int texts=UnityEngine.Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsInactive.Include).Length;
  SerenityFinalStabilization.Repair();int textsAgain=UnityEngine.Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsInactive.Include).Length;
  SerenityDrizzleSetup.Run();int objects=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length;
  SerenityDrizzleSetup.Run();int objectsAgain=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Length;
  var report=new{pass=texts==textsAgain&&objects==objectsAgain&&UnityEngine.Object.FindObjectsByType<ParkDrizzleController>().Length==1,texts,textsAgain,objects,objectsAgain,weatherControllers=UnityEngine.Object.FindObjectsByType<ParkDrizzleController>().Length};
  var json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText("Reports/SerenityPeaks/Stabilization/repeatability.json",json);return json;
 }
}
