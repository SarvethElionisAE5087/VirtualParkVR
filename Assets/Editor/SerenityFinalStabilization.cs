using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.XR.CoreUtils;
using TMPro;

namespace SerenityPeaks.EditorTools
{
    /// <summary>Targeted, repeatable repairs. Does not rebuild the park or replace its rig.</summary>
    public static class SerenityFinalStabilization
    {
        [MenuItem("Serenity Peaks/Final presentation/Repair grounding and sign faces")]
        public static void Repair()
        {
            Phase6Authoring.Check();
            var origin = UnityEngine.Object.FindAnyObjectByType<XROrigin>();
            if (!origin || !origin.GetComponent<CharacterController>())
                throw new InvalidOperationException("The existing XR player is required.");
            // XRI GravityProvider's ground mask already excludes Ignore Raycast. Physical
            // collisions remain enabled by the unchanged layer collision matrix.
            Undo.RecordObject(origin.gameObject, "Exclude player from ground queries");
            origin.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            string[] boards = { "Welcoming timber entrance", "Welcome information board",
                "To the waterfall", "To the ridge", "To the lake", "To the garden",
                "Garden welcome marker", "Lake overlook marker", "High valley viewpoint",
                "Entrance discovery board", "Fountain discovery board", "Garden discovery board" };
            foreach (string name in boards)
            {
                var board = Phase6Authoring.Find(name);
                if (!board) continue;
                if (name.Contains("discovery"))
                {
                    // The original post extended through the lower half of both text faces.
                    var post = board.Find("Timber post");
                    if (post) { post.localPosition = new Vector3(0, .49f, 0); post.localScale = new Vector3(.15f, .98f, .15f); }
                }
                foreach (var text in board.GetComponentsInChildren<TextMeshPro>(true)
                             .Where(t => !t.name.EndsWith(" - reverse face")).ToArray())
                {
                    Undo.RecordObject(text.transform, "Orient readable sign face");
                    var p = text.transform.localPosition;
                    // TMP glyph fronts face local -Z. Put each front outside its backing.
                    bool discovery = name.Contains("discovery");
                    p.z = discovery ? .057f : -Mathf.Abs(p.z);
                    bool gateTitle = name == "Welcoming timber entrance" && text.text == "SERENITY PEAKS";
                    if (name == "Welcoming timber entrance") p.z = gateTitle ? -.085f : -.375f;
                    text.transform.localPosition = p;
                    text.transform.localRotation = discovery ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
                    if (name == "High valley viewpoint")
                    {
                        // The old floating label was buried in the raised approach path.
                        // Mount it on the existing rear railing, clear of the walking deck.
                        SerenityPhase6Fountain.Box("Lookout nameplate", board,
                            new Vector3(-2.3f, .98f, 2.8f), new Vector3(2.8f, .48f, .12f), Phase6Authoring.OldMat("Timber"));
                        text.transform.localPosition = new Vector3(-2.3f, .98f, 2.735f);
                        text.rectTransform.sizeDelta = new Vector2(2.6f, .4f);
                        text.fontSizeMax = text.fontSize = 1.5f;
                        text.fontSizeMin = 1;
                        continue;
                    }
                    if (discovery)
                    {
                        text.enableAutoSizing = true;
                        text.fontSizeMin = .55f;
                        text.fontSizeMax = 1.1f;
                        text.fontSize = 1.1f;
                        text.textWrappingMode = TextWrappingModes.NoWrap;
                        text.overflowMode = TextOverflowModes.Truncate;
                        text.rectTransform.sizeDelta = new Vector2(1.05f, .54f);
                        text.margin = new Vector4(.025f, .025f, .025f, .025f);
                    }
                    string reverseName = text.name + " - reverse face";
                    // Several original labels contain '/'; Transform.Find interprets
                    // those names as paths. Match direct-child names literally.
                    var matches = board.Cast<Transform>().Where(t => t.name == reverseName).ToArray();
                    var existing = matches.FirstOrDefault();
                    foreach (var duplicate in matches.Skip(1))
                        Undo.DestroyObjectImmediate(duplicate.gameObject); // Only faces owned by this tool.
                    var reverse = existing ? existing.GetComponent<TextMeshPro>() :
                        UnityEngine.Object.Instantiate(text, board);
                    reverse.name = reverseName;
                    reverse.text = text.text;
                    reverse.enableAutoSizing = text.enableAutoSizing;
                    reverse.fontSizeMin = text.fontSizeMin;
                    reverse.fontSizeMax = text.fontSizeMax;
                    reverse.fontSize = text.fontSize;
                    reverse.textWrappingMode = text.textWrappingMode;
                    reverse.overflowMode = text.overflowMode;
                    reverse.rectTransform.sizeDelta = text.rectTransform.sizeDelta;
                    reverse.margin = text.margin;
                    reverse.transform.localPosition = new Vector3(p.x, p.y, gateTitle ? .19f : -p.z);
                    reverse.transform.localRotation = discovery ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
                    reverse.transform.localScale = text.transform.localScale;
                }
            }
            Phase6Authoring.Save();
            Debug.Log("Existing player ground mask repaired; 12 sign locations corrected with original wording preserved.");
        }
    }
}
