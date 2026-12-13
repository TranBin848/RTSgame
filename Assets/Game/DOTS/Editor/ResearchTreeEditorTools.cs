#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ResearchTreeEditorTools
{
    [MenuItem("RTS/Progression/Configure Research Tree UI")]
    public static void ConfigureCurrentScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Configure the research tree outside Play Mode.");
        var root = UnityEngine.Object.FindFirstObjectByType<GameSceneCompositionRoot>();
        if (root == null) throw new InvalidOperationException("Open ProceduralGame with its scene composition root first.");
        Configure(root.GetComponent<GameManager>(), root);
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        EditorSceneManager.SaveScene(root.gameObject.scene);
    }

    public static void Configure(GameManager game, GameSceneCompositionRoot root)
    {
        var data = new SerializedObject(game);
        var hud = data.FindProperty("m_HUDCanvas").objectReferenceValue as GameObject;
        if (hud == null) throw new InvalidOperationException("Research tree requires the existing HUD.");
        var legacy = hud.transform.Find("ResearchPanel");
        if (legacy != null) legacy.gameObject.SetActive(false);
        var existing = hud.transform.Find("ResearchTree");
        if (!existing)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/UI/ResearchTree.prefab");
            existing = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, hud.transform)).transform;
        }
        var tree = existing.GetComponent<ResearchTreePanel>();
        if (!tree || !tree.GetComponentInChildren<SkillNodeView>(true))
            throw new InvalidOperationException("The HUD needs a configured ResearchTree prefab instance.");
        var rootData = new SerializedObject(root);
        rootData.FindProperty("m_ResearchTree").objectReferenceValue = tree;
        rootData.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(root); EditorUtility.SetDirty(tree);
    }
}
#endif
