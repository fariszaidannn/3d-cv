using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarisCV3D
{
    /// <summary>
    /// The CV card. Deliberately not pixel art: a calm, rounded card with a plain sans font,
    /// sized for comfortable reading.
    /// </summary>
    public class CVPopup
    {
        static readonly Color k_Card = new Color32(0xFF, 0xFC, 0xF6, 0xFF);
        static readonly Color k_Ink = new Color32(0x1F, 0x23, 0x29, 0xFF);
        static readonly Color k_Body = new Color32(0x3A, 0x40, 0x4A, 0xFF);
        static readonly Color k_Muted = new Color32(0x6B, 0x72, 0x80, 0xFF);
        static readonly Color k_Line = new Color32(0xEC, 0xE5, 0xD8, 0xFF);
        static readonly Color k_Link = new Color32(0x2F, 0x6F, 0xD6, 0xFF);

        public bool IsOpen { get; private set; }
        public int CurrentIndex { get; private set; } = -1;

        readonly CVGame m_Game;
        readonly Font m_Font;
        readonly GameObject m_Root;
        readonly CanvasGroup m_Group;
        readonly RectTransform m_Card;
        readonly Text m_Kicker, m_Title, m_Intro;
        readonly Image m_Dot;
        readonly RectTransform m_Content;
        readonly ScrollRect m_Scroll;
        readonly Text m_PrevLabel, m_NextLabel;
        readonly Image m_NextBg;
        Coroutine m_Anim;

        public CVPopup(CVGame game, Font font)
        {
            m_Game = game;
            m_Font = font;
            Sprite round = CVUI.Rounded(28);
            Sprite small = CVUI.Rounded(12);
            Sprite dot = CVUI.Rounded(8);

            m_Root = new GameObject("CV Popup", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            m_Root.layer = 5;
            m_Root.transform.SetParent(game.transform, false);
            var canvas = m_Root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = m_Root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            m_Group = m_Root.GetComponent<CanvasGroup>();
            var root = m_Root.transform;

            // Dim backdrop; clicking it closes the card.
            var dim = CVUI.Image(root, "Backdrop", null, new Color(0.05f, 0.06f, 0.09f, 0.55f));
            CVUI.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            dim.gameObject.AddComponent<Button>().onClick.AddListener(game.ClosePopup);

            // Shadow + card.
            m_Card = CVUI.Anchor(CVUI.Rect("Card Root", root), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 860));
            var shadow = CVUI.Image(m_Card, "Card Shadow", round, new Color(0, 0, 0, 0.28f));
            CVUI.Stretch(shadow.rectTransform, -10, -10, 2, -26);
            var card = CVUI.Image(m_Card, "Card", round, k_Card);
            CVUI.Stretch(card.rectTransform);
            card.raycastTarget = true;
            CVUI.Layout<VerticalLayoutGroup>(card.gameObject, 60, 60, 50, 36, 0, true, true, true, false);

            // Header.
            var header = CVUI.Rect("Header", card.transform);
            CVUI.Layout<VerticalLayoutGroup>(header.gameObject, 0, 60, 0, 22, 10, true, true, true, false);
            var kickerRow = CVUI.Rect("Kicker Row", header);
            var kr = CVUI.Layout<HorizontalLayoutGroup>(kickerRow.gameObject, 0, 0, 0, 0, 12, true, true, false, false);
            kr.childAlignment = TextAnchor.MiddleLeft;
            m_Dot = CVUI.Image(kickerRow, "Dot", dot, Color.white);
            CVUI.Size(m_Dot, 16, 16);
            m_Kicker = CVUI.Text(kickerRow, "Kicker", font, "", 18, k_Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
            CVUI.Size(m_Kicker, -1, -1, 1);
            m_Title = CVUI.Text(header, "Title", font, "", 46, k_Ink, FontStyle.Bold);
            m_Intro = CVUI.Text(header, "Intro", font, "", 22, k_Muted, FontStyle.Normal, TextAnchor.UpperLeft, 1.2f);

            Divider(card.transform, 2);

            // Scrolling body.
            var scrollGo = CVUI.Rect("Body", card.transform);
            CVUI.Size(scrollGo, -1, -1, 1, 1);
            m_Scroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            m_Scroll.horizontal = false;
            m_Scroll.movementType = ScrollRect.MovementType.Clamped;
            m_Scroll.scrollSensitivity = 40f;
            var viewport = CVUI.Stretch(CVUI.Rect("Viewport", scrollGo), 0, 22, 0, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0);
            m_Content = CVUI.Rect("Content", viewport);
            m_Content.anchorMin = new Vector2(0, 1);
            m_Content.anchorMax = new Vector2(1, 1);
            m_Content.pivot = new Vector2(0.5f, 1);
            m_Content.offsetMin = m_Content.offsetMax = Vector2.zero;
            CVUI.Layout<VerticalLayoutGroup>(m_Content.gameObject, 0, 18, 26, 30, 26, true, true, true, false);
            CVUI.Fit(m_Content.gameObject, false, true);
            m_Scroll.viewport = viewport;
            m_Scroll.content = m_Content;

            var track = CVUI.Image(scrollGo, "Scrollbar", small, new Color(0, 0, 0, 0.05f));
            track.rectTransform.anchorMin = new Vector2(1, 0);
            track.rectTransform.anchorMax = new Vector2(1, 1);
            track.rectTransform.pivot = new Vector2(1, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(10, -40);
            track.rectTransform.anchoredPosition = Vector2.zero;
            var handleArea = CVUI.Stretch(CVUI.Rect("Sliding Area", track.transform));
            var handle = CVUI.Image(handleArea, "Handle", small, new Color(0, 0, 0, 0.22f));
            CVUI.Stretch(handle.rectTransform);
            var sb = track.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = handle.rectTransform;
            sb.targetGraphic = handle;
            m_Scroll.verticalScrollbar = sb;
            m_Scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            Divider(card.transform, 2);

            // Footer.
            var footer = CVUI.Rect("Footer", card.transform);
            CVUI.Size(footer, -1, 86);
            var fl = CVUI.Layout<HorizontalLayoutGroup>(footer.gameObject, 0, 0, 22, 0, 14, true, true, false, false);
            fl.childAlignment = TextAnchor.MiddleLeft;
            m_PrevLabel = FooterButton("Prev Button", footer, small, new Color(0, 0, 0, 0.05f), k_Ink, "", () => m_Game.TravelTo(Wrap(CurrentIndex - 1)), out _);
            var spacer = CVUI.Rect("Spacer", footer);
            CVUI.Size(spacer, -1, -1, 1);
            FooterButton("Close Button", footer, small, new Color(0, 0, 0, 0.05f), k_Ink, "Close  (Esc)", m_Game.ClosePopup, out _);
            m_NextLabel = FooterButton("Next Button", footer, small, Color.white, Color.white, "", () => m_Game.TravelTo(Wrap(CurrentIndex + 1)), out m_NextBg);

            // Close "x" in the corner.
            var x = CVUI.Image(card.transform, "Close X", CVUI.Rounded(22), new Color(0, 0, 0, 0.05f));
            x.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            CVUI.Anchor(x.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -28), new Vector2(48, 48));
            x.raycastTarget = true;
            var xt = CVUI.Text(x.transform, "X", font, "×", 34, k_Muted, FontStyle.Normal, TextAnchor.MiddleCenter, 1f);
            CVUI.Stretch(xt.rectTransform, 0, 0, 0, 3);
            var xb = x.gameObject.AddComponent<Button>();
            xb.targetGraphic = x;
            xb.onClick.AddListener(m_Game.ClosePopup);

            m_Root.SetActive(false);
        }

        int Wrap(int i)
        {
            int n = m_Game.data.sections.Count;
            return ((i % n) + n) % n;
        }

        Text FooterButton(string name, Transform parent, Sprite sprite, Color bg, Color fg, string label, Action onClick, out Image image)
        {
            image = CVUI.Image(parent, name, sprite, bg);
            image.raycastTarget = true;
            CVUI.Layout<HorizontalLayoutGroup>(image.gameObject, 26, 26, 14, 16, 0, true, true, false, false);
            CVUI.Size(image, -1, 56);
            var t = CVUI.Text(image.transform, "Label", m_Font, label, 21, fg, FontStyle.Bold, TextAnchor.MiddleCenter, 1f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var b = image.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            var c = b.colors;
            c.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
            c.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            c.selectedColor = Color.white;
            b.colors = c;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => onClick());
            return t;
        }

        static void Divider(Transform parent, float h)
        {
            var d = CVUI.Image(parent, "Divider", null, k_Line);
            CVUI.Size(d, -1, h);
        }

        // ------------------------------------------------------------------ show

        public void Show(int index)
        {
            var data = m_Game.data;
            var s = data.sections[index];
            CurrentIndex = index;
            Color accentText = Color.Lerp(s.accent, Color.black, 0.35f);

            m_Dot.color = s.accent;
            m_Kicker.color = accentText;
            m_Kicker.text = $"STOP {index + 1} OF {data.sections.Count}  ·  {(s.station == StationKind.Tree ? "TREE" : "ROCK")}";
            m_Title.text = CVUI.Safe(s.title);
            m_Intro.text = CVUI.Safe(s.intro);
            m_Intro.gameObject.SetActive(!string.IsNullOrEmpty(s.intro));

            var prev = data.sections[Wrap(index - 1)];
            var next = data.sections[Wrap(index + 1)];
            m_PrevLabel.text = CVUI.Safe("←  " + prev.title);
            m_NextLabel.text = CVUI.Safe(next.title + "  →");
            m_NextBg.color = accentText;

            for (int i = m_Content.childCount - 1; i >= 0; i--)
            {
                var old = m_Content.GetChild(i).gameObject;
                old.SetActive(false);
                old.transform.SetParent(null, false);
                UnityEngine.Object.Destroy(old);
            }
            for (int i = 0; i < s.entries.Count; i++)
            {
                if (i > 0) Divider(m_Content, 1);
                BuildEntry(s.entries[i], s.accent, accentText);
            }

            m_Root.SetActive(true);
            IsOpen = true;
            if (m_Anim != null) m_Game.StopCoroutine(m_Anim);
            m_Anim = m_Game.StartCoroutine(Animate(true));
            m_Game.StartCoroutine(ResetScroll());
        }

        public void Hide()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (m_Anim != null) m_Game.StopCoroutine(m_Anim);
            m_Anim = m_Game.StartCoroutine(Animate(false));
        }

        void BuildEntry(CVEntry e, Color accent, Color accentText)
        {
            var box = CVUI.Rect("Entry " + e.heading, m_Content);
            CVUI.Layout<VerticalLayoutGroup>(box.gameObject, 0, 0, 0, 0, 7, true, true, true, false);

            if (!string.IsNullOrEmpty(e.heading))
                CVUI.Text(box, "Heading", m_Font, e.heading, 28, k_Ink, FontStyle.Bold, TextAnchor.UpperLeft, 1.1f);

            var meta = new List<string>();
            if (!string.IsNullOrEmpty(e.organisation) && e.organisation != e.heading) meta.Add(e.organisation);
            if (!string.IsNullOrEmpty(e.location)) meta.Add(e.location);
            if (!string.IsNullOrEmpty(e.dates)) meta.Add(e.dates);
            if (meta.Count > 0)
                CVUI.Text(box, "Meta", m_Font, string.Join("   ·   ", meta), 19, k_Muted, FontStyle.Normal);

            foreach (var b in e.bullets)
            {
                if (string.IsNullOrWhiteSpace(b)) continue;
                var row = CVUI.Rect("Bullet", box);
                var hl = CVUI.Layout<HorizontalLayoutGroup>(row.gameObject, 0, 0, 4, 0, 12, true, true, false, false);
                hl.childAlignment = TextAnchor.UpperLeft;
                var dot = CVUI.Text(row, "Dot", m_Font, "•", 22, accent, FontStyle.Bold, TextAnchor.UpperCenter, 1.2f);
                CVUI.Size(dot, 14, -1);
                var t = CVUI.Text(row, "Text", m_Font, b, 21, k_Body, FontStyle.Normal, TextAnchor.UpperLeft, 1.2f);
                CVUI.Size(t, -1, -1, 1);
            }

            if (e.tags != null && e.tags.Count > 0)
            {
                var tags = CVUI.Text(box, "Tags", m_Font, string.Join("   ·   ", e.tags), 18, accentText, FontStyle.Bold);
                tags.lineSpacing = 1.3f;
            }

            if (!string.IsNullOrEmpty(e.link))
            {
                string url = e.link;
                string pretty = url.Replace("https://", "").Replace("http://", "").Replace("mailto:", "").TrimEnd('/');
                var link = CVUI.Text(box, "Link", m_Font, "→  " + pretty, 20, k_Link, FontStyle.Bold);
                link.raycastTarget = true;
                var b = link.gameObject.AddComponent<Button>();
                b.targetGraphic = link;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(() => Application.OpenURL(url));
            }
        }

        IEnumerator ResetScroll()
        {
            for (int i = 0; i < 2; i++)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(m_Content);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)m_Card.GetChild(1));
                m_Scroll.verticalNormalizedPosition = 1f;
                yield return null;
            }
        }

        IEnumerator Animate(bool show)
        {
            float from = m_Group.alpha, to = show ? 1f : 0f;
            float dur = show ? 0.22f : 0.15f;
            m_Group.blocksRaycasts = show;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / dur, 3f);
                m_Group.alpha = Mathf.Lerp(from, to, k);
                float s = show ? Mathf.Lerp(0.94f, 1f, k) : Mathf.Lerp(1f, 0.97f, k);
                m_Card.localScale = Vector3.one * s;
                yield return null;
            }
            m_Group.alpha = to;
            m_Card.localScale = Vector3.one;
            if (!show) m_Root.SetActive(false);
            m_Anim = null;
        }
    }
}
