using UnityEngine;

namespace SerenityPeaks
{
    /// <summary>Slow, bounded, grounded patrol. Refuses motion until a real walking humanoid is assigned.</summary>
    [RequireComponent(typeof(ParkVisitorController))]
    public sealed class ParkVisitorPatrol : MonoBehaviour
    {
        [SerializeField] ParkVisitorController visitor;
        [SerializeField] Transform viewer;
        [SerializeField] Transform[] waypoints;
        [Tooltip("Only these path colliders can support a step; river and arbitrary terrain are excluded.")]
        [SerializeField] Collider[] allowedPathSurfaces;
        [SerializeField, Min(0)] float pauseAtWaypoint = 3f;
        [SerializeField, Min(0)] float pauseAtRouteEnd = 4f;
        [SerializeField, Min(5)] float activeDistance = 35f;
        [SerializeField] float radius = .3f, height = 1.8f;
        readonly RaycastHit[] hits = new RaycastHit[24];
        int destination = 1, direction = 1;
        float pauseUntil;
        public bool Ready => visitor != null && visitor.CanWalk && waypoints != null && waypoints.Length >= 2 &&
            allowedPathSurfaces != null && allowedPathSurfaces.Length > 0;

        void Update()
        {
            if (!Ready) return;
            if (visitor.InConversation || Time.time < pauseUntil ||
                (viewer != null && Vector3.SqrMagnitude(viewer.position - transform.position) > activeDistance * activeDistance))
            { visitor.SetMovementSpeed(0); return; }
            if (waypoints[destination] == null) { visitor.SetMovementSpeed(0); return; }
            var delta = Vector3.ProjectOnPlane(waypoints[destination].position - transform.position, Vector3.up);
            if (delta.magnitude < .12f)
            {
                bool endpoint = destination == waypoints.Length - 1 || destination == 0;
                if (destination == waypoints.Length - 1) direction = -1;
                else if (destination == 0) direction = 1;
                destination += direction;
                pauseUntil = Time.time + (endpoint ? pauseAtRouteEnd : pauseAtWaypoint);
                visitor.SetMovementSpeed(0);
                return;
            }
            // Clamp long frames so no single step can jump across obstacles or a river edge.
            var facing = Quaternion.LookRotation(delta);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 100f * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, facing) > 25f) { visitor.SetMovementSpeed(0); return; }
            float step = Mathf.Min(visitor.WalkSpeed * Time.deltaTime, .08f, delta.magnitude);
            var nextPosition = transform.position + delta.normalized * step;
            if (!TryGround(nextPosition, out float ground) || Mathf.Abs(ground - transform.position.y) > .12f ||
                IsBlocked(delta.normalized, step + .15f)) { visitor.SetMovementSpeed(0); return; }
            nextPosition.y = ground;
            transform.position = nextPosition;
            visitor.SetMovementSpeed(Time.deltaTime > 0 ? step / Time.deltaTime : 0);
        }

        bool TryGround(Vector3 point, out float ground)
        {
            ground = 0;
            var ray = new Ray(point + Vector3.up * .4f, Vector3.down);
            bool found = false;
            foreach (var surface in allowedPathSurfaces)
                if (surface != null && surface.enabled && surface.Raycast(ray, out var hit, .8f) && hit.normal.y > .8f)
                { if (!found || hit.point.y > ground) ground = hit.point.y; found = true; }
            return found;
        }

        bool IsBlocked(Vector3 directionToWalk, float distance)
        {
            int count = Physics.CapsuleCastNonAlloc(transform.position + Vector3.up * (radius + .08f),
                transform.position + Vector3.up * (height - radius), radius, directionToWalk, hits,
                distance, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return true;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].transform.IsChildOf(transform)) continue;
                bool path = false;
                foreach (var surface in allowedPathSurfaces) if (surface == hits[i].collider) { path = true; break; }
                if (!path) return true;
            }
            return false;
        }
    }
}
