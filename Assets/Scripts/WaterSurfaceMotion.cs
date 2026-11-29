using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SerenityPeaks
{
    /// <summary>Adds subtle vertex motion to the waterfall sheet without a shader dependency.</summary>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class WaterSurfaceMotion : MonoBehaviour
    {
        public enum MotionAxis { VerticalSurface, HorizontalSurface }

        [SerializeField] MotionAxis motionAxis = MotionAxis.HorizontalSurface;
        [SerializeField, Min(0f)] float amplitude = 0.035f;
        [SerializeField, Min(0f)] float frequency = 1.4f;
        [SerializeField, Min(0f)] float speed = 1.1f;
        [SerializeField, Range(5f, 60f)] float updatesPerSecond = 30f;

        Mesh mesh;
        Vector3[] baseVertices;
        Vector3[] animatedVertices;
        float nextUpdate;

        void Awake()
        {
            var filter = GetComponent<MeshFilter>();
            if (filter.sharedMesh == null || !filter.sharedMesh.isReadable)
            {
                Debug.LogWarning("Water motion requires a readable mesh.", this);
                enabled = false;
                return;
            }
            mesh = filter.mesh;
            mesh.MarkDynamic();
            baseVertices = mesh.vertices;
            animatedVertices = new Vector3[baseVertices.Length];
            var bounds = mesh.bounds;
            bounds.Expand(amplitude * 2f + 0.02f);
            mesh.bounds = bounds;
        }

        void Update()
        {
            if (mesh == null || Time.time < nextUpdate)
                return;

            nextUpdate = Time.time + 1f / Mathf.Max(5f, updatesPerSecond);
            var time = Time.time * speed;
            for (var i = 0; i < baseVertices.Length; i++)
            {
                var vertex = baseVertices[i];
                var wave = Mathf.Sin((vertex.x + vertex.y * 0.35f) * frequency + time) * amplitude;
                if (motionAxis == MotionAxis.VerticalSurface)
                    vertex.z += wave;
                else
                    vertex.y += wave;
                animatedVertices[i] = vertex;
            }

            mesh.vertices = animatedVertices;
            mesh.RecalculateNormals();
        }

        void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }
    }
}
