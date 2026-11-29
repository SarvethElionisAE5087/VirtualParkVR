using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SerenityPeaks.EditorTools
{
    public static class SerenityDrizzleSetup
    {
        const string Folder = "Assets/SerenityPeaks/Stabilization/";
        [MenuItem("Serenity Peaks/Final presentation/Configure occasional drizzle")]
        public static void Run()
        {
            Phase6Authoring.Check();
            if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/SerenityPeaks", "Stabilization");
            // Tiny analytic soft droplet mask; no external art or runtime texture allocation.
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "DrizzleDrop.asset");
            if (!texture)
            {
                texture = new Texture2D(32, 64, TextureFormat.RGBA32, false) { name = "Soft drizzle drop", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[32 * 64];
                for (int y = 0; y < 64; y++) for (int x = 0; x < 32; x++)
                {
                    float u = (x + .5f) / 16 - 1, v = (y + .5f) / 32 - 1;
                    float alpha = Mathf.Exp(-u * u * 7) * Mathf.Pow(Mathf.Max(0, 1 - v * v), 2);
                    pixels[y * 32 + x] = new Color(.8f, .9f, .96f, alpha);
                }
                texture.SetPixels(pixels); texture.Apply(false, true);
                AssetDatabase.CreateAsset(texture, Folder + "DrizzleDrop.asset");
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Drizzle.mat");
            if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(material, Folder + "Drizzle.mat"); }
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", new Color(.83f, .92f, 1, .45f));
            material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 0);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0); material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetOverrideTag("RenderType", "Transparent"); material.renderQueue = 3000;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetFloat("_CameraFadingEnabled", 1); material.SetVector("_CameraFadeParams", new Vector4(.35f, 1 / .65f, 0, 0)); material.EnableKeyword("_FADING_ON");
            material.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(material);

            var root = Phase6Authoring.Child(Phase6Authoring.RootObject, "Weather - occasional drizzle");
            var child = Phase6Authoring.Child(root, "Fine droplets");
            var ps = Phase6Authoring.Get<ParticleSystem>(child.gameObject);
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = false; main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 1.56f; main.startSpeed = 4.5f; main.startSize = new ParticleSystem.MinMaxCurve(.009f, .016f);
            main.startColor = Color.white; main.maxParticles = 600; main.cullingMode = ParticleSystemCullingMode.Automatic;
            var shape = ps.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(14, 14, .3f); shape.rotation = new Vector3(90, 0, 0);
            var emission = ps.emission; emission.enabled = true; emission.rateOverTime = 0;
            var collision = ps.collision; collision.enabled = true; collision.type = ParticleSystemCollisionType.World; collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.quality = ParticleSystemCollisionQuality.Low; collision.collidesWith = 1; collision.enableDynamicColliders = false;
            collision.maxCollisionShapes = 32; collision.voxelSize = 1; collision.lifetimeLoss = 1; collision.sendCollisionMessages = false;
            var renderer = ps.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Stretch; renderer.lengthScale = 1; renderer.velocityScale = .025f;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false; renderer.lightProbeUsage = LightProbeUsage.Off; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.maxParticleSize = .025f;
            var weather = Phase6Authoring.Get<ParkDrizzleController>(root.gameObject);
            Phase6Authoring.Set(weather, "viewer", Camera.main.transform); Phase6Authoring.Set(weather, "droplets", ps);
            child.position = Camera.main.transform.position + Vector3.up * 5;
            Phase6Authoring.Save();
            Debug.Log("One bounded drizzle emitter saved. No rain recording is assigned; existing ambience preserved.");
        }
    }
}
