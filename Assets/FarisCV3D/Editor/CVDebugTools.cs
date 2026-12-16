using UnityEditor;
using UnityEngine;

namespace FarisCV3D.Editor
{
    /// <summary>Play-mode helpers for checking the scene: screenshots and jumping to stops.</summary>
    public static class CVDebugTools
    {
        const string ShotPath = "Temp/FarisCV3D_Screenshot.png";

        [MenuItem("Faris CV/Debug/Save Game View Screenshot", priority = 100)]
        static void Shot()
        {
            ScreenCapture.CaptureScreenshot(ShotPath);
            Debug.Log("[FarisCV3D] Screenshot saved to " + System.IO.Path.GetFullPath(ShotPath));
        }

        [MenuItem("Faris CV/Debug/Travel To Next Stop", priority = 101)]
        static void Next()
        {
            var game = Object.FindAnyObjectByType<CVGame>();
            if (!game) return;
            var popup = game.stations.Count;
            int target = 0;
            for (int i = 0; i < game.stations.Count; i++)
                if (game.stations[i].Visited) target = i + 1;
            game.TravelTo(target % popup);
        }

        [MenuItem("Faris CV/Debug/Close Popup", priority = 102)]
        static void Close()
        {
            var game = Object.FindAnyObjectByType<CVGame>();
            if (game) game.ClosePopup();
        }

        [MenuItem("Faris CV/Debug/Save Game View Screenshot", true)]
        [MenuItem("Faris CV/Debug/Travel To Next Stop", true)]
        [MenuItem("Faris CV/Debug/Close Popup", true)]
        static bool PlayingOnly() => EditorApplication.isPlaying;
    }
}
