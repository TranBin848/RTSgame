using UnityEditor;
using UnityEngine;
public sealed class SpriteEmissionMaterialInspector : ShaderGUI
{
    public override void OnGUI(MaterialEditor editor, MaterialProperty[] properties)
    {
        EditorGUI.BeginChangeCheck();
        base.OnGUI(editor, properties);
        if (!EditorGUI.EndChangeCheck()) return;
        foreach (var user in Resources.FindObjectsOfTypeAll<RTS.WorldGlow.SpriteGlow>())
        {
            if (EditorUtility.IsPersistent(user) || user.EmissionMaterial == null) continue;
            foreach (var target in editor.targets)
                if (user.EmissionMaterial == target) user.RefreshPresentation();
        }
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
    }
}
