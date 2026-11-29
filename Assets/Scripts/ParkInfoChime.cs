using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SerenityPeaks
{
    /// <summary>Gives the entrance map's XR interactable a small audible and visual response.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class ParkInfoChime : MonoBehaviour
    {
        [SerializeField] Renderer feedbackRenderer;
        [SerializeField] Color glowColor = new Color(0.98f, 0.68f, 0.22f);
        [SerializeField] bool respondToXRSelection = true;

        XRSimpleInteractable interactable;
        AudioSource source;
        AudioClip chime;
        Material runtimeMaterial;
        Color originalEmission;
        float glow;
        float nextChimeTime;

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            source = GetComponent<AudioSource>();
            if (source == null)
                source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.minDistance = 1f;
            source.maxDistance = 8f;
            source.rolloffMode = AudioRolloffMode.Linear;
            chime = CreateChime();

            if (feedbackRenderer != null)
            {
                runtimeMaterial = feedbackRenderer.material;
                runtimeMaterial.EnableKeyword("_EMISSION");
                originalEmission = runtimeMaterial.GetColor("_EmissionColor");
            }
        }

        void OnEnable()
        {
            if (interactable == null)
                interactable = GetComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(OnSelected);
        }

        void OnDisable()
        {
            if (interactable != null)
                interactable.selectEntered.RemoveListener(OnSelected);
        }

        void Update()
        {
            if (runtimeMaterial == null)
                return;
            glow = Mathf.MoveTowards(glow, 0f, Time.deltaTime * 2.5f);
            runtimeMaterial.SetColor("_EmissionColor", originalEmission + glowColor * glow);
        }

        void OnSelected(SelectEnterEventArgs _)
        {
            if (respondToXRSelection) PlayFeedback();
        }

        public void PlayFeedback()
        {
            if (Time.unscaledTime < nextChimeTime)
                return;
            nextChimeTime = Time.unscaledTime + 0.8f;
            if (source != null && chime != null)
                source.PlayOneShot(chime, 0.8f);
            glow = 1.5f;
        }

        public void StopFeedback()
        {
            if (source != null) source.Stop();
            glow = 0f;
        }

        void OnDestroy()
        {
            if (chime != null) Destroy(chime);
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }

        static AudioClip CreateChime()
        {
            const int sampleRate = 22050;
            const float duration = 0.72f;
            var samples = new float[Mathf.CeilToInt(sampleRate * duration)];
            var frequencies = new[] { 659.25f, 783.99f, 987.77f };
            for (var i = 0; i < samples.Length; i++)
            {
                var t = i / (float)sampleRate;
                var envelope = Mathf.Exp(-4.7f * t) * Mathf.Clamp01((duration - t) * 10f);
                var tone = Mathf.Sin(2f * Mathf.PI * frequencies[0] * t)
                           + 0.55f * Mathf.Sin(2f * Mathf.PI * frequencies[1] * t)
                           + 0.25f * Mathf.Sin(2f * Mathf.PI * frequencies[2] * t);
                samples[i] = tone * envelope * 0.16f;
            }

            var clip = AudioClip.Create("Serenity Peaks Welcome Chime", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
