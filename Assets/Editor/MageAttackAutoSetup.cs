using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class MageAttackAutoSetup
{
    private const string DemoScenePath = "Assets/Scenes/MageAttackDemo.unity";
    private const string RequiredSetupVersion = "2026-05-08-enemy-reset-after-player-death-v36";
    private const string SetupVersionKey = "MageAttackUnity.AutoSetupVersion";
    private const string IdleFrameFolderPath = "Assets/GameAssets/02_Character/Mage/Idle";

    static MageAttackAutoSetup()
    {
        EditorApplication.delayCall += RunOnceWhenProjectOpens;
    }

    private static void RunOnceWhenProjectOpens()
    {
        if (!Directory.Exists(IdleFrameFolderPath))
        {
            return;
        }

        if (EditorPrefs.GetString(SetupVersionKey, string.Empty) == RequiredSetupVersion)
        {
            OpenDemoSceneIfUnityIsShowingAnUntitledScene();
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= RunAfterPlayMode;
            EditorApplication.playModeStateChanged += RunAfterPlayMode;
            return;
        }

        MageAttackSetup.SetupFromSpriteSheet();
        EditorPrefs.SetString(SetupVersionKey, RequiredSetupVersion);
        OpenDemoSceneIfUnityIsShowingAnUntitledScene();
    }

    private static void RunAfterPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode)
        {
            return;
        }

        EditorApplication.playModeStateChanged -= RunAfterPlayMode;
        EditorApplication.delayCall += RunOnceWhenProjectOpens;
    }

    private static void OpenDemoSceneIfUnityIsShowingAnUntitledScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!File.Exists(DemoScenePath) || !string.IsNullOrEmpty(activeScene.path))
        {
            return;
        }

        EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
    }
}
