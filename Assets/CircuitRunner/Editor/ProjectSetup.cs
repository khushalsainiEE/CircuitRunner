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
        public static void BuildWebGL() => Build(BuildTarget.WebGL, "Builds/WebGL");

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
