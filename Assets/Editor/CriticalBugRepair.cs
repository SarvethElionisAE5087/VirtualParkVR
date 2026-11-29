using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using SerenityPeaks;

public static class CriticalBugRepair
{
    const string ScenePath = "Assets/VirtualPark_Main.unity";
    const string ReportPath = "Reports/SerenityPeaks/CriticalBugRepair.txt";

    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (SceneManager.GetActiveScene() != scene) SceneManager.SetActiveScene(scene);
        var origin = UnityEngine.Object.FindAnyObjectByType<XROrigin>();
        if (!origin || !origin.GetComponent<CharacterController>()) throw new InvalidOperationException("The existing XR Origin and CharacterController are required.");
        var seated = origin.GetComponent<ParkSeatedPlayer>();
        if (!seated) throw new InvalidOperationException("The existing ParkSeatedPlayer is required.");

        var environment = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == "SERENITY PEAKS - Virtual Mountain Park");
        if (!environment) throw new InvalidOperationException("Could not find the existing park root.");
        var marker = environment.Find("Player safe recovery spawn");
        if (!marker)
        {
            var go = new GameObject("Player safe recovery spawn");
            Undo.RegisterCreatedObjectUndo(go, "Create player fall recovery point");
            marker = go.transform;
            marker.SetParent(environment, false);
        }
        Vector3 rayStart = new Vector3(0, 5, -22);
        var floor = Physics.RaycastAll(rayStart, Vector3.down, 12, ~0, QueryTriggerInteraction.Ignore)
            .Where(h => h.normal.y >= .7f && !h.transform.IsChildOf(origin.transform))
            .OrderByDescending(h => h.point.y).FirstOrDefault();
        if (floor.collider == null) throw new InvalidOperationException("No walkable entrance floor was found for the recovery point.");
        marker.SetPositionAndRotation(new Vector3(0, floor.point.y + .06f, -22), Quaternion.identity);

        var serialized = new SerializedObject(seated);
        serialized.FindProperty("origin").objectReferenceValue = origin;
        serialized.FindProperty("character").objectReferenceValue = origin.GetComponent<CharacterController>();
        serialized.FindProperty("footsteps").objectReferenceValue = origin.GetComponent<ParkPlayerFootsteps>();
        serialized.FindProperty("recoverySpawn").objectReferenceValue = marker;
        serialized.FindProperty("recoveryBelowWorldY").floatValue = -8f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(seated);
        EditorUtility.SetDirty(marker);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unity did not save the scene.");
        AssetDatabase.SaveAssets();

        var sb = new StringBuilder();
        sb.AppendLine("Existing XR Origin retained. Recovery point assigned to ParkSeatedPlayer.");
        sb.AppendLine($"Spawn={marker.position}; floor collider={floor.collider.name}; trigger={floor.collider.isTrigger}; layer={LayerMask.LayerToName(floor.collider.gameObject.layer)}");
        sb.AppendLine("Recovery threshold=-8 world Y; existing lowest terrain bounds extend to about -2.15 world Y.");
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, sb.ToString());
        Debug.Log("Critical bug repair saved: " + ReportPath);
    }
}
