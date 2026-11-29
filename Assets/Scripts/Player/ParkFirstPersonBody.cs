using UnityEngine;

namespace SerenityPeaks
{
    /// <summary>Visual follower only. Never writes to the tracked camera or XR Origin.</summary>
    [DefaultExecutionOrder(100),DisallowMultipleComponent]
    public sealed class ParkFirstPersonBody : MonoBehaviour
    {
        [SerializeField] Transform head;
        [SerializeField] Animator animator;
        [SerializeField] Collider[] groundSurfaces;
        [SerializeField] Renderer bodyRenderer;
        Vector3 previous;
        Transform seatAnchor;
        public void SetSeat(Transform anchor) { seatAnchor=anchor; if(animator) animator.SetInteger("Activity",anchor?1:0); }
        static readonly int Speed=Animator.StringToHash("Speed");
        void OnEnable(){if(head)previous=head.position;}
        void LateUpdate()
        {
            if(!head||!animator)return;
            if(seatAnchor){ transform.SetPositionAndRotation(seatAnchor.position,seatAnchor.rotation);animator.SetFloat(Speed,0);if(bodyRenderer)bodyRenderer.enabled=true;previous=head.position;return; }
            Vector3 forward=Vector3.ProjectOnPlane(head.forward,Vector3.up);
            if(forward.sqrMagnitude>.1f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(forward),180*Time.deltaTime);
            Vector3 feet=head.position-transform.forward*.22f;
            bool found=false;float floor=float.NegativeInfinity;
            var ray=new Ray(head.position+Vector3.up*.1f,Vector3.down);
            foreach(var c in groundSurfaces)if(c&&c.enabled&&c.Raycast(ray,out var hit,2.5f)&&hit.normal.y>.7f){floor=Mathf.Max(floor,hit.point.y);found=true;}
            float height=head.position.y-floor;
            if(bodyRenderer)bodyRenderer.enabled=found&&height>1.2f&&height<2.1f;
            if(found){feet.y=floor;transform.position=feet;}
            float speed=Time.deltaTime>0?Vector3.ProjectOnPlane(head.position-previous,Vector3.up).magnitude/Time.deltaTime:0;
            animator.SetFloat(Speed,speed<.12f||speed>4?0:speed,.15f,Time.deltaTime);previous=head.position;
        }
    }
}
