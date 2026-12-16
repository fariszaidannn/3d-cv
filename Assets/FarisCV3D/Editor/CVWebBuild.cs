using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace FarisCV3D.Editor
{
    /// <summary>Builds the 3D CV for the web into docs/, which GitHub Pages serves.</summary>
    public static class CVWebBuild
    {
        const string OutputDir = "docs";
        const string MaterialsDir = "Assets/FarisCV3D/Generated/Materials/";

        /// <summary>Materials the scene builder gives emission (the highlight's colour is driven at runtime).</summary>
        static readonly string[] GlowMaterials = { "CV_Gold", "CV_Marker", "CV_Nature_Highlight" };

        [MenuItem("Faris CV/Build WebGL To docs (GitHub Pages)", priority = 60)]
        public static void Build()
        {
            var previousTarget = EditorUserBuildSettings.activeBuildTarget;
            var previousGroup = BuildPipeline.GetBuildTargetGroup(previousTarget);

            // Switch first, so the material/settings fixes below are what actually gets built.
            if (previousTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

            // GitHub Pages cannot set Content-Encoding headers, so ship compressed files and let the
            // Unity loader decompress them in the browser.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "PROJECT:FarisCV"; // Assets/WebGLTemplates/FarisCV: full-window page
            PlayerSettings.runInBackground = true;

            DisableAdditionalLightShadows();
            RestoreEmission();
            AssetDatabase.SaveAssets();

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
                // Stop GitHub Pages from running Jekyll over the build.
                File.WriteAllText(Path.Combine(OutputDir, ".nojekyll"), "");
                Debug.Log($"[FarisCV3D] WebGL build succeeded: {s.totalSize / (1024f * 1024f):0.0} MB in {OutputDir}/ ({s.totalTime.TotalSeconds:0}s).");
            }
            else
            {
                Debug.LogError($"[FarisCV3D] WebGL build {s.result}: {s.totalErrors} error(s). See the Console.");
            }

            if (previousTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(previousGroup, previousTarget);
            RestoreEmission();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// No light in the scene except the sun casts shadows. If URP still supports additional-light
        /// shadows, the web build can end up with shaders that sample an additional-light shadow atlas
        /// that is never rendered; WebGL rejects those draws, so every lit object disappears.
        /// </summary>
        static void DisableAdditionalLightShadows()
        {
            var assets = new System.Collections.Generic.HashSet<RenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline) assets.Add(GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.count; i++)
            {
                var rp = QualitySettings.GetRenderPipelineAssetAt(i);
                if (rp) assets.Add(rp);
            }
            foreach (var rp in assets)
            {
                var so = new SerializedObject(rp);
                var prop = so.FindProperty("m_AdditionalLightShadowsSupported");
                if (prop == null || !prop.boolValue) continue;
                prop.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rp);
                Debug.Log($"[FarisCV3D] Turned off additional-light shadows in {rp.name}.");
            }
        }

        /// <summary>
        /// Puts the emission keyword back on the glowing materials. Unity re-validates materials when
        /// switching platforms and can drop it, which would remove the gold glow and the highlights.
        /// </summary>
        public static void RestoreEmission()
        {
            foreach (var name in GlowMaterials)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + name + ".mat");
                if (!m) continue;
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(m);
            }
        }
    }
}
