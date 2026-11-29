using UnityEngine;

namespace SerenityPeaks
{
    /// <summary>Scrolls the existing URP Lit water textures without cloning or editing a shared material.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Renderer))]
    public sealed class RiverFlowSurface : MonoBehaviour
    {
        [SerializeField] Vector2 uvSpeed = new Vector2(0f, 0.045f);
        static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");
        Renderer target;
        MaterialPropertyBlock properties;
        Vector2 tiling;
        Vector2 initialOffset;
        Vector2 offset;

        void Awake()
        {
            target = GetComponent<Renderer>();
            if (target.sharedMaterial == null || !target.sharedMaterial.HasProperty("_BaseMap"))
            {
                Debug.LogWarning("River flow requires a material with a Base Map.", this);
                enabled = false;
                return;
            }
            properties = new MaterialPropertyBlock();
            tiling = target.sharedMaterial.GetTextureScale("_BaseMap");
            initialOffset = target.sharedMaterial.GetTextureOffset("_BaseMap");
        }

        void Update()
        {
            offset += uvSpeed * Time.deltaTime;
            offset.x = Mathf.Repeat(offset.x, 1f);
            offset.y = Mathf.Repeat(offset.y, 1f);
            target.GetPropertyBlock(properties);
            properties.SetVector(BaseMapST, new Vector4(tiling.x, tiling.y, initialOffset.x + offset.x, initialOffset.y + offset.y));
            target.SetPropertyBlock(properties);
        }

        void OnDisable()
        {
            if (target == null || properties == null) return;
            target.GetPropertyBlock(properties);
            properties.SetVector(BaseMapST, new Vector4(tiling.x, tiling.y, initialOffset.x, initialOffset.y));
            target.SetPropertyBlock(properties);
        }
    }
}
