using System;
using System.Collections.Generic;
using UnityEngine;

namespace FarisCV3D
{
    /// <summary>Which kind of world object carries a CV section.</summary>
    public enum StationKind { Tree, Rock }

    /// <summary>One item inside a section: a job, a degree, a project, a skill group...</summary>
    [Serializable]
    public class CVEntry
    {
        public string heading;
        public string organisation;
        public string location;
        public string dates;
        [TextArea(2, 6)] public List<string> bullets = new List<string>();
        public List<string> tags = new List<string>();
        [Tooltip("Optional. Shown as a clickable link under the entry.")]
        public string link;
    }

    /// <summary>One stop in the world. Each section lives on its own tree or rock.</summary>
    [Serializable]
    public class CVSection
    {
        public string title = "Section";
        [Tooltip("Short label shown in the pixel HUD and above the station (keep it under ~10 letters).")]
        public string pixelLabel = "SECTION";
        public StationKind station = StationKind.Tree;
        public Color accent = new Color(0.95f, 0.70f, 0.20f);
        [TextArea(2, 5)] public string intro;
        public List<CVEntry> entries = new List<CVEntry>();
    }

    /// <summary>
    /// The whole CV in one asset. Edit it in the Inspector; the scene reads it at runtime,
    /// so changes show up the next time you press Play.
    /// </summary>
    [CreateAssetMenu(fileName = "MyCV", menuName = "Faris CV/CV Data", order = 0)]
    public class CVData : ScriptableObject
    {
        [Header("Identity")]
        public string fullName = "Faris Zaidan";
        public string headline = "Junior AI/ML Engineer";
        public string location = "Bursa, Turkey";
        [TextArea(2, 4)] public string tagline;

        [Header("Look")]
        [Tooltip("Font for the CV pop-up. Leave empty to use Unity's built-in sans font.")]
        public Font popupFont;

        [Header("Sections (one tree or rock each, in travel order)")]
        public List<CVSection> sections = new List<CVSection>();
    }
}
