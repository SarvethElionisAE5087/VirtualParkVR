using UnityEngine;

namespace SerenityPeaks
{
    /// <summary>One persistent source, distance fade, optional intermittent calls and shared call budget.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class ParkAmbientEmitter : MonoBehaviour
    {
        [SerializeField] Transform listener;
        [SerializeField] ParkInteractionCoordinator interactions;
        [SerializeField] AudioClip clip;
        [SerializeField] bool intermittent, duckDuringDialogue;
        [SerializeField, Range(0,1)] float level = .2f;
        [SerializeField] float nearDistance = 4, farDistance = 25;
        [SerializeField] Vector2 interval = new Vector2(12,25);
        AudioSource source;
        float nextCall;
        bool ownsSlot;
        static int callsPlaying;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetBudget() => callsPlaying = 0;
        void Awake() { source=GetComponent<AudioSource>(); source.playOnAwake=false; source.clip=clip; source.loop=!intermittent; source.volume=0; }
        void OnEnable() { nextCall=Time.time+Random.Range(2f,8f); }
        void Update()
        {
            if (!source || !clip || !listener) return;
            float distance=Vector3.Distance(listener.position,transform.position);
            float gain=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(nearDistance,farDistance,distance));
            bool dialogue=duckDuringDialogue && interactions && interactions.Active;
            source.volume=Mathf.MoveTowards(source.volume,level*gain*(dialogue?.15f:1),Time.deltaTime*.25f);
            if(ownsSlot&&!source.isPlaying) ReleaseSlot();
            if(!intermittent) {
                if(gain>.001f&&!source.isPlaying) { source.time=Random.Range(0,Mathf.Max(0,clip.length-.1f));source.Play(); }
                else if(gain<=.001f&&source.volume<.001f&&source.isPlaying)source.Stop();
            } else if(Time.time>=nextCall && !source.isPlaying) {
                nextCall=Time.time+Random.Range(Mathf.Max(1,interval.x),Mathf.Max(interval.x,interval.y));
                if(gain>.05f&&!dialogue&&callsPlaying<2) { callsPlaying++;ownsSlot=true;source.Play(); }
            }
        }
        void ReleaseSlot(){ if(ownsSlot){callsPlaying=Mathf.Max(0,callsPlaying-1);ownsSlot=false;} }
        void OnDisable(){if(source)source.Stop();ReleaseSlot();}
    }
}
