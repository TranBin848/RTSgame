using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Supplies padded geometry for material-controlled emission blur around a menu sprite.
[ExecuteAlways, RequireComponent(typeof(Image)), DisallowMultipleComponent]
public sealed class MenuEmissionRadius : BaseMeshEffect
{
    readonly List<UIVertex> m_Surface = new();
    float m_Radius = -1;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (graphic.canvas != null)
            graphic.canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
    }

    void LateUpdate()
    {
        var material = graphic.material;
        float radius = material != null && material.HasProperty("_EmissionRadius") ? material.GetFloat("_EmissionRadius") : 0;
        if (radius == m_Radius) return;
        m_Radius = radius;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper vertices)
    {
        if (!IsActive() || vertices.currentVertCount == 0) return;
        var material = graphic.material;
        float radius = material != null && material.HasProperty("_EmissionRadius") ? Mathf.Clamp(material.GetFloat("_EmissionRadius"), 0, 64) : 0;
        if (radius <= 0) return;
        m_Surface.Clear();
        vertices.GetUIVertexStream(m_Surface);
        Vector2 min = m_Surface[0].position, max = min;
        Vector2 uvMin = m_Surface[0].uv0, uvMax = uvMin;
        foreach (var vertex in m_Surface)
        {
            min = Vector2.Min(min, vertex.position); max = Vector2.Max(max, vertex.position);
            uvMin = Vector2.Min(uvMin, vertex.uv0); uvMax = Vector2.Max(uvMax, vertex.uv0);
        }
        Vector2 size = max - min;
        if (size.x <= 0 || size.y <= 0) return;
        Vector2 pixel = (uvMax - uvMin) / size;
        vertices.Clear();
        var template = m_Surface[0];
        template.uv1 = new Vector4(pixel.x, pixel.y, 0, 1);
        template.uv2 = new Vector4(uvMin.x, uvMin.y, uvMax.x, uvMax.y);
        for (int i = 0; i < 4; i++)
        {
            bool right = i == 1 || i == 2;
            bool top = i >= 2;
            Vector2 position = new(right ? max.x + radius : min.x - radius, top ? max.y + radius : min.y - radius);
            template.position = new Vector3(position.x, position.y, template.position.z);
            template.uv0 = uvMin + (position - min) * pixel;
            vertices.AddVert(template);
        }
        vertices.AddTriangle(0, 1, 2); vertices.AddTriangle(0, 2, 3);
        int first = vertices.currentVertCount;
        foreach (var surface in m_Surface)
        {
            var vertex = surface;
            vertex.uv1 = Vector4.zero;
            vertices.AddVert(vertex);
        }
        for (int i = 0; i < m_Surface.Count; i += 3) vertices.AddTriangle(first + i, first + i + 1, first + i + 2);
    }
}
