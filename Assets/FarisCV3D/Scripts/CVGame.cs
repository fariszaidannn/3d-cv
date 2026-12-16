using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace FarisCV3D
{
    /// <summary>
    /// Ties everything together: reads the CVData asset, sets up the stations,
    /// builds the HUD and the pop-up, and turns mouse and keyboard input into goat movement.
    /// </summary>
    public class CVGame : MonoBehaviour
    {
        [Header("Content")]
        public CVData data;

        [Header("Scene")]
        public GoatController goat;
        public CVCameraFollow cameraFollow;
        [Tooltip("One per CVData section, in the same order.")]
        public List<CVStation> stations = new List<CVStation>();
        public Material ringMaterial;
        public Material markerMaterial;

        [Header("Pixel UI sprites (DEVNIK 2D UI Pixel Buttons)")]
        public Sprite pixelPanel;
        public Sprite pixelBar;
        public Sprite pixelPill;
        public Sprite pixelSquare;

        CVHud m_Hud;
        CVPopup m_Popup;
        Camera m_Camera;
        CVStation m_Hovered, m_Near;
        int m_LastIndex = -1;
        int m_VisitedCount;

        void Start()
        {
            if (!data || data.sections.Count == 0)
            {
                Debug.LogError("[FarisCV3D] CVGame has no CVData asset (or it has no sections).", this);
                enabled = false;
                return;
            }

            m_Camera = cameraFollow ? cameraFollow.GetComponent<Camera>() : Camera.main;
            EnsureEventSystem();

            for (int i = 0; i < stations.Count && i < data.sections.Count; i++)
            {
                stations[i].sectionIndex = i;
                stations[i].Init(data.sections[i], i + 1, ringMaterial, markerMaterial);
            }

            Font font = data.popupFont ? data.popupFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            m_Hud = new CVHud(this);
            m_Popup = new CVPopup(this, font);
            m_Hud.SetPrompt("CLICK A GLOWING TREE OR ROCK TO READ MY CV");

            if (goat) goat.ArrivedAtStation += OnArrived;
        }

        void OnDestroy()
        {
            if (goat) goat.ArrivedAtStation -= OnArrived;
        }

        /// <summary>
        /// Makes sure UI clicks reach the buttons: there must be an EventSystem, and its Input System
        /// module must have its point/click actions. Without them uGUI never sees the mouse.
        /// </summary>
        static void EnsureEventSystem()
        {
            var es = EventSystem.current ? EventSystem.current : FindAnyObjectByType<EventSystem>();
            if (!es) es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            if (!es.TryGetComponent<InputSystemUIInputModule>(out var module))
                module = es.gameObject.AddComponent<InputSystemUIInputModule>();
            if (!module.point || module.point.action == null || !module.leftClick || module.leftClick.action == null)
                module.AssignDefaultActions();
        }

        // ------------------------------------------------------------ actions

        /// <summary>Walk to station <paramref name="index"/> and open its CV section on arrival.</summary>
        public void TravelTo(int index)
        {
            if (index < 0 || index >= stations.Count) return;
            var st = stations[index];
            m_LastIndex = index;
            if (m_Popup.IsOpen) ClosePopup();

            Vector3 approach = st.ApproachPoint(goat.transform.position);
            if (Vector3.Distance(Flat(goat.transform.position), Flat(approach)) < 0.4f)
                OnArrived(st);
            else
                goat.GoTo(approach, st);
        }

        public void OpenSection(CVStation st)
        {
            int i = stations.IndexOf(st);
            if (i < 0) return;
            m_LastIndex = i;
            goat.Stop();
            if (!st.Visited)
            {
                st.Visited = true;
                m_VisitedCount++;
                m_Hud.SetVisited(i, true);
                m_Hud.SetVisitedCount(m_VisitedCount);
            }
            m_Popup.Show(i);
            if (cameraFollow) cameraFollow.inputEnabled = false;
        }

        public void ClosePopup()
        {
            m_Popup.Hide();
            if (cameraFollow) cameraFollow.inputEnabled = true;
        }

        void OnArrived(CVStation st) => OpenSection(st);

        // ------------------------------------------------------------- update

        void Update()
        {
            if (m_Hud == null || m_Popup == null || !goat) return; // not started (or scripts were recompiled during Play)
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            m_Hud.Tick();

            if (m_Popup.IsOpen)
            {
                goat.SetManualInput(Vector2.zero, false);
                SetHovered(null);
                if (kb != null)
                {
                    if (kb.escapeKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) ClosePopup();
                    else if (kb.tabKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                        TravelTo((m_Popup.CurrentIndex + 1) % stations.Count);
                    else if (kb.leftArrowKey.wasPressedThisFrame)
                        TravelTo((m_Popup.CurrentIndex - 1 + stations.Count) % stations.Count);
                    else CheckNumberKeys(kb);
                }
                return;
            }

            // Keyboard steering.
            Vector2 move = Vector2.zero;
            bool run = false;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
                run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

                if (kb.tabKey.wasPressedThisFrame)
                {
                    int dir = run ? -1 : 1;
                    TravelTo(((m_LastIndex < 0 ? (dir > 0 ? -1 : 0) : m_LastIndex) + dir + stations.Count) % stations.Count);
                }
                CheckNumberKeys(kb);
                if ((kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) && m_Near)
                    OpenSection(m_Near);
            }
            goat.SetManualInput(move, run);

            // Mouse hover and click.
            bool overUI = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            CVStation hover = null;
            RaycastHit hit = default;
            bool gotHit = false;
            if (mouse != null && m_Camera && !overUI)
            {
                Ray ray = m_Camera.ScreenPointToRay(mouse.position.ReadValue());
                gotHit = Physics.Raycast(ray, out hit, 500f, ~0, QueryTriggerInteraction.Ignore);
                if (gotHit) hover = hit.collider.GetComponentInParent<CVStation>();
            }
            SetHovered(hover);

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !overUI && gotHit)
            {
                if (hover) TravelTo(stations.IndexOf(hover));
                else goat.GoTo(hit.point);
            }

            // Which station is the goat standing next to?
            CVStation near = null;
            float best = float.MaxValue;
            foreach (var s in stations)
            {
                float d = Vector3.Distance(Flat(goat.transform.position), Flat(s.Position));
                if (d < s.approachDistance + 1.2f && d < best) { best = d; near = s; }
            }
            if (near != m_Near)
            {
                if (m_Near) m_Near.Nearby = false;
                m_Near = near;
                if (m_Near) m_Near.Nearby = true;
            }

            if (m_Near) m_Hud.SetPrompt("PRESS E TO READ: " + m_Near.Label);
            else if (m_VisitedCount == 0) m_Hud.SetPrompt("CLICK A GLOWING TREE OR ROCK TO READ MY CV");
            else m_Hud.SetPrompt(null);
        }

        void CheckNumberKeys(Keyboard kb)
        {
            int n = Mathf.Min(9, stations.Count);
            for (int i = 0; i < n; i++)
            {
                if (kb[Key.Digit1 + i].wasPressedThisFrame || kb[Key.Numpad1 + i].wasPressedThisFrame)
                {
                    TravelTo(i);
                    return;
                }
            }
        }

        void SetHovered(CVStation s)
        {
            if (s == m_Hovered) return;
            if (m_Hovered) m_Hovered.Hovered = false;
            m_Hovered = s;
            if (m_Hovered) m_Hovered.Hovered = true;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
