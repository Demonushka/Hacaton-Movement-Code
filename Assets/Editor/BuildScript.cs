using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    [MenuItem("Aetheria/Prepare game content")]
    public static void Prepare()
    {
        RhythmContentBuilder.Generate();
        ArenaContentBuilder.Generate();
        AssetDatabase.SaveAssets();
        Debug.Log("Aetheria: музыкальные треки, карты нот и заклинания готовы.");
    }

    [MenuItem("Aetheria/Build Windows")]
    public static void BuildWindows()
    {
        Prepare();
        PlayerSettings.productName = "Aetheria";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Aetheria/Aetheria.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        bool success = report.summary.result == BuildResult.Succeeded;
        if (success) Debug.Log("Aetheria: Windows build ready: " + path);
        else Debug.LogError("Aetheria: Windows build failed: " + report.summary.result);
        if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
    }

    public static string ApkPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Android/Aetheria-Polish.apk"));

    public static void BuildAndroid()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.Tritropy.TriTropy");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = ApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        AndroidMobileBuild.ApplyAppIcon();
        Debug.Log("Aetheria: сборка APK → " + ApkPath);
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Aetheria: сборка не удалась, " + summary.result + ", ошибок " + summary.totalErrors);
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
            return;
        }

        Debug.Log("Aetheria: APK готов, " + summary.totalSize + " байт, " + ApkPath);
        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }
}
