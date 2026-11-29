using System;using System.Collections.Generic;using System.Linq;using TMPro;using UnityEngine;
namespace SerenityPeaks {
 /// <summary>Session discoveries. Visits and real interactions have separate completion conditions.</summary>
 public sealed class ParkActivityJournal : MonoBehaviour {
  [Serializable] public sealed class Activity {public string id,title;[TextArea]public string instructions;public Transform location;public float radius=3;public bool visit;}
  [SerializeField] Transform viewer;
  [SerializeField] ParkBall ball;
  [SerializeField] ParkSeatedPlayer seated;
  [SerializeField] ParkInteractionCoordinator coordinator;
  [SerializeField] Activity[] activities=Array.Empty<Activity>();
  [SerializeField] TMP_Text toast;
  readonly HashSet<string> completed=new HashSet<string>();
  float nextCheck,toastUntil,seatedSince=-1;
  public int CompletedCount=>completed.Count;
  public IReadOnlyList<Activity> Activities=>activities;
  public bool IsComplete(string id)=>completed.Contains(id);
  public void Complete(string id){var a=activities.FirstOrDefault(x=>x.id==id);if(a==null||!completed.Add(id))return;toastUntil=Time.time+3.5f;if(toast){toast.text="<b>Discovered</b>  "+a.title;toast.gameObject.SetActive(true);}}
  void Update(){
   if(toast){bool show=Time.time<toastUntil&&(!coordinator||!coordinator.Active);toast.gameObject.SetActive(show);if(show&&viewer)toast.transform.parent.SetPositionAndRotation(viewer.position+viewer.forward*1.8f+viewer.up*.48f,viewer.rotation);}
   if(!viewer||Time.time<nextCheck)return;nextCheck=Time.time+.2f;
   foreach(var a in activities)if(a.visit&&a.location&&!completed.Contains(a.id)){var d=viewer.position-a.location.position;if(Mathf.Abs(d.y)<2.5f&&new Vector2(d.x,d.z).sqrMagnitude<a.radius*a.radius)Complete(a.id);}
   if(ball&&ball.IsHeld)Complete("playground");
   bool riding=seated&&seated.CurrentSeat&&seated.CurrentSeat.GetComponent<ParkSwing>()&&!seated.IsTransitioning;
   if(!riding)seatedSince=-1;else if(seatedSince<0)seatedSince=Time.time;else if(Time.time-seatedSince>1)Complete("playground");
  }
  public ParkDialogue.Page[] Pages(){return activities.Select(a=>new ParkDialogue.Page{heading=(IsComplete(a.id)?"COMPLETED  •  ":"TO DISCOVER  •  ")+a.title,body=a.instructions+"\n\n"+CompletedCount+" / "+activities.Length+" activities completed this visit."}).ToArray();}
  void OnDisable(){if(toast)toast.gameObject.SetActive(false);}
 }
}
