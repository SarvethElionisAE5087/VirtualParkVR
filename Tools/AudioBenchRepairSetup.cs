using System;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.InputSystem;using UnityEngine.XR.Interaction.Toolkit.Inputs;using Unity.XR.CoreUtils;using SerenityPeaks;
public static class AudioBenchRepairSetup {
 public static string Run(){
  if(Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/VirtualPark_Main.unity")throw new Exception("Open the existing main scene in Edit Mode.");
  var origin=UnityEngine.Object.FindAnyObjectByType<XROrigin>();var manager=origin.GetComponent<InputActionManager>();var coordinator=UnityEngine.Object.FindAnyObjectByType<ParkInteractionCoordinator>();
  var asset=new SerializedObject(coordinator).FindProperty("interactionInputs").objectReferenceValue as InputActionAsset;if(!manager||!asset)throw new Exception("Existing input manager or Park input asset missing.");
  Undo.RecordObject(manager,"Restore Park input ownership");if(!manager.actionAssets.Contains(asset))manager.actionAssets.Add(asset);EditorUtility.SetDirty(manager);
  EditorUtility.audioMasterMute=false;
  EditorSceneManager.MarkSceneDirty(origin.gameObject.scene);EditorSceneManager.SaveScene(origin.gameObject.scene);AssetDatabase.SaveAssets();
  return "Saved Park input asset on the existing XR InputActionManager; Editor audio unmuted. Input assets="+manager.actionAssets.Count;
 }
}
