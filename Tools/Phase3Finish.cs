using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Phase3Finish
{
    public static string RepairMistMaterial()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != "Assets/VirtualPark_Main.unity") throw new InvalidOperationException("Wrong scene.");
        var renderer = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ParticleSystemRenderer>(true))
            .Single(r => r.name == "Waterfall spray mist");
        if (renderer.sharedMaterial != null) return "Existing mist material preserved.";
        const string folder = "Assets/SerenityPeaks/Phase3/Materials";
        Directory.CreateDirectory(folder);
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) throw new InvalidOperationException("URP particle shader unavailable.");
        var texture = new Texture2D(64, 64, TextureFormat.RGBA32, true) { name = "Soft spray alpha", wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[64 * 64];
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        {
            float radius = new Vector2((x + .5f) / 32f - 1f, (y + .5f) / 32f - 1f).magnitude;
            float alpha = Mathf.Pow(Mathf.Clamp01(1f - radius), 2f);
            pixels[y * 64 + x] = new Color(1, 1, 1, alpha);
        }
        texture.SetPixels(pixels); texture.Apply();
        AssetDatabase.CreateAsset(texture, folder + "/SoftSprayAlpha.asset");
        var material = new Material(shader) { name = "Waterfall spray mist", enableInstancing = true };
        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", new Color(.87f, .94f, 1, .22f));
        material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 0);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0); material.SetFloat("_Cull", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = 3000;
        material.SetOverrideTag("RenderType", "Transparent");
        AssetDatabase.CreateAsset(material, folder + "/WaterfallSpray.mat");
        renderer.sharedMaterial = material;
        EditorUtility.SetDirty(renderer);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "Assigned a soft alpha URP material to the existing waterfall mist renderer; saved the scene.";
    }
}
