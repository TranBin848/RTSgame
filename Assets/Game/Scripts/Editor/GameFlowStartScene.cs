using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class GameFlowStartScene
{
    const string MenuPath = "RTS/Game Flow/Bắt đầu Play từ MainMenu";
    static string PreferenceKey => Application.dataPath + ".StartFromMainMenu";

    static GameFlowStartScene() => Apply();

    static void Apply()
    {
        EditorSceneManager.playModeStartScene = EditorPrefs.GetBool(PreferenceKey, true)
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
