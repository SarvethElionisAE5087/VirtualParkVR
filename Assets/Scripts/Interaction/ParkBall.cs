using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Filtering;

namespace SerenityPeaks
{
    [RequireComponent(typeof(Rigidbody),typeof(SphereCollider),typeof(XRGrabInteractable))]
    public sealed class ParkBall : ParkInteractable, IXRSelectFilter
    {
        [SerializeField] ParkSeatedPlayer player;
        [SerializeField] Transform resetPoint;
        [SerializeField] Vector3 playableCenter=new Vector3(17,1,-29);
        [SerializeField] Vector3 playableSize=new Vector3(18,6,15);
        [SerializeField] AudioSource impactSource;
        [SerializeField] AudioClip impactClip;
        Rigidbody ball;
        XRGrabInteractable grab;
        Transform holder;
        bool desktop,entering,closing;
        float lostSince=-1,lastImpact;
        readonly RaycastHit[] hits=new RaycastHit[24];
        public Rigidbody Body => ball;
        public bool IsHeld => desktop || (grab&&grab.isSelected);
        public int ResetCount {get;private set;}
        public int ImpactCount {get;private set;}
        public override bool UsesDialogue => false;
        public override bool Available => isActiveAndEnabled && player && player.CanMount && !desktop && (!grab || !grab.isSelected || entering);
        public override bool CanRemainActive => isActiveAndEnabled && IsHeld;
        public override string ActivePrompt => "Release  •  Left mouse: throw  •  Esc: drop";
        public bool canProcess => isActiveAndEnabled;
        public bool Process(IXRSelectInteractor interactor,IXRSelectInteractable interactable) =>
            !desktop && player && player.CanMount && Coordinator && (!Coordinator.Active || Coordinator.Active==this);
        protected override void OnEnable(){
            ball=GetComponent<Rigidbody>();grab=GetComponent<XRGrabInteractable>();base.OnEnable();
            if(Application.isPlaying)grab.enabled=true;
            grab.selectFilters.Add(this);grab.selectExited.AddListener(OnReleased);
        }
        protected override void OnDisable(){
            base.OnDisable();End();if(grab){grab.selectFilters.Remove(this);grab.selectExited.RemoveListener(OnReleased);}
            if(Application.isPlaying&&grab)grab.enabled=false;
        }
        protected override void OnSelected(SelectEnterEventArgs args){
            entering=true;bool accepted=RequestInteraction();entering=false;
            if(!accepted && grab.interactionManager)grab.interactionManager.SelectExit(args.interactorObject,grab);
        }
        void OnReleased(SelectExitEventArgs args){if(!closing && Coordinator && Coordinator.Active==this)Coordinator.Close();}
        public override bool Begin(Transform viewer){
            if(grab.isSelected)return true;
            holder=viewer;desktop=true;grab.enabled=false;ball.linearVelocity=Vector3.zero;ball.angularVelocity=Vector3.zero;ball.isKinematic=true;lostSince=-1;return true;
        }
        public override void End(){
            if(closing)return;closing=true;
            if(desktop){desktop=false;holder=null;ball.isKinematic=false;ball.linearVelocity=Vector3.zero;grab.enabled=isActiveAndEnabled;}
            if(grab && grab.isSelected && grab.interactionManager){while(grab.interactorsSelecting.Count>0)grab.interactionManager.SelectExit(grab.interactorsSelecting[0],grab);}
            closing=false;
        }
        public override void SecondaryAction(){
            if(!desktop || !holder)return;
            Vector3 velocity=holder.forward*4.2f+Vector3.up*1.1f;
            Coordinator.Close();ball.linearVelocity=velocity;
        }
        public bool Pass(Vector3 direction,float speed){
            if(IsHeld||ball.isKinematic)return false;
            direction.y=0;if(direction.sqrMagnitude<.01f)return false;
            ball.linearVelocity=direction.normalized*Mathf.Clamp(speed,.5f,4f)+Vector3.up*.12f;
            if(impactSource&&impactClip&&Time.time-lastImpact>.12f){impactSource.PlayOneShot(impactClip,.12f);lastImpact=Time.time;}
            return true;
        }
        public void RecoverLost(){if(IsHeld||!resetPoint)return;ball.position=resetPoint.position;ball.linearVelocity=Vector3.zero;ball.angularVelocity=Vector3.zero;lostSince=-1;ResetCount++;}
        void FixedUpdate(){
            if(desktop){
                if(!holder){if(Coordinator)Coordinator.Close();return;}
                var from=holder.position;var desired=from+holder.forward*.8f-holder.up*.28f;var delta=desired-from;float distance=delta.magnitude;
                int count=Physics.SphereCastNonAlloc(from,.13f,delta.normalized,hits,distance,~0,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++){var t=hits[i].transform;if(t==transform||t.IsChildOf(player.transform))continue;distance=Mathf.Min(distance,Mathf.Max(.2f,hits[i].distance-.025f));}
                ball.MovePosition(Vector3.MoveTowards(ball.position,from+delta.normalized*distance,4*Time.fixedDeltaTime));return;
            }
            if(IsHeld)return;
            if(!ball.isKinematic){ball.linearVelocity=Vector3.ClampMagnitude(ball.linearVelocity,7);ball.angularVelocity=Vector3.ClampMagnitude(ball.angularVelocity,35);}
            var bounds=new Bounds(playableCenter,playableSize);
            if(bounds.Contains(ball.position)){lostSince=-1;return;}
            if(lostSince<0)lostSince=Time.time;
            if(resetPoint && Time.time-lostSince>2)RecoverLost();
        }
        void OnCollisionEnter(Collision collision){
            float speed=collision.relativeVelocity.magnitude;if(speed<.55f||Time.time-lastImpact<.12f)return;
            lastImpact=Time.time;ImpactCount++;
            if(impactSource&&impactClip)impactSource.PlayOneShot(impactClip,Mathf.Clamp(speed*.1f,.05f,.38f));
        }
    }
}
