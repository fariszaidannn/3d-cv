using System.IO;
using UnityEditor;
using UnityEngine;

namespace FarisCV3D.Editor
{
    /// <summary>
    /// One-shot self test, started by creating Temp/FarisCV3D_Verify.flag: rebuilds the scene,
    /// plays it, walks to two stops and saves screenshots of each step in Temp/.
    /// </summary>
    [InitializeOnLoad]
    static class CVVerify
    {
        const string Flag = "Temp/FarisCV3D_Verify.flag";
        const string StageKey = "FarisCV3D.Verify.Stage";
        static double s_T0;

        static int Stage
        {
            get => SessionState.GetInt(StageKey, 0);
            set { SessionState.SetInt(StageKey, value); s_T0 = EditorApplication.timeSinceStartup; }
        }

        static CVVerify()
        {
            if (File.Exists(Flag))
            {
                File.Delete(Flag);
                Stage = 1;
            }
            s_T0 = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }

        static bool PopupOpen()
        {
            var root = GameObject.Find("CV Popup");
            return root && root.activeInHierarchy && root.GetComponent<CanvasGroup>().blocksRaycasts;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r) return r; }
            return null;
        }

        static void Diagnose()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            Debug.Log($"[FarisCV3D] Verify: EventSystem={(es ? es.name : "none")} module={(es && es.currentInputModule ? es.currentInputModule.GetType().Name : "none")}");
            if (es && es.currentInputModule is UnityEngine.InputSystem.UI.InputSystemUIInputModule m)
                Debug.Log($"[FarisCV3D] Verify: actions={(m.actionsAsset ? m.actionsAsset.name : "null")} point={(m.point != null && m.point.action != null && m.point.action.enabled)} click={(m.leftClick != null && m.leftClick.action != null && m.leftClick.action.enabled)}");
        }

        /// <summary>Raycasts at a button like the EventSystem does, then sends down/up/click to whatever is on top.</summary>
        static void ClickUI(string name)
        {
            var root = GameObject.Find("CV Popup");
            var t = root ? FindDeep(root.transform, name) as RectTransform : null;
            if (!t) { Debug.LogWarning("[FarisCV3D] Verify: no UI element " + name); return; }
            var es = UnityEngine.EventSystems.EventSystem.current;
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(null, t.TransformPoint(t.rect.center));
            var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = sp, button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(ped, hits);
            string top = string.Join(", ", hits.GetRange(0, Mathf.Min(3, hits.Count)).ConvertAll(h => h.gameObject.name));
            Debug.Log($"[FarisCV3D] Verify: click '{name}' at {sp}: top hits = {top}");
            if (hits.Count == 0) return;
            var target = hits[0].gameObject;
            ped.pointerCurrentRaycast = ped.pointerPressRaycast = hits[0];
            var press = UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(target, ped, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
            var click = UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(target);
            ped.pointerPress = press ? press : click;
            ped.rawPointerPress = target;
            ped.eligibleForClick = true;
            UnityEngine.EventSystems.ExecuteEvents.Execute(ped.pointerPress, ped, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(click, ped, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        }

        static double Elapsed => EditorApplication.timeSinceStartup - s_T0;

        static void Shot(string name)
        {
            ScreenCapture.CaptureScreenshot("Temp/" + name);
            Debug.Log("[FarisCV3D] Verify screenshot: Temp/" + name);
        }

        static void Tick()
        {
            if (Stage >= 2 && EditorApplication.isPlaying)
            {
                // Keep the game ticking and the Game view drawing while Unity is in the background.
                EditorApplication.QueuePlayerLoopUpdate();
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            }
            var game = EditorApplication.isPlaying ? Object.FindAnyObjectByType<CVGame>() : null;
            switch (Stage)
            {
                case 1:
                    if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
                    if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode || Elapsed < 1) return;
                    Stage = 2;
                    CVSceneBuilder.Build(enterPlayMode: true);
                    break;
                case 2:
                    if (!game || Elapsed < 5) return;
                    Shot("Verify_1_world.png");
                    Stage = 3;
                    break;
                case 3:
                    if (!game || Elapsed < 1) return;
                    game.TravelTo(1);
                    Stage = 4;
                    break;
                case 4:
                    if (!game || Elapsed < 7) return;
                    Shot("Verify_2_popup_work.png");
                    Stage = 5;
                    break;
                case 5:
                    if (!game || Elapsed < 1) return;
                    Diagnose();
                    ClickUI("Next Button");          // should close the card and walk to stop 3
                    Stage = 6;
                    break;
                case 6:
                    if (!game || Elapsed < 8) return;
                    Shot("Verify_3_after_next.png");
                    Debug.Log("[FarisCV3D] Verify: after Next, popup open = " + PopupOpen());
                    Stage = 7;
                    break;
                case 7:
                    if (!game || Elapsed < 1) return;
                    ClickUI("Close X");              // should close the card
                    Stage = 8;
                    break;
                case 8:
                    if (!game || Elapsed < 1) return;
                    Debug.Log("[FarisCV3D] Verify: after X, popup open = " + PopupOpen());
                    Shot("Verify_4_after_close.png");
                    game.TravelTo(4);
                    Stage = 9;
                    break;
                case 9:
                    if (!game || Elapsed < 8) return;
                    ClickUI("Close Button");         // footer Close
                    Stage = 10;
                    break;
                case 10:
                    if (!game || Elapsed < 1) return;
                    Debug.Log("[FarisCV3D] Verify: after footer Close, popup open = " + PopupOpen());
                    Debug.Log("[FarisCV3D] Verify finished.");
                    Stage = 0;
                    break;
            }
        }
    }
}
