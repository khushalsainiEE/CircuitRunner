using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CircuitRunner.EditorTools
{
    // One-time project setup and builds. Also available from the "Circuit Runner" menu in the editor.
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Circuit Runner/Set Up Project")]
        public static void Setup()
        {
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            PlayerSettings.companyName = "Khushal Saini";
            PlayerSettings.productName = "Circuit Runner";

            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                camGo.AddComponent<AudioListener>();
                camGo.transform.position = new Vector3(0, 0, -10);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.ImportAsset("Assets/Resources/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            Debug.Log("Circuit Runner: project set up. Open Assets/Scenes/Main.unity and press Play.");
        }

        [MenuItem("Circuit Runner/Clear My Best Runs")]
        public static void ClearRuns()
        {
            PlayerPrefs.DeleteKey("CircuitRunner.Runs");
            PlayerPrefs.DeleteKey("CircuitRunner.RunsPlayed");
            PlayerPrefs.Save();
            Debug.Log("Circuit Runner: best runs cleared for Play mode in the Editor.");
        }

        [MenuItem("Circuit Runner/Build WebGL")]
        public static void BuildWebGL()
        {
            // Small, fast-loading web build that works on any static host (GitHub Pages, Netlify, Vercel...).
            var web = UnityEditor.Build.NamedBuildTarget.WebGL;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;   // no special server headers needed
            PlayerSettings.WebGL.dataCaching = true;             // second visit loads from the browser cache
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.initialMemorySize = 32;          // MB; grows only if needed
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Linear; // grow in small steps, not by doubling
            PlayerSettings.WebGL.linearMemoryGrowthStep = 16;     // MB per step
            PlayerSettings.WebGL.maximumMemorySize = 256;         // MB; hard cap (the game needs far less)
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.LowPower; // integrated GPU is plenty for 2D
            for (int q = 0; q < QualitySettings.names.Length; q++) { QualitySettings.SetQualityLevel(q, false); QualitySettings.antiAliasing = 0; } // pixel art needs no MSAA buffers
            PlayerSettings.WebGL.template = "APPLICATION:Minimal"; // just the game canvas, easy to embed
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(web, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.runInBackground = false;               // pauses when the tab is hidden
            Build(BuildTarget.WebGL, "Builds/WebGL");
        }

        [MenuItem("Circuit Runner/Build Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/CircuitRunner.exe");

        static void Build(BuildTarget target, string path)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None
            });
            Debug.Log($"Circuit Runner build {target}: {report.summary.result}, {report.summary.totalErrors} errors -> {path}");
        }
    }
}
