using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SerenityPeaks.Editor
{
    /// <summary>Validates imported Phase 2 assets and collision support without modifying the scene.</summary>
    public static class SerenityPeaksPhase2Validation
    {
        [Serializable] sealed class Sample { public string route; public Vector3 position; }
        [Serializable] sealed class Samples { public Sample[] samples; }

        [MenuItem("VirtualParkVR/Validation/Audit Phase 2 Imported Geometry")]
        public static void Audit()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run this preflight outside Play Mode.");
            const string path = "Assets/VirtualPark_Main.unity";
            var prior = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            var report = new StringBuilder("PHASE 2 IMPORT / STATIC PHYSICS PREFLIGHT\n");
            report.AppendLine("This is not a Play Mode traversal or headset performance test.");
            int errors = 0;
            try
            {
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/SerenityPeaks/Phase2/Meshes" }))
                {
                    var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
                    if (mesh == null || mesh.vertexCount < 3 || mesh.subMeshCount < 1)
                    {
                        report.AppendLine("FAIL mesh import: " + assetPath);
                        errors++;
                    }
                    else report.AppendLine($"MESH {mesh.name}: {mesh.vertexCount} vertices, {mesh.subMeshCount} submeshes");
                }
                foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/SerenityPeaks/Phase2/Materials" }))
                {
                    var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    var mappedNames = new[] { "Phase2_Rock", "Phase2_SnowRock", "Phase2_Snow", "Phase2_Meadow",
                        "Phase2_Gravel", "Phase2_Bank", "Phase2_Timber", "Phase2_Bark", "Phase2_Pine", "Phase2_Water" };
                    bool usesTextureSet = material != null && mappedNames.Contains(material.name);
                    if (material == null || material.shader == null || !material.shader.isSupported ||
                        (usesTextureSet && (material.GetTexture("_BaseMap") == null || material.GetTexture("_BumpMap") == null ||
                        material.GetTexture("_MetallicGlossMap") == null)))
                    {
                        report.AppendLine("FAIL material/texture import: " + AssetDatabase.GUIDToAssetPath(guid));
                        errors++;
                    }
                }
                Physics.SyncTransforms();
                var samples = JsonUtility.FromJson<Samples>(File.ReadAllText("Reports/SerenityPeaks/Phase2/editor-validation-points.json"));
                foreach (var sample in samples.samples)
                {
                    var hits = Physics.RaycastAll(sample.position + Vector3.up * 2f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore);
                    var supported = hits.Any(h => h.collider.gameObject.scene == scene &&
                        !(h.collider is CharacterController) && h.normal.y > .7f &&
                        Mathf.Abs(h.point.y - sample.position.y) < .12f);
                    if (!supported)
                    {
                        report.AppendLine($"FAIL floor support: {sample.route} at {sample.position}");
                        errors++;
                    }
                }
                var bridge = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .First(t => t.name == "Crossing bridge - timber footbridge");
                for (float x = -6.1f; x <= 6.101f; x += .2f)
                {
                    var point = bridge.TransformPoint(new Vector3(x, 1.5f, 0));
                    bool supported = Physics.RaycastAll(point, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore)
                        .Any(h => h.collider.transform.IsChildOf(bridge) && h.normal.y > .9f &&
                                  Mathf.Abs(h.point.y - .345f) < .02f);
                    if (!supported) { report.AppendLine("FAIL bridge support at local x=" + x); errors++; }
                }
                report.AppendLine("Errors: " + errors);
                Directory.CreateDirectory("Reports/SerenityPeaks/Phase2");
                File.WriteAllText("Reports/SerenityPeaks/Phase2/editor-import-check.txt", report.ToString());
            }
            finally
            {
                if (opened && scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
                if (prior.IsValid() && prior.isLoaded) SceneManager.SetActiveScene(prior);
            }
            Debug.Log("Phase 2 import/static physics preflight: " + errors + " errors. See Reports/SerenityPeaks/Phase2/editor-import-check.txt");
            if (errors > 0 && Application.isBatchMode)
                throw new InvalidOperationException("Phase 2 import or collision support failed.");
        }
    }
}
