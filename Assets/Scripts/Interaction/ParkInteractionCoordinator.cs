using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SerenityPeaks
{
    /// <summary>Arbitrates keyboard and XR requests; owns exactly one active conversation.</summary>
    [DisallowMultipleComponent]
    public sealed class ParkInteractionCoordinator : MonoBehaviour
    {
        [SerializeField] Transform viewer;
        [SerializeField] Transform playerRoot;
        [SerializeField] ParkSeatedPlayer seatedPlayer;
        [SerializeField] ParkDialogueView view;
        [SerializeField] InputActionAsset interactionInputs;
        [SerializeField, Range(.05f, .5f)] float scanInterval = .1f;
        [SerializeField, Range(0f, 1f)] float minimumViewDot = .45f;
        readonly List<ParkInteractable> targets = new List<ParkInteractable>();
        readonly RaycastHit[] sightHits = new RaycastHit[32];
        InputAction interact, close, next;
        ParkInteractable active, candidate;
        ParkInteractable unavailableCandidate;
        int pageIndex;
        float nextScan, reopenAfter;
        public ParkInteractable Active => active;
        public ParkInteractable Candidate => candidate;
        public int PageIndex => pageIndex;
        public Transform Viewer => viewer;

        void Awake()
        {
            if (view != null) view.Bind(this, viewer);
            if (interactionInputs == null) return;
            interact = interactionInputs.FindAction("Park/Interact");
            close = interactionInputs.FindAction("Park/Close");
            next = interactionInputs.FindAction("Park/Next");
        }

        void OnDisable()
        {
            Close();
            if (view != null) view.HidePrompt();
            // The existing XR InputActionManager owns the Park input asset's lifetime.
            // Closing or disabling an interaction must not disable shared simulator/UI actions.
        }

        public void Register(ParkInteractable target)
        {
            if (target != null && !targets.Contains(target)) targets.Add(target);
        }

        public void Unregister(ParkInteractable target)
        {
            targets.Remove(target);
            if (active == target) Close();
            if (candidate == target) { candidate = null; if (view != null) view.HidePrompt(); }
        }

        void Update()
        {
            if (viewer == null || view == null) return;
            if (active != null)
            {
                if (!active.CanRemainActive || Vector3.Distance(viewer.position, active.Focus) > active.Range + 1.5f)
                    Close();
                else if (close != null && close.WasPressedThisFrame()) Close();
                else if (!active.UsesDialogue) {
                    if (interact != null && interact.WasPressedThisFrame()) active.PrimaryAction();
                    else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) active.SecondaryAction();
                }
                else if (next != null && next.WasPressedThisFrame()) NextPage();
                return;
            }
            if (Time.unscaledTime >= nextScan)
            {
                RefreshCandidate();
                nextScan = Time.unscaledTime + scanInterval;
            }
            if (interact != null && interact.WasPressedThisFrame())
            {
                // Resolve at the moment of the press, not from a potentially stale prompt.
                RefreshCandidate();
                TryBegin(candidate);
            }
        }

        public void RefreshCandidate()
        {
            if (active != null || viewer == null) return;
            targets.RemoveAll(target => !target || !target.isActiveAndEnabled);
            candidate = null;
            unavailableCandidate = null;
            float bestScore = float.MaxValue;
            float unavailableScore = float.MaxValue;
            foreach (var target in targets)
            {
                if (!target.Available)
                {
                    if (string.IsNullOrEmpty(target.UnavailablePrompt) || !CanReach(target, false)) continue;
                    var blockedDelta = target.Focus - viewer.position;
                    float blockedDot = Vector3.Dot(viewer.forward, blockedDelta.normalized);
                    if (blockedDot < minimumViewDot) continue;
                    float blockedScore = blockedDelta.sqrMagnitude + (1f - blockedDot) * 5f;
                    if (blockedScore < unavailableScore) { unavailableScore = blockedScore; unavailableCandidate = target; }
                    continue;
                }
                if (!CanReach(target)) continue;
                var delta = target.Focus - viewer.position;
                float dot = Vector3.Dot(viewer.forward, delta.normalized);
                if (dot < minimumViewDot) continue;
                float score = delta.sqrMagnitude + (1f - dot) * 5f;
                if (score >= bestScore) continue;
                bestScore = score;
                candidate = target;
            }
            if (view == null) return;
            if (candidate != null) view.ShowPrompt(candidate.Prompt);
            else if (unavailableCandidate != null) view.ShowPrompt(unavailableCandidate.UnavailablePrompt);
            else view.HidePrompt();
        }

        public bool CanReach(ParkInteractable target) => CanReach(target, true);

        bool CanReach(ParkInteractable target, bool requireAvailable)
        {
            if (target == null || (requireAvailable && !target.Available) || viewer == null || target.Coordinator != this) return false;
            var delta = target.Focus - viewer.position;
            float distance = delta.magnitude;
            if (distance > target.Range) return false;
            if (distance < .05f) return true;
            int count = Physics.RaycastNonAlloc(viewer.position, delta / distance, sightHits,
                distance, ~0, QueryTriggerInteraction.Ignore);
            if (count == sightHits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var hit = sightHits[i];
                if (hit.distance >= distance - .04f) continue;
                var t = hit.transform;
                if ((playerRoot != null && t.IsChildOf(playerRoot)) || t.IsChildOf(target.VisibilityRoot)) continue;
                return false;
            }
            return true;
        }

        public bool TryBegin(ParkInteractable target)
        {
            if (!isActiveAndEnabled || active != null || view == null || (seatedPlayer && seatedPlayer.IsTransitioning) ||
                Time.unscaledTime < reopenAfter || !CanReach(target)) return false;
            active = target;
            candidate = null;
            unavailableCandidate = null;
            pageIndex = 0;
            view.HidePrompt();
            try
            {
                if (!target.Begin(viewer)) { active = null; nextScan = 0; return false; }
                if (target.UsesDialogue) { view.Open(target.Dialogue, viewer); ShowPage(); }
                else view.ShowPrompt(target.ActivePrompt);
                return true;
            }
            catch (System.Exception exception)
            {
                active = null;
                try { target.End(); }
                catch (System.Exception cleanupException) { Debug.LogException(cleanupException, target); }
                view.Close();
                view.HidePrompt();
                reopenAfter = Time.unscaledTime + .25f;
                nextScan = 0;
                Debug.LogException(exception, target);
                return false;
            }
        }

        void ShowPage()
        {
            if (active == null || !active.UsesDialogue) return;
            var page = active.Dialogue.pages[pageIndex];
            view.SetPage(page, pageIndex, active.Dialogue.pages.Length);
            active.PlayVoice(page != null ? page.voice : null);
        }

        public void NextPage()
        {
            if (active == null || !active.UsesDialogue) return;
            if (pageIndex + 1 >= active.Dialogue.pages.Length) { Close(); return; }
            pageIndex++;
            ShowPage();
        }

        public void Close()
        {
            var previous = active;
            active = null;
            candidate = null;
            unavailableCandidate = null;
            try
            {
                if (previous != null) previous.End();
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, previous);
            }
            finally
            {
                if (view != null) view.Close();
                if (view != null) view.HidePrompt();
                reopenAfter = Time.unscaledTime + .25f;
                nextScan = 0;
            }
        }
    }
}
