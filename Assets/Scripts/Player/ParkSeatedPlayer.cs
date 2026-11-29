using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;

namespace SerenityPeaks
{
    /// <summary>Moves only the existing Origin. Tracking remains live; the mounting head offset is fixed.</summary>
    [DefaultExecutionOrder(80), DisallowMultipleComponent]
    public sealed class ParkSeatedPlayer : MonoBehaviour
    {
        [SerializeField] XROrigin origin;
        [SerializeField] CharacterController character;
        [SerializeField] ParkFirstPersonBody body;
        [SerializeField] ParkPlayerFootsteps footsteps;
        [SerializeField, Min(.2f)] float transitionSeconds = .55f;
        [Header("Fall recovery")]
        [Tooltip("A designated safe return point on the entrance trail. The tracked camera remains a child of the Origin.")]
        [SerializeField] Transform recoverySpawn;
        [Tooltip("Only recover below the lowest authored park terrain. Normal lower paths remain above this value.")]
        [SerializeField] float recoveryBelowWorldY = -8f;
        LocomotionProvider[] providers;
        bool[] providerEnabled;
        bool characterEnabled, footstepsEnabled, locked, leaving, waitingForRest;
        ParkSwing swing;
        Vector3 headOffset,start,exitPosition;
        Quaternion startRotation,targetRotation;
        float transition;
        GravityProvider gravity;
        Vector3 fallbackRecoveryPosition;
        Quaternion fallbackRecoveryRotation;
        ParkSeat seat;
        public ParkSeat CurrentSeat => seat;
        public bool IsTransitioning => locked && (leaving || waitingForRest || transition<1);
        public bool CanMount => isActiveAndEnabled && !locked && origin && origin.Camera;
        void Awake()
        {
            if (!origin) origin = GetComponent<XROrigin>();
            if (!character && origin) character = origin.GetComponent<CharacterController>();
            if (!footsteps && origin) footsteps = origin.GetComponent<ParkPlayerFootsteps>();
            providers = GetComponentsInChildren<LocomotionProvider>(true);
            providerEnabled = new bool[providers.Length];
            gravity = GetComponentInChildren<GravityProvider>(true);
            fallbackRecoveryPosition = transform.position;
            fallbackRecoveryRotation = transform.rotation;
        }

        void LateUpdate()
        {
            if (!locked)
            {
                if (origin && origin.transform.position.y < recoveryBelowWorldY)
                    RecoverToSafeSpawn();
                return;
            }
            if (!leaving && (!seat || !seat.isActiveAndEnabled)) Stand();
            if (waitingForRest && (!swing || swing.AtRest)) BeginLeave();
            transition = Mathf.Clamp01(transition + Time.unscaledDeltaTime / transitionSeconds);
            float t = Mathf.SmoothStep(0, 1, transition);
            if (leaving)
            {
                transform.position = Vector3.Lerp(start, exitPosition, t);
                if (transition >= 1) Restore();
                return;
            }
            transform.rotation = Quaternion.Slerp(startRotation, targetRotation, t);
            var destination = seat.Eye.position - transform.TransformVector(headOffset);
            transform.position = Vector3.Lerp(start, destination, t);
        }

        void RecoverToSafeSpawn()
        {
            if (!origin) return;
            Vector3 position = recoverySpawn ? recoverySpawn.position : fallbackRecoveryPosition;
            Quaternion rotation = recoverySpawn ? recoverySpawn.rotation : fallbackRecoveryRotation;
            bool restoreController = character && character.enabled;
            if (restoreController) character.enabled = false;
            origin.transform.SetPositionAndRotation(position, rotation);
            if (restoreController) character.enabled = true;
            if (gravity) gravity.ResetFallForce();
            Debug.Log("Park player fall recovery activated at " + position, this);
        }

        public bool TrySit(ParkSeat target)
        {
            if (!CanMount || !target || !target.Eye || !target.Body || !target.Exit || !target.TryOccupy(transform)) return false;
            seat = target;
            locked = true;
            leaving = false;
            transition = 0;
            swing = target.GetComponent<ParkSwing>();
            waitingForRest = false;
            start = transform.position;
            startRotation = transform.rotation;
            Vector3 facing = Vector3.ProjectOnPlane(target.Eye.forward, Vector3.up).normalized;
            if (facing.sqrMagnitude < .001f) facing = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 headForward = Vector3.ProjectOnPlane(origin.Camera.transform.forward, Vector3.up).normalized;
            targetRotation = Quaternion.AngleAxis(Vector3.SignedAngle(headForward, facing, Vector3.up), Vector3.up) * startRotation;
            headOffset = transform.InverseTransformPoint(origin.Camera.transform.position);
            exitPosition = target.Exit.position;
            for (int i = 0; i < providers.Length; i++)
            {
                providerEnabled[i] = providers[i] && providers[i].enabled;
                if (providers[i]) providers[i].enabled = false;
            }
            if (character) { characterEnabled = character.enabled; character.enabled = false; }
            if (footsteps) { footstepsEnabled = footsteps.enabled; footsteps.enabled = false; }
            if (body) body.SetSeat(target.Body);
            return true;
        }

        public void Stand()
        {
            if (!locked || leaving) return;
            if (swing && !swing.AtRest) { swing.RequestStop(); waitingForRest = true; return; }
            BeginLeave();
        }

        void BeginLeave()
        {
            waitingForRest = false;
            if (seat && seat.Exit) exitPosition = seat.Exit.position;
            leaving = true;
            transition = 0;
            start = transform.position;
            startRotation = transform.rotation;
            // Place the tracked floor below the head at the safe exit, including room-scale offsets.
            var horizontal = transform.TransformVector(headOffset);
            horizontal.y = 0;
            exitPosition -= horizontal;
            if (body) body.SetSeat(null);
        }

        void Restore()
        {
            if (seat) seat.Release(transform);
            seat = null;
            swing = null;
            locked = false;
            leaving = false;
            waitingForRest = false;
            if (body) body.SetSeat(null);
            for (int i = 0; i < providers.Length; i++) if (providers[i]) providers[i].enabled = providerEnabled[i];
            if (character) character.enabled = characterEnabled;
            if (footsteps) footsteps.enabled = footstepsEnabled;
        }

        void OnDisable()
        {
            if (!locked) return;
            if (swing) swing.RequestStop();
            if (!leaving) BeginLeave();
            transform.position = exitPosition;
            Restore();
        }
    }
}
