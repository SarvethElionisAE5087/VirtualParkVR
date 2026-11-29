using UnityEngine;

namespace SerenityPeaks
{
    public enum ParkVisitorActivity { Idle = 0, Sitting = 1, LookingAround = 2, Photograph = 3, Social = 4 }

    /// <summary>Optional humanoid animation bridge; existing stand-in idle remains usable without a rig.</summary>
    public sealed class ParkVisitorController : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] ParkHumanoidProfile profile;
        [SerializeField] ParkVisitorActivity activity;
        [SerializeField] Transform visualRoot;
        [SerializeField] Transform placeholderVisuals;
        [SerializeField] ParkVisitorIdle placeholderIdle;
        Transform viewer;
        Quaternion restRotation;
        bool returning;
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Talking = Animator.StringToHash("Talking");
        static readonly int Activity = Animator.StringToHash("Activity");
        static readonly int Greet = Animator.StringToHash("Greet");
        public bool InConversation => viewer != null;
        public bool HasHumanoid => animator != null && animator.avatar != null && animator.avatar.isValid &&
            animator.avatar.isHuman && animator.runtimeAnimatorController != null && profile != null &&
            animator.runtimeAnimatorController == profile.controller && profile.idle != null;
        public bool HasCompatibleRig => HasHumanoid || (profile != null && profile.matchingGenericRig &&
            animator != null && animator.avatar != null && animator.avatar.isValid && !animator.avatar.isHuman &&
            animator.runtimeAnimatorController == profile.controller && profile.controller != null && profile.idle != null);
        public bool CanWalk => HasCompatibleRig && profile.CanWalk;
        public float WalkSpeed => profile != null ? profile.walkSpeed : 0;

        void Awake()
        {
            if (visualRoot == null) visualRoot = transform;
            restRotation = visualRoot.rotation;
            if (!HasCompatibleRig) return;
            animator.applyRootMotion = false;
            animator.SetInteger(Activity, (int)activity);
        }

        void Update()
        {
            if (visualRoot == null) return;
            if (viewer != null)
            {
                var direction = Vector3.ProjectOnPlane(viewer.position - visualRoot.position, Vector3.up);
                if (direction.sqrMagnitude > .01f && activity != ParkVisitorActivity.Sitting)
                    visualRoot.rotation = Quaternion.RotateTowards(visualRoot.rotation,
                        Quaternion.LookRotation(direction), 100f * Time.deltaTime);
            }
            else if (returning)
            {
                visualRoot.rotation = Quaternion.RotateTowards(visualRoot.rotation, restRotation, 100f * Time.deltaTime);
                returning = Quaternion.Angle(visualRoot.rotation, restRotation) > .1f;
            }
        }

        public void BeginConversation(Transform player)
        {
            if (viewer != null) return;
            restRotation = visualRoot.rotation;
            viewer = player;
            returning = false;
            if (!HasCompatibleRig) return;
            animator.SetFloat(Speed, 0);
            if (activity == ParkVisitorActivity.Sitting) return;
            animator.SetBool(Talking, true);
            if (profile.waving != null && activity != ParkVisitorActivity.Sitting) animator.SetTrigger(Greet);
        }

        public void EndConversation()
        {
            viewer = null;
            returning = true;
            if (!HasCompatibleRig) return;
            animator.ResetTrigger(Greet);
            animator.SetBool(Talking, false);
            animator.SetInteger(Activity, (int)activity);
        }

        public void SetMovementSpeed(float metresPerSecond)
        {
            if (HasCompatibleRig) animator.SetFloat(Speed, metresPerSecond, .15f, Time.deltaTime);
        }
    }
}
