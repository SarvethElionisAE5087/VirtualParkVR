using UnityEngine;
namespace SerenityPeaks {
 /// <summary>Small bounded flights between authored flower heads, with quiet rests and near-player retreat.</summary>
 public sealed class ParkButterfly : MonoBehaviour {
  [SerializeField] Transform[] flowers;
  [SerializeField] Transform viewer;
  [SerializeField] Animator animator;
  [SerializeField] ParkActivityJournal journal;
  [SerializeField] float speed=.4f;
  Vector3 from,to;float travel,elapsed,pauseUntil,decisionAfter,observed;int flower;
  public bool Resting{get;private set;}
  public int Flights{get;private set;}
  public int Retreats{get;private set;}
  public float Travelled{get;private set;}
  readonly RaycastHit[] hits=new RaycastHit[8];
  void Start(){if(flowers==null||flowers.Length<2||!animator){enabled=false;return;}flower=Random.Range(0,flowers.Length);transform.position=flowers[flower].position;Rest();pauseUntil=Time.time+Random.Range(.4f,3);}
  void Rest(){Resting=true;pauseUntil=Time.time+Random.Range(2.5f,6);animator.Play("Rest",0,0);}
  void Fly(bool retreat){int next=(flower+Random.Range(1,flowers.Length))%flowers.Length;var candidate=flowers[next].position;var start=transform.position;var high=(start+candidate)*.5f+Vector3.up*.65f;
   // Reject obstructed arcs instead of cutting through nearby benches, trees or terrain.
   if(Physics.Linecast(start+Vector3.up*.08f,high,out _,~0,QueryTriggerInteraction.Ignore)||Physics.Linecast(high,candidate+Vector3.up*.08f,out _,~0,QueryTriggerInteraction.Ignore)){pauseUntil=Time.time+1;return;}
   flower=next;from=start;to=candidate;travel=Mathf.Max(1.5f,Vector3.Distance(from,to)/speed);elapsed=0;Resting=false;Flights++;if(retreat)Retreats++;animator.Play("Flight",0,Random.value);
  }
  void Update(){
   if(!viewer)return;
   if(Time.time>=decisionAfter){decisionAfter=Time.time+.2f;bool close=Vector3.Distance(viewer.position,transform.position)<.7f;if((Resting&&Time.time>=pauseUntil)||close&&(Resting||elapsed>1))Fly(close);
    var delta=transform.position-viewer.position;bool visible=delta.magnitude<4.5f&&delta.magnitude>.7f&&Vector3.Dot(viewer.forward,delta.normalized)>.92f;
    if(visible){int count=Physics.RaycastNonAlloc(viewer.position,delta.normalized,hits,Mathf.Max(0,delta.magnitude-.08f),~0,QueryTriggerInteraction.Ignore);for(int i=0;i<count;i++)if(!hits[i].transform.IsChildOf(viewer.root)&&!hits[i].transform.IsChildOf(transform)){visible=false;break;}}
    observed=visible?observed+.2f:0;if(observed>=2&&journal)journal.Complete("butterflies");
   }
   if(Resting)return;elapsed+=Time.deltaTime;float t=Mathf.Clamp01(elapsed/travel);var p=Vector3.Lerp(from,to,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.65f+Mathf.Sin(t*Mathf.PI)*Mathf.Sin(Time.time*8)*.055f);var deltaMove=p-transform.position;
   if(Physics.Linecast(transform.position,p,out _,~0,QueryTriggerInteraction.Ignore)){Rest();pauseUntil=Time.time+.4f;return;}
   Travelled+=deltaMove.magnitude;transform.position=p;var facing=Vector3.ProjectOnPlane(to-from,Vector3.up);if(facing.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(facing),120*Time.deltaTime);if(t>=1)Rest();
  }
 }
}
