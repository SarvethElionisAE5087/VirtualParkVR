using UnityEngine;
using UnityEngine.AI;

namespace SerenityPeaks
{
    [RequireComponent(typeof(NavMeshAgent)),DisallowMultipleComponent]
    public sealed class ParkChildActivity : MonoBehaviour
    {
        public enum Activity { Rest, Explore, ApproachSwing, Mount, Swing, Dismount, ApproachBall, Pass }
        [SerializeField] Animator animator;
        [SerializeField] Transform viewer,home;
        [SerializeField] Transform[] wanderPoints;
        [SerializeField] ParkSeat swingSeat;
        [SerializeField] Transform swingBodyAnchor;
        [SerializeField] ParkBallGame game;
        [SerializeField] Transform leftFoot,rightFoot;
        [SerializeField] AudioSource activityAudio;
        [SerializeField] AudioClip[] footsteps;
        [SerializeField] AudioClip optionalReaction;
        static float nextGroupReaction;
        float nextFootstep;
        int stepPhase=-1;
        bool preferSwing=true;
        NavMeshAgent agent;
        ParkSwing swing;
        float nextDecision,nextPath,deadline,blend;
        Vector3 mountStart;
        Quaternion mountRotation;
        int wanderIndex;
        public Activity State {get;private set;}
        public int Passes {get;private set;}
        public int SwingRides {get;private set;}
        public float Travelled {get;private set;}
        Vector3 previous;
        public bool HasBallTurn => game && game.Current==this && !game.Paused;
        void Awake(){agent=GetComponent<NavMeshAgent>();swing=swingSeat?swingSeat.GetComponent<ParkSwing>():null;previous=transform.position;}
        void Start(){nextDecision=Time.time+1.5f+Mathf.Abs(transform.position.x%2);}
        void Update(){
            if(!animator||!agent)return;
            Travelled+=Vector3.Distance(previous,transform.position);previous=transform.position;
            if(State==Activity.Mount||State==Activity.Swing||State==Activity.Dismount){UpdateSeat();return;}
            if(!agent.enabled||!agent.isOnNavMesh)return;
            bool blocked=viewer&&Vector3.ProjectOnPlane(viewer.position-transform.position,Vector3.up).sqrMagnitude<.7f*.7f;
            agent.isStopped=blocked||State==Activity.Rest||State==Activity.Pass;
            animator.SetFloat("Speed",State==Activity.Pass?.55f:agent.velocity.magnitude,.13f,Time.deltaTime);
            PlayFootstep();
            if(blocked)return;
            if(State==Activity.ApproachSwing){
                if(!swingSeat||swingSeat.IsOccupied||Time.time>deadline){Rest(3);return;}
                if(Arrived()&&swingSeat.TryOccupy(transform)){preferSwing=false;agent.ResetPath();agent.enabled=false;State=Activity.Mount;blend=0;mountStart=transform.position;mountRotation=transform.rotation;animator.SetInteger("Activity",1);React();}
                return;
            }
            if(HasBallTurn && State!=Activity.Pass){ApproachBall();return;}
            if(State==Activity.ApproachBall&&!HasBallTurn){Rest(1);return;}
            if(State==Activity.Pass){
                if(!HasBallTurn||game.Ball.IsHeld){Rest(1);return;}
                var direction=game.Receiver.transform.position-game.Ball.transform.position;direction.y=0;
                if(direction.sqrMagnitude>.05f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),220*Time.deltaTime);
                float footDistance=Mathf.Min(Vector3.Distance(leftFoot.position,game.Ball.transform.position),Vector3.Distance(rightFoot.position,game.Ball.transform.position));
                float phase=animator.GetCurrentAnimatorStateInfo(0).normalizedTime%1;
                // Available motion is a walking footstep, not a dedicated kick. Release on its contact phase.
                if(Time.time>nextDecision && phase>.35f&&phase<.75f&&footDistance<.48f&&Vector3.Angle(transform.forward,direction)<18){
                    if(game.Ball.Pass(direction,Mathf.Clamp(direction.magnitude*.55f,1.4f,3.2f))){Passes++;React();game.Passed(this);Rest(1.2f);}return;
                }
                if(Time.time>deadline)State=Activity.ApproachBall;
                return;
            }
            if(State==Activity.Explore && (Arrived()||Time.time>deadline)){preferSwing=true;Rest(2.5f);return;}
            if(State==Activity.Rest && Time.time>=nextDecision){
                if(preferSwing&&swingSeat&&!swingSeat.IsOccupied&&swingBodyAnchor&&Go(swingSeat.Exit.position,.7f)){State=Activity.ApproachSwing;deadline=Time.time+14;return;}
                if(wanderPoints!=null&&wanderPoints.Length>0){var point=wanderPoints[wanderIndex++%wanderPoints.Length];if(point&&Go(point.position,1.5f)){State=Activity.Explore;deadline=Time.time+10;return;}}
                Rest(3);
            }
        }
        void ApproachBall(){
            if(game.Ball.IsHeld){Rest(1);return;}
            if(Time.time<nextPath)return;nextPath=Time.time+.3f;
            Vector3 ball=game.Ball.transform.position;var direction=game.Receiver.transform.position-ball;direction.y=0;
            if(direction.sqrMagnitude<.3f)direction=transform.forward;
            var goal=ball-direction.normalized*.34f;
            if(!NavMesh.SamplePosition(goal,out var sample,.6f,agent.areaMask)||Vector3.Distance(sample.position,goal)>.65f){Rest(1);return;}
            if(Vector3.ProjectOnPlane(transform.position-goal,Vector3.up).magnitude<.22f&&game.Ball.Body.linearVelocity.magnitude<1.4f){
                agent.ResetPath();State=Activity.Pass;nextDecision=Time.time+.22f;deadline=Time.time+2.8f;return;
            }
            if(Go(sample.position,Vector3.Distance(transform.position,goal)>2?1.5f:.55f)){State=Activity.ApproachBall;}
        }
        bool Go(Vector3 p,float speed){
            if(!NavMesh.SamplePosition(p,out var hit,.65f,agent.areaMask))return false;
            var path=new NavMeshPath();if(!agent.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
            agent.speed=speed;agent.isStopped=false;agent.SetPath(path);return true;
        }
        bool Arrived()=>!agent.pathPending&&agent.remainingDistance<=agent.stoppingDistance+.06f;
        void PlayFootstep(){
            if(!activityAudio||footsteps==null||footsteps.Length==0||agent.velocity.sqrMagnitude<.04f){stepPhase=-1;return;}
            int phase=Mathf.FloorToInt(animator.GetCurrentAnimatorStateInfo(0).normalizedTime*2);
            if(phase==stepPhase)return;stepPhase=phase;
            if(Time.time<nextFootstep||activityAudio.isPlaying)return;
            var clip=footsteps[Random.Range(0,footsteps.Length)];if(clip)activityAudio.PlayOneShot(clip,.2f);nextFootstep=Time.time+.25f;
        }
        void React(){if(!activityAudio||!optionalReaction||Time.time<nextGroupReaction)return;activityAudio.PlayOneShot(optionalReaction,.15f);nextGroupReaction=Time.time+Random.Range(9f,16f);}
        void Rest(float seconds){State=Activity.Rest;nextDecision=Time.time+seconds;if(agent.enabled&&agent.isOnNavMesh){agent.ResetPath();agent.isStopped=true;}animator.SetFloat("Speed",0);}
        void UpdateSeat(){
            if(!swingSeat||!swingBodyAnchor||!swingSeat.isActiveAndEnabled){Recover();return;}
            if(State==Activity.Mount){blend=Mathf.Clamp01(blend+Time.deltaTime/.8f);transform.SetPositionAndRotation(Vector3.Lerp(mountStart,swingBodyAnchor.position,Mathf.SmoothStep(0,1,blend)),Quaternion.Slerp(mountRotation,swingBodyAnchor.rotation,blend));if(blend>=1){State=Activity.Swing;deadline=Time.time+10;SwingRides++;}return;}
            if(State==Activity.Swing){transform.SetPositionAndRotation(swingBodyAnchor.position,swingBodyAnchor.rotation);if(Time.time>=deadline){swing.RequestStop();if(swing.AtRest){State=Activity.Dismount;blend=0;mountStart=transform.position;mountRotation=transform.rotation;}}return;}
            blend=Mathf.Clamp01(blend+Time.deltaTime/.8f);transform.SetPositionAndRotation(Vector3.Lerp(mountStart,swingSeat.Exit.position,Mathf.SmoothStep(0,1,blend)),Quaternion.Slerp(mountRotation,swingSeat.Exit.rotation,blend));
            if(blend>=1){swingSeat.Release(transform);animator.SetInteger("Activity",0);agent.enabled=true;agent.Warp(swingSeat.Exit.position);wanderIndex++;Rest(4);}
        }
        void Recover(){
            if(swing)swing.RequestStop();if(swingSeat)swingSeat.Release(transform);
            if(home)transform.SetPositionAndRotation(home.position,home.rotation);if(animator)animator.SetInteger("Activity",0);
            if(agent){agent.enabled=true;if(agent.isOnNavMesh)agent.Warp(transform.position);}State=Activity.Rest;nextDecision=Time.time+3;
        }
        void OnDisable(){if(swingSeat&&swingSeat.Occupant==transform)Recover();}
    }
}
