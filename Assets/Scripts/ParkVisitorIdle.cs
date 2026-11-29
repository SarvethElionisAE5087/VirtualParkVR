using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SerenityPeaks
{
    /// <summary>Gentle procedural idle movement for temporary visitor stand-ins.</summary>
    public sealed class ParkVisitorIdle : MonoBehaviour
    {
        [SerializeField] Transform head;
        [SerializeField] Transform leftArm;
        [SerializeField] Transform rightArm;
        [SerializeField, Min(0f)] float swayDegrees = 2.5f;

        Quaternion headStart;
        Quaternion leftStart;
        Quaternion rightStart;
        float phase;

        void Awake()
        {
            if (head != null) headStart = head.localRotation;
            if (leftArm != null) leftStart = leftArm.localRotation;
            if (rightArm != null) rightStart = rightArm.localRotation;
            phase = UnityEngine.Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            var sway = Mathf.Sin(Time.time * 0.8f + phase) * swayDegrees;
            var armSway = Mathf.Sin(Time.time * 0.55f + phase) * swayDegrees * 0.55f;
            if (head != null) head.localRotation = headStart * Quaternion.Euler(0f, sway, sway * 0.45f);
            if (leftArm != null) leftArm.localRotation = leftStart * Quaternion.Euler(0f, 0f, armSway);
            if (rightArm != null) rightArm.localRotation = rightStart * Quaternion.Euler(0f, 0f, -armSway);
        }
    }
}
