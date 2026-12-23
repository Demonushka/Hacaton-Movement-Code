using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class AetheriaValidation
{
    static AetheriaValidation()
    {
        EditorApplication.playModeStateChanged += StateChanged;
    }

    [MenuItem("Aetheria/Run play checks")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildScript.Prepare();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        foreach (var root in scene.GetRootGameObjects())
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) != 0)
                    throw new System.InvalidOperationException("Missing scene component: " + node.name);
        if (Application.isBatchMode)
        {
            RunStandalone();
            return;
        }
        SessionState.SetBool("aetheria_check_pending", true);
        SessionState.SetBool("aetheria_check_success", false);
        EditorApplication.EnterPlaymode();
    }

    private static void RunStandalone()
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        string path = Path.Combine(root, "Builds/AetheriaChecks/AetheriaChecks.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Aetheria check build failed: " + report.summary.result);
            EditorApplication.Exit(1);
            return;
        }
        string log = Path.Combine(root, "Logs/AetheriaChecksPlayer.log");
        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path)
        {
            Arguments = "-batchmode -aetheria-checks -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -logFile \"" + log + "\"",
            UseShellExecute = false
        });
        if (!process.WaitForExit(180000))
        {
            process.Kill();
            Debug.LogError("Aetheria play checks timed out. See " + log);
            EditorApplication.Exit(1);
            return;
        }
        Debug.Log(process.ExitCode == 0 ? "AETHERIA_PLAY_CHECKS_PASS" : "AETHERIA_PLAY_CHECKS_FAIL — " + log);
        EditorApplication.Exit(process.ExitCode == 0 ? 0 : 1);
    }

    private static void StateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("aetheria_check_pending", false))
            new GameObject("Aetheria play checks").AddComponent<AcademyPlayChecks>();
        if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool("aetheria_check_pending", false)) return;
        bool success = SessionState.GetBool("aetheria_check_success", false);
        SessionState.SetBool("aetheria_check_pending", false);
        Debug.Log(success ? "AETHERIA_PLAY_CHECKS_PASS" : "AETHERIA_PLAY_CHECKS_FAIL");
        if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
    }
}
