using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SerenityPeaks
{
    [DisallowMultipleComponent]
    public class ParkInteractable : MonoBehaviour
    {
        [SerializeField] ParkInteractionCoordinator coordinator;
        [SerializeField] Transform focusPoint;
        [SerializeField] Transform visibilityRoot;
        [SerializeField] string prompt = "Read information";
        [SerializeField, Range(1f, 5f)] float interactionRange = 3.2f;
        [SerializeField] ParkDialogue dialogue;
        [SerializeField] ParkVisitorController visitor;
        [SerializeField] AudioSource voiceSource;
        [SerializeField] UnityEvent onOpened = new UnityEvent();
        [SerializeField] UnityEvent onClosed = new UnityEvent();
        XRBaseInteractable xrInteractable;

        public Vector3 Focus => focusPoint != null ? focusPoint.position : transform.position;
        public Transform VisibilityRoot => visibilityRoot != null ? visibilityRoot : transform;
        public virtual string Prompt => prompt;
        public float Range => interactionRange;
        public virtual ParkDialogue Dialogue => dialogue;
        public ParkInteractionCoordinator Coordinator => coordinator;
        public virtual bool Available => isActiveAndEnabled && dialogue != null && dialogue.HasContent;
        public virtual bool UsesDialogue => true;
        public virtual bool CanRemainActive => Available;
        public virtual string ActivePrompt => "Leave  •  Esc to cancel";
        public virtual string UnavailablePrompt => string.Empty;
        public virtual void PrimaryAction() { if (coordinator) coordinator.Close(); }
        public virtual void SecondaryAction() { }

        protected virtual void OnEnable()
        {
            xrInteractable = GetComponent<XRBaseInteractable>();
            if (xrInteractable) xrInteractable.selectEntered.AddListener(OnSelected);
            if (coordinator != null) coordinator.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (xrInteractable != null) xrInteractable.selectEntered.RemoveListener(OnSelected);
            if (coordinator != null) coordinator.Unregister(this);
            StopVoice();
        }

        protected virtual void OnSelected(SelectEnterEventArgs _) {
            if (coordinator && coordinator.Active == this && !UsesDialogue) PrimaryAction();
            else RequestInteraction();
        }
        public bool RequestInteraction() => coordinator != null && coordinator.TryBegin(this);

        public virtual bool Begin(Transform viewer)
        {
            if (visitor != null) visitor.BeginConversation(viewer);
            onOpened.Invoke();
            return true;
        }

        public virtual void End()
        {
            StopVoice();
            if (visitor != null) visitor.EndConversation();
            onClosed.Invoke();
        }

        public void PlayVoice(AudioClip clip)
        {
            StopVoice();
            if (voiceSource == null || clip == null) return;
            voiceSource.clip = clip;
            voiceSource.Play();
        }

        void StopVoice()
        {
            if (voiceSource == null) return;
            voiceSource.Stop();
            voiceSource.clip = null;
        }
    }
}
