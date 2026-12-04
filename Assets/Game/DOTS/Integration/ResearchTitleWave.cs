using UnityEngine;
using UnityEngine.UI;

public sealed class ResearchTitleWave : BaseMeshEffect
{
    void LateUpdate() => graphic.SetVerticesDirty();

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;
        float phase = Time.unscaledTime * 6;
        UIVertex vertex = default;
        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            vertex.position.y += 3f * Mathf.Sin(phase - (i / 4) * .46f);
            mesh.SetUIVertex(vertex, i);
        }
    }
}
