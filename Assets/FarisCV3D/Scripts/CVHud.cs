using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarisCV3D
{
    /// <summary>The pixel-art HUD: name plate, station list, visited counter, prompt and controls.</summary>
    public class CVHud
    {
        // Pixel frames are drawn at 3 canvas units per art pixel, the same grid as PixelText size 3.
        const float k_PixelScale = 1.33f;

        static readonly Color k_Ink = new Color32(0x23, 0x26, 0x2B, 0xFF);
        static readonly Color k_Muted = new Color32(0x55, 0x5A, 0x63, 0xFF);
        static readonly Color k_Gold = new Color32(0xF2, 0xB8, 0x33, 0xFF);
        static readonly Color k_Seen = new Color32(0x2E, 0x9E, 0x44, 0xFF);

        readonly List<PixelText> m_Status = new List<PixelText>();
        readonly PixelText m_Counter;
        readonly RectTransform m_Prompt;
        readonly PixelText m_PromptText;
        readonly int m_Total;

        public CVHud(CVGame game)
        {
            var data = game.data;
            m_Total = data.sections.Count;

            Sprite panel = CVUI.Sliced(game.pixelPanel, new Vector4(24, 24, 24, 24));
            Sprite bar = CVUI.Sliced(game.pixelBar, new Vector4(20, 20, 20, 20));
            Sprite pill = CVUI.Sliced(game.pixelPill, new Vector4(44, 26, 44, 26));
            Sprite square = CVUI.Sliced(game.pixelSquare, new Vector4(20, 20, 20, 20));

            var canvasGo = new GameObject("HUD (pixel)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(game.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            canvas.pixelPerfect = true;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;

            // ---- Left column: name plate + station buttons
            var column = CVUI.Anchor(CVUI.Rect("Left Column", root), new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -28), new Vector2(390, 0));
            CVUI.Layout<VerticalLayoutGroup>(column.gameObject, 0, 0, 0, 0, 10, true, true, true, false);
            CVUI.Fit(column.gameObject, false, true);

            var plate = CVUI.Image(column, "Name Plate", panel, Color.white);
            plate.pixelsPerUnitMultiplier = k_PixelScale;
            CVUI.Layout<VerticalLayoutGroup>(plate.gameObject, 24, 20, 22, 26, 10, true, true, true, false);
            var name = CVUI.Pixel(plate.transform, data.fullName, 4, k_Ink);
            name.shadowColor = k_Gold;
            CVUI.Pixel(plate.transform, data.headline, 2, k_Muted);
            CVUI.Pixel(plate.transform, "3D CV · " + data.location, 2, new Color(0.45f, 0.47f, 0.5f));

            var header = CVUI.Pixel(column, "STOPS", 2, Color.white);
            header.shadowColor = new Color(0, 0, 0, 0.7f);
            CVUI.Size(header, -1, 22);

            for (int i = 0; i < data.sections.Count; i++)
            {
                int index = i;
                var section = data.sections[i];
                var btnImg = CVUI.Image(column, "Stop " + (i + 1), bar, Color.white);
                btnImg.pixelsPerUnitMultiplier = k_PixelScale;
                CVUI.Size(btnImg, -1, 52);
                var hl = CVUI.Layout<HorizontalLayoutGroup>(btnImg.gameObject, 12, 16, 8, 8, 12, true, true, false, false);
                hl.childAlignment = TextAnchor.MiddleLeft;

                var chip = CVUI.Image(btnImg.transform, "Chip", square, section.accent);
                chip.pixelsPerUnitMultiplier = k_PixelScale * 1.5f;
                CVUI.Size(chip, 34, 34);
                var num = CVUI.Pixel(chip.transform, (i + 1).ToString(), 3, Color.white, TextAnchor.MiddleCenter);
                num.shadowColor = new Color(0, 0, 0, 0.45f);
                CVUI.Stretch(num.rectTransform, 1, 0, 0, 1);
                num.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

                var label = CVUI.Pixel(btnImg.transform, section.pixelLabel, 3, k_Ink);
                label.dropShadow = false;
                CVUI.Size(label, -1, -1, 1);

                var status = CVUI.Pixel(btnImg.transform, "", 2, k_Seen, TextAnchor.MiddleRight);
                status.dropShadow = false;
                CVUI.Size(status, 46, -1);
                m_Status.Add(status);

                var btn = btnImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = btnImg;
                var colors = btn.colors;
                colors.highlightedColor = new Color(1f, 0.93f, 0.72f);
                colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
                colors.selectedColor = Color.white;
                colors.fadeDuration = 0.05f;
                btn.colors = colors;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() => game.TravelTo(index));
            }

            // ---- Top right: visited counter
            var counter = CVUI.Image(root, "Visited Counter", bar, Color.white);
            counter.pixelsPerUnitMultiplier = k_PixelScale;
            CVUI.Anchor(counter.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -28), Vector2.zero);
            CVUI.Layout<HorizontalLayoutGroup>(counter.gameObject, 24, 24, 18, 20, 0, true, true, false, false);
            CVUI.Fit(counter.gameObject);
            m_Counter = CVUI.Pixel(counter.transform, "", 3, k_Ink);
            m_Counter.shadowColor = k_Gold;

            // ---- Bottom centre: controls
            var help = CVUI.Image(root, "Controls", bar, Color.white);
            help.pixelsPerUnitMultiplier = k_PixelScale;
            CVUI.Anchor(help.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), Vector2.zero);
            CVUI.Layout<HorizontalLayoutGroup>(help.gameObject, 26, 26, 16, 18, 0, true, true, false, false);
            CVUI.Fit(help.gameObject);
            var helpText = CVUI.Pixel(help.transform,
                "CLICK: WALK / GO TO STOP    WASD: MOVE    SHIFT: RUN    E: READ CV\n" +
                "TAB: NEXT STOP    1-" + m_Total + ": JUMP    RIGHT-DRAG: ORBIT    WHEEL: ZOOM    ESC: CLOSE",
                2, k_Muted, TextAnchor.MiddleCenter);
            helpText.dropShadow = false;

            // ---- Prompt pill above the controls
            var prompt = CVUI.Image(root, "Prompt", pill, Color.white);
            prompt.pixelsPerUnitMultiplier = k_PixelScale;
            CVUI.Anchor(prompt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 118), Vector2.zero);
            CVUI.Layout<HorizontalLayoutGroup>(prompt.gameObject, 40, 40, 20, 24, 0, true, true, false, false);
            CVUI.Fit(prompt.gameObject);
            m_PromptText = CVUI.Pixel(prompt.transform, "", 3, Color.white, TextAnchor.MiddleCenter);
            m_PromptText.shadowColor = new Color(0f, 0.25f, 0.05f, 0.7f);
            m_Prompt = prompt.rectTransform;

            SetVisitedCount(0);
        }

        public void SetVisited(int index, bool visited)
        {
            if (index >= 0 && index < m_Status.Count) m_Status[index].text = visited ? "SEEN" : "";
        }

        public void SetVisitedCount(int n)
        {
            m_Counter.text = n >= m_Total ? "ALL " + m_Total + " STOPS SEEN!" : "VISITED " + n + "/" + m_Total;
        }

        public void SetPrompt(string text)
        {
            bool show = !string.IsNullOrEmpty(text);
            if (m_Prompt.gameObject.activeSelf != show) m_Prompt.gameObject.SetActive(show);
            if (show) m_PromptText.text = text;
        }

        public void Tick()
        {
            if (m_Prompt.gameObject.activeSelf)
                m_Prompt.anchoredPosition = new Vector2(0, 118 + Mathf.Round(Mathf.Sin(Time.unscaledTime * 4f) * 3f));
        }
    }
}
