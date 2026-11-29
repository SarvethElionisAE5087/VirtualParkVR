using UnityEngine;
namespace SerenityPeaks {
 /// <summary>Bounded decorative jets. A visitor requests a short display; flow always resumes.</summary>
 public sealed class ParkFountain : ParkInteractable {
  [SerializeField] LineRenderer[] jets;
  [SerializeField] ParkActivityJournal journal;
  float displayUntil, nextGeometry;
  public int Activations {get;private set;}
  public bool DisplayActive=>Time.time<displayUntil;
  public override bool Available=>isActiveAndEnabled&&jets!=null&&jets.Length>0;
  public override bool UsesDialogue=>false;
  public override string ActivePrompt=>"Enjoy the water display  •  E to repeat  •  Esc to leave";
  public override bool Begin(Transform viewer){Activate();return true;}
  public override void PrimaryAction(){Activate();}
  void Activate(){displayUntil=Time.time+12;Activations++;if(journal)journal.Complete("fountain-control");}
  void Update(){if(Time.time<nextGeometry)return;nextGeometry=Time.time+.033f;
   for(int j=0;j<jets.Length;j++){var line=jets[j];if(!line)continue;float angle=j*Mathf.PI*2/jets.Length;float lift=DisplayActive?1.9f+.22f*Mathf.Sin(Time.time*1.4f+j):1.25f;for(int i=0;i<line.positionCount;i++){float t=i/(float)(line.positionCount-1);float radius=Mathf.Lerp(2.3f,.4f,t);line.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,.52f+4*lift*t*(1-t),Mathf.Sin(angle)*radius));}}
  }
  protected override void OnDisable(){displayUntil=0;base.OnDisable();}
 }
}
