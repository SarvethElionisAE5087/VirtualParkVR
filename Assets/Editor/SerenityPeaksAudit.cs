using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace SerenityPeaks.Editor
{
    /// <summary>Read-only scene preflight. Never builds, replaces, or saves scene objects.</summary>
    public static class SerenityPeaksAudit
    {
        const string ScenePath = "Assets/VirtualPark_Main.unity";
        const string ReportPath = "Reports/SerenityPeaks/editor-audit.txt";

        [MenuItem("VirtualParkVR/Validation/Audit Existing Park (Read Only)")]
        public static void AuditExistingPark()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before auditing the saved park.");
            var active = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var openedHere = !scene.IsValid() || !scene.isLoaded;
            var report = new StringBuilder();
            var errors = 0;
            try
            {
                if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                report.AppendLine("SERENITY PEAKS - Editor preflight " + DateTime.UtcNow.ToString("O"));
                report.AppendLine("Unity " + Application.unityVersion + "; scene: " + scene.path);
                report.AppendLine("Unsaved changes: " + scene.isDirty);
                report.AppendLine("This does not verify Play Mode input, audio playback, visuals, or headset performance.");
                var transforms = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var components = transforms.SelectMany(t => t.GetComponents<Component>()).Where(c => c != null).ToArray();
                var origins = components.OfType<XROrigin>().Where(c => c.isActiveAndEnabled).ToArray();
                Count("active XR Origin", origins.Length, report, ref errors);
                Count("active camera", components.OfType<Camera>().Count(c => c.isActiveAndEnabled), report, ref errors);
                Count("active AudioListener", components.OfType<AudioListener>().Count(c => c.isActiveAndEnabled), report, ref errors);
                // Preserve the installed classic simulator; do not migrate to a different sample.
#pragma warning disable CS0618
                Count("active XR Device Simulator", components.OfType<XRDeviceSimulator>().Count(c => c.isActiveAndEnabled), report, ref errors);
#pragma warning restore CS0618
                Count("active InputActionManager", components.OfType<InputActionManager>().Count(c => c.isActiveAndEnabled), report, ref errors);
                foreach (var origin in origins)
                {
                    Check(origin.Camera != null, "XR Origin camera assignment", report, ref errors);
                    Check(origin.CameraFloorOffsetObject != null, "XR Origin camera offset assignment", report, ref errors);
                    Check(origin.GetComponent<CharacterController>() != null, "XR Origin CharacterController", report, ref errors);
                }
                foreach (var t in transforms)
                {
                    var missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    if (missing > 0) Check(false, Hierarchy(t) + ": " + missing + " missing scripts", report, ref errors);
                }
                foreach (var component in components)
                {
                    // Unity distinguishes an intentional None from an unresolved saved reference.
                    var serialized = new SerializedObject(component);
                    var property = serialized.GetIterator();
                    while (property.Next(true))
                        if (property.propertyType == SerializedPropertyType.ObjectReference &&
                            property.objectReferenceValue == null && property.objectReferenceEntityIdValue != EntityId.None)
                            Check(false, Hierarchy(component.transform) + ": missing " + property.propertyPath, report, ref errors);
                }
                foreach (var renderer in components.OfType<Renderer>())
                    foreach (var material in renderer.sharedMaterials)
                        if (material == null || material.shader == null || !material.shader.isSupported)
                            Check(false, Hierarchy(renderer.transform) + ": missing/unsupported material or shader", report, ref errors);
                foreach (var filter in components.OfType<MeshFilter>())
                    if (filter.sharedMesh == null) Check(false, Hierarchy(filter.transform) + ": missing mesh", report, ref errors);
                foreach (var area in components.OfType<TeleportationArea>())
                    Check(area.teleportationProvider != null, Hierarchy(area.transform) + ": teleport provider", report, ref errors);
                foreach (var source in components.OfType<AudioSource>())
                    report.AppendLine("AUDIO " + Hierarchy(source.transform) + ": " +
                        (source.clip != null ? AssetDatabase.GetAssetPath(source.clip) : "NO SERIALIZED CLIP") +
                        $"; 3D={source.spatialBlend:F2}, min={source.minDistance:F1}m, max={source.maxDistance:F1}m, loop={source.loop}");
                foreach (var name in new[] { "WaterfallAudioProximity", "WaterSurfaceMotion", "ParkInfoChime", "ParkVisitorIdle" })
                {
                    var script = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/" + name + ".cs");
                    Check(script != null && script.GetClass() != null && script.GetClass().Name == name,
                        name + ": importable MonoScript", report, ref errors);
                }
                var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SerenityDefaultVolumeProfile.asset");
                Check(profile != null && profile.components.Count == 19 && profile.components.All(c => c != null),
                    "repaired default volume: all 19 retained components import", report, ref errors);
                Physics.SyncTransforms();
                var obstructions = Physics.CapsuleCastAll(new Vector3(0f, .4f, -17f), new Vector3(0f, 1.6f, -17f),
                    .24f, Vector3.forward, 5f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.gameObject.scene == scene).ToArray();
                Check(obstructions.Length == 0, "entrance standing-height corridor; blockers=" +
                    string.Join(", ", obstructions.Select(h => h.collider.name)), report, ref errors);
                var bridge = transforms.FirstOrDefault(t => t.name == "Crossing bridge - timber footbridge");
                if (bridge != null)
                {
                    for (var x = -2.4f; x <= 2.401f; x += .3f)
                    {
                        var point = bridge.TransformPoint(new Vector3(x, 2f, 0f));
                        var supported = Physics.RaycastAll(point, Vector3.down, 2.2f, ~0, QueryTriggerInteraction.Ignore)
                            .Any(h => h.collider.transform.IsChildOf(bridge) && h.normal.y > .7f);
                        Check(supported, "bridge centreline support at local x=" + x.ToString("F1"), report, ref errors);
                    }
                }
                else Check(false, "bridge exists", report, ref errors);
                report.AppendLine("Character movement across approaches still requires Play Mode testing.");
                report.AppendLine("Visual asset gate: current mountains, trees, visitors and furniture are blockout assets.");
                report.AppendLine("Playground, animal rigs, humanoid animation and recorded ambience remain missing.");
                report.AppendLine("ERROR COUNT: " + errors);
                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
                File.WriteAllText(ReportPath, report.ToString());
            }
            finally
            {
                if (openedHere && scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
                if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
            }
            Debug.Log("Serenity Peaks audit: " + errors + " errors. " + Path.GetFullPath(ReportPath));
            if (errors > 0 && Application.isBatchMode)
                throw new InvalidOperationException("Scene preflight failed. Read " + ReportPath);
        }

        static void Count(string label, int count, StringBuilder report, ref int errors)
            => Check(count == 1, label + " count=" + count + " (expected 1)", report, ref errors);

        static void Check(bool passed, string label, StringBuilder report, ref int errors)
        {
            report.AppendLine((passed ? "PASS " : "FAIL ") + label);
            if (!passed) errors++;
        }

        static string Hierarchy(Transform t)
        {
            var names = new Stack<string>();
            for (; t != null; t = t.parent) names.Push(t.name);
            return string.Join("/", names);
        }
    }
}
