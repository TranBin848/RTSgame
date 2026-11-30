using UnityEngine;
using UnityEngine.Rendering;

// Projects the current sprite silhouette onto a virtual ground plane; never moves gameplay geometry.
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
[DefaultExecutionOrder(190)]
public sealed class ProjectedSpriteShadow : MonoBehaviour
{
    [SerializeField] Material m_ShadowMaterial;
    [SerializeField] Vector2 m_FootPivot;
    [SerializeField, Min(.01f)] float m_HeightScale = 1;
    const int Rows = 12;
    readonly Vector3[] m_Vertices = new Vector3[(Rows + 1) * 2];
    readonly Vector2[] m_Uvs = new Vector2[(Rows + 1) * 2];
    SpriteRenderer m_Source;
    MeshRenderer m_SunView, m_PointView;
    Mesh m_SunMesh, m_PointMesh;
    MaterialPropertyBlock m_Block, m_SourceBlock;
    Vector2 m_SunDirection, m_PointPosition;
    float m_SunLength, m_PointHeight, m_PointRadius;
    bool m_SunEnabled, m_PointEnabled;
    float m_Shake;

    public void SetLighting(Vector2 sunDirection, float sunLength, bool sunEnabled,
        Vector2 pointPosition, float pointHeight, float pointRadius, bool pointEnabled)
    {
        m_SunDirection = sunDirection.normalized;
        m_SunLength = Mathf.Max(0, sunLength);
        m_SunEnabled = sunEnabled;
        m_PointPosition = pointPosition;
        m_PointHeight = Mathf.Max(.1f, pointHeight);
        m_PointRadius = Mathf.Max(.1f, pointRadius);
        m_PointEnabled = pointEnabled;
    }

    static void Release(Object value) { if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); }
    MeshRenderer CreateView(string name, out Mesh mesh)
    {
        var child = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        child.hideFlags = HideFlags.DontSave;
        child.transform.SetParent(transform, false);
        mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
        mesh.MarkDynamic(); mesh.vertices = m_Vertices; mesh.uv = m_Uvs;
        var indices = new int[Rows * 6];
        for (int row = 0; row < Rows; row++)
        {
            int v = row * 2, i = row * 6;
            indices[i] = v; indices[i + 1] = v + 2; indices[i + 2] = v + 1;
            indices[i + 3] = v + 2; indices[i + 4] = v + 3; indices[i + 5] = v + 1;
        }
        mesh.triangles = indices;
        child.GetComponent<MeshFilter>().sharedMesh = mesh;
        var view = child.GetComponent<MeshRenderer>();
        view.shadowCastingMode = ShadowCastingMode.Off; view.receiveShadows = false;
        return view;
    }

    // XY in the sprite becomes width + height in a virtual upright plane at the authored foot pivot.
    public Vector2 ProjectToGround(Vector2 local, bool pointSource)
    {
        float sn = Mathf.Sin(m_Shake), cs = Mathf.Cos(m_Shake);
        local = new Vector2(cs * local.x - sn * local.y, sn * local.x + cs * local.y);
        Vector2 basePoint = transform.TransformPoint(new Vector3(local.x, m_FootPivot.y));
        float height = Mathf.Max(0, local.y - m_FootPivot.y) * Mathf.Abs(transform.lossyScale.y) * m_HeightScale;
        if (!pointSource) return basePoint + m_SunDirection * (height * m_SunLength);
        // Ray from elevated lamp through this sprite point, intersected with height=0.
        float scale = m_PointHeight / Mathf.Max(m_PointHeight - Mathf.Min(height, m_PointHeight * .85f), .01f);
        Vector2 projected = m_PointPosition + (basePoint - m_PointPosition) * scale;
        return basePoint + Vector2.ClampMagnitude(projected - basePoint, m_PointRadius);
    }

    void LateUpdate() => Refresh();
    public void Refresh()
    {
        if (m_Source == null) m_Source = GetComponent<SpriteRenderer>();
        if (m_ShadowMaterial == null || m_Source.sprite == null) return;
        if (m_SunView == null)
        {
            m_Block = new MaterialPropertyBlock(); m_SourceBlock = new MaterialPropertyBlock();
            m_SunView = CreateView("Projected sun silhouette", out m_SunMesh);
            m_PointView = CreateView("Projected torch silhouette", out m_PointMesh);
        }
        m_Source.GetPropertyBlock(m_SourceBlock); m_Shake = m_SourceBlock.GetFloat("_HitShake");
        bool sourceVisible = m_Source.enabled && !m_Source.forceRenderingOff && m_Source.color.a > 0;
        Build(m_SunView, m_SunMesh, false, sourceVisible && m_SunEnabled);
        Build(m_PointView, m_PointMesh, true, sourceVisible && m_PointEnabled);
    }

    void Build(MeshRenderer view, Mesh mesh, bool pointSource, bool visible)
    {
        var sprite = m_Source.sprite;
        float distance = Vector2.Distance(transform.TransformPoint(m_FootPivot), m_PointPosition);
        if (pointSource && distance >= m_PointRadius) visible = false;
        view.enabled = visible;
        if (!visible) return;
        // Rectangular trimmed frames preserve the imported pivot; alpha supplies the actual tree outline.
        var rect = sprite.textureRect;
        Vector2 min = (sprite.textureRectOffset - sprite.pivot) / sprite.pixelsPerUnit;
        Vector2 size = rect.size / sprite.pixelsPerUnit;
        for (int row = 0; row <= Rows; row++) for (int side = 0; side < 2; side++)
        {
            float t = row / (float)Rows;
            Vector2 local = min + new Vector2(side * size.x, t * size.y);
            if (m_Source.flipX) local.x = -local.x;
            if (m_Source.flipY) local.y = -local.y;
            Vector2 world = ProjectToGround(local, pointSource);
            int index = row * 2 + side;
            m_Vertices[index] = transform.InverseTransformPoint(new Vector3(world.x, world.y, transform.position.z));
            m_Uvs[index] = new Vector2((rect.x + side * rect.width) / sprite.texture.width, (rect.y + t * rect.height) / sprite.texture.height);
        }
        mesh.vertices = m_Vertices; mesh.uv = m_Uvs; mesh.RecalculateBounds();
        view.sharedMaterial = m_ShadowMaterial;
        view.gameObject.layer = gameObject.layer; view.sortingLayerID = m_Source.sortingLayerID;
        view.sortingOrder = m_Source.sortingOrder - 1;
        m_Block.SetTexture("_MainTex", sprite.texture);
        m_Block.SetFloat("_Strength", m_Source.color.a * (pointSource ? Mathf.SmoothStep(1, 0, distance / m_PointRadius) : 1));
        m_Block.SetFloat("_PointSource", pointSource ? 1 : 0);
        m_Block.SetVector("_Lamp", new Vector4(m_PointPosition.x, m_PointPosition.y, m_PointRadius, 0));
        view.SetPropertyBlock(m_Block);
    }

    void OnDisable()
    {
        if (m_SunView != null) { m_SunView.enabled = false; Release(m_SunView.gameObject); }
        if (m_PointView != null) { m_PointView.enabled = false; Release(m_PointView.gameObject); }
        if (m_SunMesh != null) Release(m_SunMesh);
        if (m_PointMesh != null) Release(m_PointMesh);
        m_SunView = m_PointView = null; m_SunMesh = m_PointMesh = null;
    }
}
