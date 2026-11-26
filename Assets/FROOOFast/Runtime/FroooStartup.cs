using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace FroooFast
{
    /// <summary>Task 01 only: visible startup and an optional, self-closing player smoke check.</summary>
    public sealed class FroooStartup : MonoBehaviour
    {
        private bool _runtimeError;
        private bool _smokeTest;
        private string _reportPath;
        private int _firstFrame;
        private int _renderedFrames;

        [Serializable]
        private sealed class SmokeReport
        {
            public string check = "startup-player-only";
            public string utc;
            public string unity;
            public string platform;
            public string scene;
            public bool passed;
            public bool isEditor;
            public bool urpAssigned;
            public int frames;
            public int renderedFrames;
            public int width;
            public int height;
        }

        private void Awake()
        {
            Application.logMessageReceived += OnLog;
            RenderPipelineManager.endFrameRendering += OnFrameRendered;
            var arguments = Environment.GetCommandLineArgs();
            _smokeTest = Array.IndexOf(arguments, "--frooo-smoke-test") >= 0;
            for (var i = 0; i + 1 < arguments.Length; i++)
                if (arguments[i] == "--frooo-smoke-output") _reportPath = arguments[i + 1];
            _firstFrame = Time.frameCount;
        }

        private IEnumerator Start()
        {
            Debug.Log("FROOO_STARTUP_READY | " + Application.unityVersion);
            if (!_smokeTest) yield break;

            // Use a graphical Player, not -batchmode or -nographics, to exercise rendering.
            yield return new WaitForSecondsRealtime(3f);
            var report = new SmokeReport
            {
                utc = DateTime.UtcNow.ToString("O"),
                unity = Application.unityVersion,
                platform = Application.platform.ToString(),
                scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                isEditor = Application.isEditor,
                urpAssigned = GraphicsSettings.currentRenderPipeline != null,
                frames = Time.frameCount - _firstFrame,
                renderedFrames = _renderedFrames,
                width = Screen.width,
                height = Screen.height
            };
            report.passed = !_runtimeError && !report.isEditor && report.urpAssigned &&
                            report.frames >= 2 && report.renderedFrames >= 2 &&
                            SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
                            report.width > 0 && report.height > 0 &&
                            report.scene == "Startup" &&
                            Application.platform == RuntimePlatform.WindowsPlayer;
            try
            {
                if (string.IsNullOrWhiteSpace(_reportPath))
                    _reportPath = Path.Combine(Application.persistentDataPath, "startup-smoke.json");
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_reportPath)));
                File.WriteAllText(_reportPath, JsonUtility.ToJson(report, true));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                report.passed = false;
            }

            Debug.Log(report.passed ? "FROOO_SMOKE_PASS" : "FROOO_SMOKE_FAIL");
            Application.Quit(report.passed ? 0 : 1);
        }

        private void OnGUI()
        {
            var scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            var heading = new GUIStyle(GUI.skin.label) { fontSize = 42, fontStyle = FontStyle.Bold };
            var body = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            GUI.Box(new Rect(35, 35, 600, 240), GUIContent.none);
            GUI.Label(new Rect(60, 55, 550, 65), "FROOOFast", heading);
            GUI.Label(new Rect(60, 125, 550, 75),
                "Task 01 - Unity startup scene\nNo racing gameplay has been implemented yet.", body);
            if (GUI.Button(new Rect(60, 215, 160, 40), "Exit"))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        private void OnLog(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                _runtimeError = true;
        }

        private void OnFrameRendered(ScriptableRenderContext context, Camera[] cameras)
        {
            if (cameras.Length > 0) _renderedFrames++;
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            RenderPipelineManager.endFrameRendering -= OnFrameRendered;
        }
    }
}
