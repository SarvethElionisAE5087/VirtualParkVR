using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using SerenityPeaks;

public static class CriticalGroundSeatAudit
{
    const string ScenePath = "Assets/VirtualPark_Main.unity";
    const string ReportPath = "Reports/SerenityPeaks/CriticalBugAudit.txt";

    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        var original = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var sb = new StringBuilder();
        sb.AppendLine("Critical bug preflight | Unity " + Application.unityVersion + " | " + scene.path);
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var components = all.SelectMany(t => t.GetComponents<Component>()).Where(c => c != null).ToArray();
        var origin = UnityEngine.Object.FindAnyObjectByType<XROrigin>();
        sb.AppendLine($"XR Origin count={UnityEngine.Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Include).Length}; active={origin}; layer={(origin ? LayerMask.LayerToName(origin.gameObject.layer) : "n/a")}; position={(origin ? origin.transform.position.ToString("F3") : "n/a")}");
        sb.AppendLine("CAMERAS=" + components.OfType<Camera>().Count(c => c.isActiveAndEnabled) + "; AUDIO LISTENERS=" + components.OfType<AudioListener>().Count(c => c.isActiveAndEnabled));
        int missingScripts = 0;
        int missingReferences = 0;
        foreach (var transform in all)
        {
            missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
            foreach (var component in transform.GetComponents<Component>())
            {
                if (!component) continue;
                var property = new SerializedObject(component).GetIterator();
                while (property.Next(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null && property.objectReferenceEntityIdValue != EntityId.None)
                        missingReferences++;
            }
        }
        sb.AppendLine($"MISSING SCRIPTS={missingScripts}; MISSING REFERENCES={missingReferences}");
        if (origin)
        {
            var cc = origin.GetComponent<CharacterController>();
            var gravity = origin.GetComponentInChildren<GravityProvider>(true);
            sb.AppendLine($"CharacterController={(cc ? $"enabled={cc.enabled}, h={cc.height:F2}, center={cc.center}, radius={cc.radius:F2}, slope={cc.slopeLimit:F1}, step={cc.stepOffset:F2}, skin={cc.skinWidth:F3}" : "MISSING")}");
            sb.AppendLine($"Locomotion providers: {string.Join("; ", origin.GetComponentsInChildren<LocomotionProvider>(true).Select(p => p.GetType().Name + " enabled=" + p.enabled))}");
            sb.AppendLine(gravity ? $"GravityProvider enabled={gravity.enabled}, mask={gravity.sphereCastLayerMask.value}, radius={gravity.sphereCastRadius:F2}, distance={gravity.sphereCastDistanceBuffer:F2}" : "GravityProvider MISSING");
        }
        int walkableColliderCount = 0;
        foreach (var c in all.SelectMany(t => t.GetComponents<Collider>()).Where(c => c && c.enabled && !c.isTrigger))
        {
            var n = (c.name + " " + c.transform.parent?.name).ToLowerInvariant();
            if (!(n.Contains("ground") || n.Contains("terrain") || n.Contains("trail") || n.Contains("path") || n.Contains("bridge") || n.Contains("bank") || n.Contains("playground") || n.Contains("fountain") || n.Contains("meadow") || n.Contains("approach") || n.Contains("platform"))) continue;
            walkableColliderCount++;
            var b = c.bounds;
            sb.AppendLine($"SURFACE {c.GetType().Name} {Hierarchy(c.transform)} layer={LayerMask.LayerToName(c.gameObject.layer)} bounds=({b.min.x:F2},{b.min.y:F2},{b.min.z:F2})..({b.max.x:F2},{b.max.y:F2},{b.max.z:F2}) convex={(c is MeshCollider mc ? mc.convex.ToString() : "n/a")}");
        }
        sb.AppendLine("Named walkable collider candidates=" + walkableColliderCount);
        foreach (var seat in UnityEngine.Object.FindObjectsByType<ParkSeat>(FindObjectsInactive.Include))
        {
            var rest = seat.GetComponent<BenchRestPoint>();
            sb.AppendLine($"SEAT {Hierarchy(seat.transform)} enabled={seat.isActiveAndEnabled} occupied={seat.IsOccupied} eye={(seat.Eye ? seat.Eye.name : "MISSING")} body={(seat.Body ? seat.Body.name : "MISSING")} exit={(seat.Exit ? seat.Exit.name : "MISSING")} rest={rest != null} available={(rest ? rest.Available : false)} coordinator={(rest ? rest.Coordinator != null : false)} range={(rest ? rest.Range : 0):F2}");
            if (origin && seat.isActiveAndEnabled && !seat.IsOccupied)
            {
                bool first = seat.TryOccupy(origin.transform);
                bool blocked = !seat.TryOccupy(scene.GetRootGameObjects().First().transform);
                seat.Release(origin.transform);
                sb.AppendLine($"SEAT CYCLE {seat.name} {(first && blocked && !seat.IsOccupied ? "PASS" : "FAIL")}");
            }
        }
        var targets = UnityEngine.Object.FindObjectsByType<ParkInteractable>(FindObjectsInactive.Include);
        sb.AppendLine($"ParkInteractable count={targets.Length}, seats={UnityEngine.Object.FindObjectsByType<ParkSeat>(FindObjectsInactive.Include).Length}, coordinators={UnityEngine.Object.FindObjectsByType<ParkInteractionCoordinator>(FindObjectsInactive.Include).Length}");
        foreach (var coordinator in UnityEngine.Object.FindObjectsByType<ParkInteractionCoordinator>(FindObjectsInactive.Include))
        {
            var so = new SerializedObject(coordinator);
            var asset = so.FindProperty("interactionInputs").objectReferenceValue as UnityEngine.InputSystem.InputActionAsset;
            sb.AppendLine("INPUT ASSET=" + (asset ? AssetDatabase.GetAssetPath(asset) : "MISSING"));
            if (asset) foreach (var map in asset.actionMaps)
                sb.AppendLine($"ACTION MAP {map.name} actions={string.Join(",", map.actions.Select(a => a.name))}");
        }
        if (origin)
        {
            var seated = origin.GetComponent<ParkSeatedPlayer>();
            var recovery = new SerializedObject(seated).FindProperty("recoverySpawn").objectReferenceValue as Transform;
            if (recovery)
            {
                var originalPosition = origin.transform.position;
                origin.transform.position = new Vector3(originalPosition.x, -8.5f, originalPosition.z);
                Physics.SyncTransforms();
                typeof(ParkSeatedPlayer).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(seated, null);
                sb.AppendLine($"RECOVERY {(Vector3.Distance(origin.transform.position, recovery.position) < .001f && origin.GetComponent<CharacterController>().enabled ? "PASS" : "FAIL")} returned={origin.transform.position:F3} target={recovery.position:F3}");
                origin.transform.position = originalPosition;
                Physics.SyncTransforms();
            }
            else sb.AppendLine("RECOVERY FAIL designated recovery spawn missing");
        }
        Physics.SyncTransforms();
        var samplePoints = new (string name, Vector3 p)[] {
            ("entrance", new Vector3(0, 4, -22)), ("west bank", new Vector3(-13, 4, 7)), ("bridge west approach", new Vector3(-20, 4, 8)),
            ("bridge deck", new Vector3(-16, 4, 11)), ("east bank", new Vector3(-10, 4, 16)), ("fountain", new Vector3(27, 4, -7)),
            ("playground", new Vector3(18, 4, -27)), ("meadow trail", new Vector3(44, 7, 44)), ("mountain overlook", new Vector3(2, 6, 35))
        };
        foreach (var (name, p) in samplePoints)
        {
            var hits = Physics.RaycastAll(p, Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => h.normal.y > .65f && (!origin || !h.transform.IsChildOf(origin.transform)))
                .OrderByDescending(h => h.point.y).ToArray();
            sb.AppendLine(hits.Length == 0 ? $"GROUND {name} MISSING at {p}" : $"GROUND {name} top={hits[0].point} via {Hierarchy(hits[0].transform)} normalY={hits[0].normal.y:F3}");
        }
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ReportPath));
        System.IO.File.WriteAllText(ReportPath, sb.ToString());
        Debug.Log("Critical bug preflight saved: " + ReportPath);
    }
    static string Hierarchy(Transform t) { var n = new System.Collections.Generic.Stack<string>(); for (; t; t=t.parent) n.Push(t.name); return string.Join("/", n); }
}
