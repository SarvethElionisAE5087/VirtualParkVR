using UnityEngine;

namespace SerenityPeaks
{
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class ParkPlayerFootsteps : MonoBehaviour
    {
        [SerializeField] Transform trackedHead;
        [SerializeField] Collider[] groundSurfaces, timberSurfaces;
        [SerializeField] AudioClip[] gravel, timber;
        [SerializeField, Min(.2f)] float stride=.65f;
        AudioSource source;
        Vector3 last;
        float travelled, lastStep, lastMotion;
        int variant;
        public int StepsPlayed { get; private set; }
        public bool LastStepOnTimber { get; private set; }
        void Awake(){source=GetComponent<AudioSource>();source.playOnAwake=false;source.loop=false;}
        void OnEnable(){if(trackedHead)last=trackedHead.position;travelled=0;}
        void Update()
        {
            if(!trackedHead)return;
            var now=trackedHead.position;float distance=Vector3.ProjectOnPlane(now-last,Vector3.up).magnitude;last=now;
            // Discard teleports, tracking resets and stationary tracking jitter.
            if(distance>.35f || Time.deltaTime<=0){travelled=0;return;}
            if(distance/Time.deltaTime<.12f){if(Time.time-lastMotion>.18f)travelled=0;return;}
            lastMotion=Time.time;
            var ray=new Ray(now+Vector3.up*.1f,Vector3.down);Collider surface=null;float nearest=3;
            foreach(var c in groundSurfaces)if(c&&c.enabled&&c.Raycast(ray,out var hit,2.3f)&&hit.distance<nearest&&hit.normal.y>.7f){surface=c;nearest=hit.distance;}
            if(!surface||nearest<.7f||nearest>2.1f){travelled=0;return;}
            travelled+=distance;
            if(travelled<stride||Time.time-lastStep<.28f||source.isPlaying)return;
            bool wood=false;foreach(var c in timberSurfaces)if(c==surface){wood=true;break;}
            var clips=wood?timber:gravel;
            if(clips==null||clips.Length==0)return;
            var clip=clips[variant++%clips.Length];if(!clip)return;
            source.pitch=Random.Range(.96f,1.04f);source.clip=clip;source.Play();
            travelled=0;lastStep=Time.time;StepsPlayed++;LastStepOnTimber=wood;
        }
        void OnDisable(){if(source)source.Stop();travelled=0;}
    }
}
