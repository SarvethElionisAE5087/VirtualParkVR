using UnityEngine;

namespace SerenityPeaks
{
    /// <summary>Uses the existing interaction coordinator and preserves legacy dialogue when no seat is configured.</summary>
    public sealed class BenchRestPoint : ParkInteractable
    {
        [Tooltip("Assign an NPC here when the bench is occupied. An active occupant prevents player use.")]
        [SerializeField] Transform occupant;
        [SerializeField] ParkSeat seat;
        [SerializeField] ParkSeatedPlayer player;
        public bool IsOccupied => (occupant != null && occupant.gameObject.activeInHierarchy) || (seat && seat.IsOccupied);
        public override bool UsesDialogue => !seat || !player;
        public override bool Available => !IsOccupied && (UsesDialogue ? base.Available : isActiveAndEnabled && player.CanMount);
        public override bool CanRemainActive => UsesDialogue ? base.CanRemainActive : player && player.CurrentSeat == seat;
        public override string Prompt => "Press E to Sit";
        public override string ActivePrompt => "Press E to Stand";
        public override string UnavailablePrompt => IsOccupied ? "Occupied" : string.Empty;
        public override bool Begin(Transform viewer) => UsesDialogue ? base.Begin(viewer) : player.TrySit(seat);
        public override void End() { if (!UsesDialogue && player.CurrentSeat == seat) player.Stand(); else base.End(); }
        public void SetOccupant(Transform value) => occupant = value;
    }
}
