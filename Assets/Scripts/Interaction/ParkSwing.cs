using UnityEngine;

namespace SerenityPeaks
{
    [RequireComponent(typeof(Rigidbody)),DisallowMultipleComponent]
    public sealed class ParkSwing : MonoBehaviour
    {
        [SerializeField] ParkSeat seat;
        [SerializeField,Range(3,18)] float maximumAngle=12;
        [SerializeField,Min(2)] float period=3.4f;
        [SerializeField] AudioSource creakSource;
        [SerializeField] AudioClip creakClip;
        Rigidbody pivot;
        Quaternion rest;
        Transform previousOccupant;
        float amplitude,phase,lastSound;
        bool stopping;
        public float Angle {get;private set;}
        public bool AtRest => amplitude<.1f;
        void Awake(){pivot=GetComponent<Rigidbody>();pivot.isKinematic=true;rest=transform.localRotation;}
        public void RequestStop()=>stopping=true;
        void FixedUpdate(){
            if(seat && seat.Occupant!=previousOccupant){previousOccupant=seat.Occupant;stopping=false;}
            float target=seat&&seat.IsOccupied&&!stopping?maximumAngle:0;
            amplitude=Mathf.MoveTowards(amplitude,target,5*Time.fixedDeltaTime);
            phase+=Time.fixedDeltaTime*2*Mathf.PI/period;
            Angle=Mathf.Sin(phase)*amplitude;
            var rotation=rest*Quaternion.Euler(Angle,0,0);
            pivot.MoveRotation(transform.parent?transform.parent.rotation*rotation:rotation);
            if(creakSource&&creakClip&&amplitude>3&&Mathf.Abs(Mathf.Sin(phase))>.98f&&Time.time-lastSound>period*.4f){creakSource.PlayOneShot(creakClip,.12f);lastSound=Time.time;}
        }
        void OnDisable(){if(pivot)pivot.rotation=transform.parent?transform.parent.rotation*rest:rest;amplitude=0;Angle=0;}
    }
}
