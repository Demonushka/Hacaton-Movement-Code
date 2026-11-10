using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class TrailSceneSetup
{
    const string Flag = "tri_tropy_scene_v2";
    const string Path = "Assets/Scenes/Main.unity";

    static TrailSceneSetup()
    {
        EditorApplication.delayCall += Ensure;
    }

    static void Ensure()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (EditorApplication.isCompiling)
        {
            EditorApplication.delayCall += Ensure;
            return;
        }
        if (SessionState.GetBool(Flag, false))
            return;

        SessionState.SetBool(Flag, true);
        try
        {
            if (!System.IO.File.Exists(Path))
            {
                Debug.Log("Aetheria: нет сцены Assets/Scenes/Main.unity.");
                return;
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Path, true) };
            PlayerSettings.productName = "Aetheria";

            var active = EditorSceneManager.GetActiveScene();
            bool canSwitch = !active.isDirty &&
                             (string.IsNullOrEmpty(active.path) ||
                              active.path.EndsWith("Main.unity"));
            if (!canSwitch)
            {
                Debug.Log("Aetheria: сцена готова в Assets/Scenes/Main.unity. Откройте её и нажмите Play.");
                return;
            }

            var opened = EditorSceneManager.OpenScene(Path, OpenSceneMode.Single);
            if (Object.FindAnyObjectByType<TrailGame>() == null)
            {
                var go = new GameObject("Trail Game");
                go.AddComponent<TrailGame>();
                EditorSceneManager.MarkSceneDirty(opened);
                EditorSceneManager.SaveScene(opened);
            }
            Debug.Log("Aetheria: сцена Main собрана. Нажмите Play.");
        }
        catch (System.Exception e)
        {
            SessionState.SetBool(Flag, false);
            Debug.LogException(e);
        }
    }
}
