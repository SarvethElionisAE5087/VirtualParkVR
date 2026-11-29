using UnityEngine;

namespace SerenityPeaks
{
    [DisallowMultipleComponent]
    public sealed class ParkSeat : MonoBehaviour
    {
        [SerializeField] Transform eyeAnchor, bodyAnchor, exitAnchor;
        [SerializeField] Transform occupant;
        public Transform Eye => eyeAnchor;
        public Transform Body => bodyAnchor;
        public Transform Exit => exitAnchor;
        public Transform Occupant => occupant;
        public bool IsOccupied => occupant && occupant.gameObject.activeInHierarchy;
        public bool TryOccupy(Transform who)
        {
            if (!isActiveAndEnabled || !who || IsOccupied || !eyeAnchor || !bodyAnchor || !exitAnchor) return false;
            occupant = who;
            return true;
        }

        public void Release(Transform who)
        {
            if (occupant == who) occupant = null;
        }

        void OnDisable()
        {
            if (occupant && occupant.TryGetComponent<ParkSeatedPlayer>(out var player)) player.Stand();
        }
    }
}
