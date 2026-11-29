using UnityEngine;
using UnityEngine.AI;
namespace SerenityPeaks
{
    public sealed class ParkBallGame : MonoBehaviour
    {
        [SerializeField] ParkBall ball;
        [SerializeField] ParkChildActivity[] children;
        int turn,total;
        float resumeAt,unreachableSince=-1,nextCheck;
        [SerializeField,Min(5)] float stalledTurnRecoverySeconds=12;
        float stalledSince=-1;
        Vector3 lastApproachPosition;
        ParkChildActivity approachingChild;
        NavMeshPath recoveryPath;
        void Awake(){recoveryPath=new NavMeshPath();}
        public ParkBall Ball=>ball;
        public ParkChildActivity Current=>children!=null&&children.Length>1?children[turn%children.Length]:null;
        public ParkChildActivity Receiver=>children!=null&&children.Length>1?children[(turn+1)%children.Length]:null;
        public bool Paused=>!isActiveAndEnabled||!ball||ball.IsHeld||Time.time<resumeAt||!Current||!Receiver||!Current.isActiveAndEnabled||!Receiver.isActiveAndEnabled;
        public int TotalPasses=>total;
        public void Passed(ParkChildActivity child){if(child!=Current)return;turn++;total++;resumeAt=Time.time+(total%6==0?8:1.1f);}
        void Update(){
            if(!ball||Time.time<nextCheck)return;nextCheck=Time.time+.5f;
            bool reachable=Current&&NavMesh.SamplePosition(ball.transform.position,out var hit,.7f,NavMesh.AllAreas)&&
                NavMesh.CalculatePath(Current.transform.position,hit.position,NavMesh.AllAreas,recoveryPath)&&recoveryPath.status==NavMeshPathStatus.PathComplete;
            // A complete path to the ball centre does not guarantee room to stand
            // behind it for a pass. Recover a stationary, genuinely stalled turn,
            // but never interrupt a held ball, a scheduled rest, or a moving child.
            if(Paused||ball.Body.linearVelocity.magnitude>.3f||Current!=approachingChild||
                (Current && Vector3.Distance(Current.transform.position,lastApproachPosition)>.1f)){
                stalledSince=-1;approachingChild=Current;
                if(Current)lastApproachPosition=Current.transform.position;
            }else if(stalledSince<0)stalledSince=Time.time;
            else if(Time.time-stalledSince>stalledTurnRecoverySeconds){
                ball.RecoverLost();stalledSince=-1;unreachableSince=-1;return;
            }
            if(ball.IsHeld||ball.Body.linearVelocity.magnitude>.3f||reachable){unreachableSince=-1;return;}
            if(unreachableSince<0)unreachableSince=Time.time;
            if(Time.time-unreachableSince>8){ball.RecoverLost();unreachableSince=-1;}
        }
    }
}
