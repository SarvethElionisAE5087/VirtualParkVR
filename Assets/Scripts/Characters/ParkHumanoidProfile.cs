using UnityEngine;

namespace SerenityPeaks
{
    [CreateAssetMenu(menuName = "Serenity Peaks/Humanoid Profile", fileName = "ParkHumanoidProfile")]
    public sealed class ParkHumanoidProfile : ScriptableObject
    {
        public GameObject characterPrefab;
        public AnimationClip idle, walking, sitting, talking, waving, lookingAround, takingPhotographs;
        [Min(.1f)] public float walkSpeed = 1.1f;
        public RuntimeAnimatorController controller;
        [Tooltip("Only enable for a Generic rig whose animation binding paths were validated against this prefab.")]
        public bool matchingGenericRig;
        public bool CanWalk => characterPrefab != null && idle != null && walking != null && controller != null;
    }
}
