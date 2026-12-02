using UnityEditor;
using UnityEngine;
[CustomEditor(typeof(RTS.WorldGlow.SpriteGlow))]
public sealed class SpriteGlowInspector : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var material = serializedObject.FindProperty("m_EmissionMaterial");
        EditorGUILayout.PropertyField(material);
        if (material.objectReferenceValue == null)
            foreach (var name in new[] { "m_ColorMode", "m_Color", "m_Intensity", "m_Radius" })
                EditorGUILayout.PropertyField(serializedObject.FindProperty(name));
        else EditorGUILayout.HelpBox("Chỉnh màu, intensity và radius trên Emission Material. Các prefab dùng chung material sẽ nhận cùng thông số.", MessageType.Info);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Rhythm"));
        serializedObject.ApplyModifiedProperties();
    }
}
