using TMPro;
using UnityEngine;

namespace SerenityPeaks
{
    /// <summary>A single world-space panel, placed on open and left stable while reading.</summary>
    public sealed class ParkDialogueView : MonoBehaviour
    {
        [SerializeField] GameObject promptRoot, panelRoot;
        [SerializeField] TMP_Text promptText, titleText, categoryText, headingText, bodyText, pageText, nextText;
        [SerializeField] UnityEngine.UI.Button nextButton, closeButton;
        [SerializeField] AudioSource uiAudio;
        [SerializeField] AudioClip clickClip;
        Transform viewer;
        ParkInteractionCoordinator coordinator;
        public bool PanelVisible => panelRoot != null && panelRoot.activeSelf;
        public bool PromptVisible => promptRoot != null && promptRoot.activeSelf;

        public void Bind(ParkInteractionCoordinator owner, Transform cameraTransform)
        {
            coordinator = owner;
            viewer = cameraTransform;
            nextButton.onClick.AddListener(Next);
            closeButton.onClick.AddListener(Dismiss);
            promptRoot.SetActive(false);
            panelRoot.SetActive(false);
        }

        void OnDestroy()
        {
            if (nextButton != null) nextButton.onClick.RemoveListener(Next);
            if (closeButton != null) closeButton.onClick.RemoveListener(Dismiss);
        }

        void Next() { if (coordinator != null) coordinator.NextPage(); }
        void Dismiss() { if (coordinator != null) coordinator.Close(); }
        void Click() { if (uiAudio != null && clickClip != null) uiAudio.PlayOneShot(clickClip, .18f); }

        void LateUpdate()
        {
            if (viewer == null || !PromptVisible || PanelVisible) return;
            transform.SetPositionAndRotation(viewer.position + viewer.forward * 1.65f - viewer.up * .40f, viewer.rotation);
        }

        public void ShowPrompt(string text)
        {
            if (PanelVisible) return;
            promptText.text = "<b>E</b>  " + text + "\n<size=75%>or aim and select with a controller</size>";
            promptRoot.SetActive(true);
        }

        public void HidePrompt() { if (promptRoot != null) promptRoot.SetActive(false); }

        public void Open(ParkDialogue dialogue, Transform cameraTransform)
        {
            viewer = cameraTransform;
            var forward = Vector3.ProjectOnPlane(viewer.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .1f) forward = Vector3.forward;
            transform.SetPositionAndRotation(viewer.position + forward * 1.65f - Vector3.up * .08f,
                Quaternion.LookRotation(forward, Vector3.up));
            titleText.text = dialogue.title;
            categoryText.text = dialogue.category;
            panelRoot.SetActive(true);
            Click();
        }

        public void SetPage(ParkDialogue.Page page, int index, int count)
        {
            headingText.text = page != null ? page.heading : string.Empty;
            bodyText.text = page != null ? page.body : string.Empty;
            pageText.text = $"{index + 1} / {count}    ·    ENTER to continue    ·    ESC to close";
            nextText.text = index + 1 < count ? "Continue  →" : "Return to the park";
        }

        public void Close()
        {
            if (panelRoot == null) return;
            bool wasOpen = panelRoot.activeSelf;
            panelRoot.SetActive(false);
            if (uiAudio != null) uiAudio.Stop();
            if (wasOpen) Click();
        }
    }
}
