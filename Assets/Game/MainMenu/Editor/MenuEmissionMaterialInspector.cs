using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class MenuEmissionMaterialInspector : ShaderGUI
{
    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        EditorGUI.BeginChangeCheck();
        base.OnGUI(materialEditor, properties);
        if (!EditorGUI.EndChangeCheck()) return;

        foreach (var graphic in Resources.FindObjectsOfTypeAll<Graphic>())
        {
            if (EditorUtility.IsPersistent(graphic) || !graphic.gameObject.scene.IsValid()) continue;
            foreach (var target in materialEditor.targets)
                if (graphic.material == target)
                {
                    graphic.SetMaterialDirty();
                    graphic.SetVerticesDirty();
                }
        }

        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
    }
}
