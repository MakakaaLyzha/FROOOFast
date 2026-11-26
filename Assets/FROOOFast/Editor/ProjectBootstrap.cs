using System;
using System.IO;
using System.Linq;
using FroooFast;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace FroooFast.Editor
{
    public static class ProjectBootstrap
    {
        public const string RequiredVersion = "6000.3.29f1";
        private const string Root = "Assets/FROOOFast";
        private const string ScenePath = Root + "/Scenes/Startup.unity";
        private const string PipelinePath = Root + "/Settings/FROOOFastURP.asset";
        private const string RendererPath = Root + "/Settings/FROOOFastRenderer.asset";
        private const string Marker = Root + "/Settings/BootstrapVersion.txt";

        [InitializeOnLoadMethod]
        private static void ScheduleFirstImport()
        {
            // Explicit batch commands own their setup. Do not race -executeMethod.
            if (Application.isBatchMode || File.Exists(Marker)) return;
            EditorApplication.delayCall += TryFirstImport;
        }

        private static void TryFirstImport()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryFirstImport;
                return;
            }
            try
            {
                Prepare();
                Debug.Log("FROOO_SETUP_READY: open Assets/FROOOFast/Scenes/Startup.unity and press Play.");
            }
            catch (Exception exception) { Debug.LogException(exception); }
        }

        [MenuItem("FROOOFast/01 Prepare startup project")]
        public static void Prepare()
        {
            if (Application.unityVersion != RequiredVersion)
                throw new InvalidOperationException("Use Unity " + RequiredVersion + ", found " + Application.unityVersion);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Leave Play Mode before preparing the project.");

            Directory.CreateDirectory(Root + "/Settings");
            Directory.CreateDirectory(Root + "/Materials");
            AssetDatabase.Refresh();
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                // Public URP factory initializes package resources. Save renderer separately.
                pipeline = UniversalRenderPipelineAsset.Create();
                var renderer = pipeline.rendererDataList[0];
                renderer.name = "FROOOFastRenderer";
                if (AssetDatabase.LoadMainAssetAtPath(RendererPath) != null)
                    throw new InvalidOperationException("Renderer exists without its pipeline. Inspect it before retrying.");
                AssetDatabase.CreateAsset(renderer, RendererPath);
                pipeline.name = "FROOOFastURP";
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            PlayerSettings.companyName = "FROOOFast";
            PlayerSettings.productName = "FROOOFast";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";

            // Only this startup scene is touched. No future gameplay scenes are regenerated.
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var roots = scene.GetRootGameObjects();
            var camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Single();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new InvalidOperationException("URP Lit shader is missing.");
            foreach (var meshRenderer in roots.SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true)))
            {
                var material = meshRenderer.sharedMaterial;
                if (material == null) throw new InvalidOperationException("Missing startup material.");
                material.shader = lit;
                EditorUtility.SetDirty(material);
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.52f, .6f, .5f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            File.WriteAllText(Marker, "1\n");
            AssetDatabase.ImportAsset(Marker);
        }

        [MenuItem("FROOOFast/02 Validate startup scene")]
        public static void Validate()
        {
            if (Application.unityVersion != RequiredVersion) throw new Exception("Editor version mismatch.");
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
                throw new Exception("Default render pipeline is not URP.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                if (roots.SelectMany(r => r.GetComponentsInChildren<FroooStartup>(true)).Count() != 1)
                    throw new Exception("Expected one startup controller.");
                if (roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Count() != 1)
                    throw new Exception("Expected one startup camera.");
                foreach (var root in roots)
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) != 0)
                        throw new Exception("Missing script: " + transform.name);
            }
            finally { if (!wasOpen) EditorSceneManager.CloseScene(scene, true); }
            Debug.Log("FROOO_EDITOR_STRUCTURE_PASS (not a Play Mode test)");
        }

        [MenuItem("FROOOFast/03 Build startup Windows x64")]
        public static void BuildWindows()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                throw new Exception("Switch the active target to Windows x64 first.");
            Prepare();
            Validate();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new Exception("Windows build support is not installed.");
            Directory.CreateDirectory("Builds/Windows-x64");
            Directory.CreateDirectory("BuildReports");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows-x64/FROOOFast.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development | BuildOptions.StrictMode
            });
            File.WriteAllText("BuildReports/build-summary.txt",
                "UTC=" + DateTime.UtcNow.ToString("O") + "\nUnity=" + Application.unityVersion +
                "\nResult=" + report.summary.result + "\nErrors=" + report.summary.totalErrors +
                "\nWarnings=" + report.summary.totalWarnings + "\nPath=" + report.summary.outputPath);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Windows build failed. Read BuildReports/build-summary.txt and the Editor log.");
            Debug.Log("FROOO_BUILD_PASS (Player launch is a separate check)");
        }
    }
}
