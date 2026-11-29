using System;
using UnityEngine;

namespace SerenityPeaks
{
    [CreateAssetMenu(menuName = "Serenity Peaks/Dialogue", fileName = "ParkDialogue")]
    public sealed class ParkDialogue : ScriptableObject
    {
        [Serializable] public sealed class Page
        {
            public string heading;
            [TextArea(3, 8)] public string body;
            public AudioClip voice;
        }

        public string title;
        public string category = "SERENITY PEAKS";
        public Page[] pages = Array.Empty<Page>();
        public bool HasContent => pages != null && pages.Length > 0 && pages[0] != null;
    }
}
