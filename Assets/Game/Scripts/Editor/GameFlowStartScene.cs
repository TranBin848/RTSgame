using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class GameFlowStartScene
{
    const string MenuPath = "RTS/Game Flow/Bắt đầu Play từ MainMenu";
    const string PostProcessingPreviewPath = "Assets/Scenes/PostProcessingPreview.unity";
    const string CombatTestPath = "Assets/Scenes/CombatTest.unity";
    static string PreferenceKey => Application.dataPath + ".StartFromMainMenu";

    static GameFlowStartScene()
    {
        EditorSceneManager.activeSceneChangedInEditMode += (_, _) => Apply();
        Apply();
    }

    static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene().path;
        EditorSceneManager.playModeStartScene = scene != PostProcessingPreviewPath && scene != CombatTestPath
            && EditorPrefs.GetBool(PreferenceKey, true)
            ? AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity") : null;
    }

    [MenuItem(MenuPath)]
    static void Toggle()
    {
        EditorPrefs.SetBool(PreferenceKey, !EditorPrefs.GetBool(PreferenceKey, true));
        Apply();
    }

    [MenuItem(MenuPath, true)]
    static bool ValidateToggle()
    {
        Menu.SetChecked(MenuPath, EditorPrefs.GetBool(PreferenceKey, true));
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
