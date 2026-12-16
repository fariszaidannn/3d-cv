using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FarisCV3D.Editor
{
    /// <summary>Builds the 3D CV for the web into docs/, which GitHub Pages serves.</summary>
    public static class CVWebBuild
    {
        const string OutputDir = "docs";

        [MenuItem("Faris CV/Build WebGL To docs (GitHub Pages)", priority = 60)]
        public static void Build()
        {
            var previousTarget = EditorUserBuildSettings.activeBuildTarget;
            var previousGroup = BuildPipeline.GetBuildTargetGroup(previousTarget);

            // GitHub Pages cannot set Content-Encoding headers, so ship gzip files and let the
            // Unity loader decompress them in the browser.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { CVSceneBuilder.ScenePath },
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            });

            var s = report.summary;
            if (s.result == BuildResult.Succeeded)
            {
                // Stop GitHub Pages from running Jekyll over the build (it would skip some files).
                File.WriteAllText(Path.Combine(OutputDir, ".nojekyll"), "");
                Debug.Log($"[FarisCV3D] WebGL build succeeded: {s.totalSize / (1024f * 1024f):0.0} MB in {OutputDir}/ ({s.totalTime.TotalSeconds:0}s).");
            }
            else
            {
                Debug.LogError($"[FarisCV3D] WebGL build {s.result}: {s.totalErrors} error(s). See the Console.");
            }

            // Put the editor back on the platform it was on.
            if (previousTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(previousGroup, previousTarget);
        }
    }
}
