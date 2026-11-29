using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SerenityPeaks
{
    /// <summary>Fades the waterfall ambience using the tracked listener, including room-scale movement.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class WaterfallAudioProximity : MonoBehaviour
    {
        [SerializeField] Transform listener;
        [SerializeField, Min(1f)] float audibleDistance = 48f;
        [SerializeField, Range(0f, 1f)] float maximumVolume = 0.8f;
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.6f;

        AudioSource source;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            // Older scenes assigned the Origin itself; follow its tracked camera instead.
            var origin = listener != null ? listener.GetComponent<Unity.XR.CoreUtils.XROrigin>() : null;
            if (origin != null && origin.Camera != null)
                listener = origin.Camera.transform;
            if (listener == null)
            {
                var audioListener = FindAnyObjectByType<AudioListener>();
                if (audioListener != null)
                    listener = audioListener.transform;
            }
            source.volume = 0f;
            if (source.clip == null)
                Debug.LogWarning("Waterfall ambience has no clip assigned.", this);
        }

        void Update()
        {
            if (source == null)
                return;

            var distance = listener != null ? Vector3.Distance(listener.position, transform.position) : audibleDistance;
            var proximity = Mathf.Clamp01(1f - distance / Mathf.Max(1f, audibleDistance));
            var target = maximumVolume * proximity * proximity;
            source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));
        }
    }
}
