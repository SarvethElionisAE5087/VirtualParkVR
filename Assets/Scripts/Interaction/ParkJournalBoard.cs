using UnityEngine;
namespace SerenityPeaks {
 public sealed class ParkJournalBoard : ParkInteractable {
  [SerializeField] ParkActivityJournal journal;
  ParkDialogue runtimeDialogue;
  public override ParkDialogue Dialogue=>runtimeDialogue;
  public override bool Available=>isActiveAndEnabled&&journal;
  public override bool Begin(Transform viewer){if(!runtimeDialogue)runtimeDialogue=ScriptableObject.CreateInstance<ParkDialogue>();runtimeDialogue.title="Your park discoveries";runtimeDialogue.category="SERENITY PEAKS";runtimeDialogue.pages=journal.Pages();return base.Begin(viewer);}
  void OnDestroy(){if(runtimeDialogue)Destroy(runtimeDialogue);}
 }
}
