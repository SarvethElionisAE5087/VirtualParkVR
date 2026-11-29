using UnityEngine;

namespace SerenityPeaks
{
    /// <summary>One bounded, world-space emitter; never moves the XR rig or changes park lighting.</summary>
    [DisallowMultipleComponent]
    public sealed class ParkDrizzleController : MonoBehaviour
    {
        public enum WeatherState { Clear, Drizzle, FadingOut }

        [SerializeField] Transform viewer;
        [SerializeField] ParticleSystem droplets;
        [Header("Occasional weather (seconds)")]
        [SerializeField] bool automaticWeather = true;
        [SerializeField] Vector2 checkInterval = new Vector2(30, 50);
        [SerializeField, Range(0, 1)] float drizzleProbability = .45f;
        [SerializeField] Vector2 duration = new Vector2(20, 32);
        [SerializeField, Min(1)] float minimumClearSeconds = 45;
        [SerializeField, Min(.1f)] float fadeInSeconds = 4;
        [SerializeField, Min(.1f)] float fadeOutSeconds = 6;
        [Header("Bounded particle effect")]
        [SerializeField, Range(0, 350)] float particlesPerSecond = 220;
        [SerializeField, Range(1, 8)] float fallSpeed = 4.5f;
        [SerializeField, Min(2)] float heightAboveViewer = 5;
        [Header("Optional dedicated, licensed rain loop")]
        [Tooltip("Leave empty until a rain recording is imported. Do not assign the river or wind source.")]
        [SerializeField] AudioSource rainAudio;
        [SerializeField, Range(0, .5f)] float rainVolume = .1f;

        System.Random random;
        float timer;
        Vector3 previousViewer;
        public WeatherState State { get; private set; }
        public float Intensity { get; private set; }
        public ParticleSystem Droplets => droplets;

        void Awake()
        {
            random = new System.Random(System.Environment.TickCount);
            if (!viewer || !droplets)
            {
                Debug.LogWarning("Park drizzle needs the existing camera and its particle system assigned.", this);
                enabled = false;
            }
        }

        void OnEnable()
        {
            if (!viewer || !droplets) return;
            previousViewer = viewer.position;
            droplets.transform.SetPositionAndRotation(viewer.position + Vector3.up * heightAboveViewer, Quaternion.identity);
            droplets.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            State = WeatherState.Clear;
            Intensity = 0;
            timer = Range(checkInterval);
            if (rainAudio) { rainAudio.playOnAwake = false; rainAudio.loop = true; rainAudio.volume = 0; rainAudio.Stop(); }
        }

        void Update()
        {
            if (!viewer || !droplets) return;
            float dt = Time.deltaTime;
            timer -= dt;
            if (State == WeatherState.Clear)
            {
                if (automaticWeather && timer <= 0)
                {
                    if (random.NextDouble() < drizzleProbability) StartDrizzle();
                    else timer = Range(checkInterval);
                }
            }
            else if (State == WeatherState.Drizzle)
            {
                Intensity = Mathf.MoveTowards(Intensity, 1, dt / Mathf.Max(.1f, fadeInSeconds));
                if (timer <= 0) ReturnToClear();
            }
            else
            {
                Intensity = Mathf.MoveTowards(Intensity, 0, dt / Mathf.Max(.1f, fadeOutSeconds));
                if (Intensity <= 0)
                {
                    droplets.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                    if (rainAudio) rainAudio.Stop();
                    State = WeatherState.Clear;
                    timer = minimumClearSeconds + Range(checkInterval);
                }
            }
            var emission = droplets.emission;
            emission.rateOverTime = particlesPerSecond * Intensity;
            if (rainAudio) rainAudio.volume = rainVolume * Intensity;
        }

        void LateUpdate()
        {
            if (!viewer || !droplets) return;
            // Existing drops remain in world space when walking or turning. Clear stale
            // drops on a long teleport instead of dragging a sheet of rain with the head.
            if ((viewer.position - previousViewer).sqrMagnitude > 144) droplets.Clear(false);
            droplets.transform.position = viewer.position + Vector3.up * heightAboveViewer;
            previousViewer = viewer.position;
        }

        [ContextMenu("Test - start drizzle (Play Mode)")]
        public void StartDrizzle()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || !viewer || !droplets) return;
            if (State == WeatherState.Drizzle) return;
            State = WeatherState.Drizzle;
            timer = Range(duration);
            var main = droplets.main;
            main.startSpeed = fallSpeed;
            // Keep the visible column tall enough when changing speed in the Inspector.
            main.startLifetime = Mathf.Min(5, (heightAboveViewer + 2) / Mathf.Max(1, fallSpeed));
            droplets.Play(false);
            if (rainAudio && rainAudio.clip && !rainAudio.isPlaying) rainAudio.Play();
        }

        [ContextMenu("Test - fade back to clear (Play Mode)")]
        public void ReturnToClear()
        {
            if (Application.isPlaying && State == WeatherState.Drizzle) State = WeatherState.FadingOut;
        }

        float Range(Vector2 range)
        {
            if (random == null) random = new System.Random(System.Environment.TickCount);
            float min = Mathf.Max(.1f, range.x), max = Mathf.Max(min, range.y);
            return Mathf.Lerp(min, max, (float)random.NextDouble());
        }

        void OnDisable()
        {
            if (droplets) droplets.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (rainAudio) { rainAudio.Stop(); rainAudio.volume = 0; }
            State = WeatherState.Clear;
            Intensity = 0;
        }
    }
}
