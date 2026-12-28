using System;
using System.Collections.Generic;
using RTS.DOTS;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(220), DisallowMultipleComponent]
public sealed class GameplaySilhouetteShadows : MonoBehaviour
{
    const int PointRows = 8;
    sealed class Batch
    {
        public Material Material;
        public Mesh Mesh;
        public MeshRenderer View;
        public readonly List<Vector3> Vertices = new(4096);
        public readonly List<Vector2> Uv = new(4096);
        public readonly List<Vector4> Lamps = new(4096);
        public readonly List<Color> Colors = new(4096);
        public readonly List<int> Indices = new(8192);
    }
    readonly Dictionary<Texture, Batch> m_Batches = new();
    readonly List<SpriteShadowFrame> m_Sources = new(1536);
    readonly List<Vector4> m_Lights = new(8);
    WorldDepthPresentation m_Depth;
    StructureNightLighting m_Night;
    SwarmInstancedRenderer m_Native;
    DayNightCycleManager m_Clock;
    FogOfWarManager m_Fog;
    Camera m_Camera;
    GameplayShadowSettings m_Settings;
    Texture2D m_GroundMask;
    Vector4 m_GroundBounds;
    bool m_OldMonoContacts, m_OldNativeContacts, m_OldExport;
    float m_OldRadius;
    public bool IsInitialized => m_Settings != null;
    public int MonoCasters { get; private set; }
    public int NativeCasters { get; private set; }
    public int SunShadows { get; private set; }
    public int TorchShadows { get; private set; }
    public int ActiveBatches { get; private set; }
    public float SunStrength { get; private set; }
    public float SunLength { get; private set; }
    public Vector2 SunDirection { get; private set; }

    public void Initialize(GameplayShadowSettings settings, WorldDepthPresentation depth, StructureNightLighting night,
        SwarmInstancedRenderer native, DayNightCycleManager clock, FogOfWarManager fog, Camera camera,
        TilemapManager tiles, ProceduralMapAuthoring generator)
    {
        if (IsInitialized) throw new InvalidOperationException("Silhouette shadows already initialized.");
        if (settings == null || settings.ShadowMaterial == null || depth == null || night == null || native == null
            || clock == null || fog == null || camera == null || tiles == null || generator == null || !generator.IsReady
            || depth.gameObject.scene != gameObject.scene || native.gameObject.scene != gameObject.scene)
            throw new ArgumentException("Silhouette shadows require scene renderers/clock/fog/map and retained material.");
        m_Settings = settings; m_Depth = depth; m_Night = night; m_Native = native;
        m_Clock = clock; m_Fog = fog; m_Camera = camera;
        m_OldMonoContacts = depth.ContactShadowsEnabled; m_OldNativeContacts = native.ContactShadowsEnabled;
        m_OldExport = native.EmitShadowSprites; m_OldRadius = night.LocalLightRadius;
        var map = generator.GeneratedMap;
        m_GroundMask = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false)
            { name = "Silhouette ground mask", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[map.Width * map.Height];
        for (int y = 0; y < map.Height; y++) for (int x = 0; x < map.Width; x++)
            pixels[map.Index(x, y)] = map.IsGrass(x, y) ? new Color32(255,255,255,255) : new Color32(0,0,0,255);
        m_GroundMask.SetPixels32(pixels); m_GroundMask.Apply(false, true);
        var min = tiles.WalkableTilemap.CellToWorld(generator.OriginCell);
        var max = tiles.WalkableTilemap.CellToWorld(generator.OriginCell + new Vector3Int(map.Width, map.Height, 0));
        m_GroundBounds = new Vector4(min.x, min.y, max.x - min.x, max.y - min.y);
        SetOwnership(settings.Enabled);
    }

    void SetOwnership(bool enabled)
    {
        m_Depth.ContactShadowsEnabled = false;
        m_Native.ContactShadowsEnabled = enabled;
        m_Native.EmitShadowSprites = enabled || m_OldExport;
        m_Night.LocalLightRadius = Mathf.Clamp(m_Settings.TorchRadius, 1, 12);
    }

    void LateUpdate() => RefreshPresentation();
    public void RefreshPresentation()
    {
        MonoCasters = NativeCasters = SunShadows = TorchShadows = ActiveBatches = 0;
        if (!IsInitialized || !isActiveAndEnabled) return;
        SetOwnership(m_Settings.Enabled && GameFlowMenu.Shadows);
        foreach (var b in m_Batches.Values)
        {
            b.View.enabled = false; b.Vertices.Clear(); b.Uv.Clear(); b.Lamps.Clear(); b.Colors.Clear(); b.Indices.Clear();
        }
        if (!m_Settings.Enabled || !GameFlowMenu.Shadows || !m_Fog.IsInitialized) return;
        EvaluateSun();
        m_Night.CopyShadowLights(m_Lights);
        m_Sources.Clear(); m_Depth.CollectShadowSprites(m_Sources);
        int monoCount = m_Sources.Count;
        var nativeSources = m_Native.ShadowSprites;
        for (int i = 0; i < nativeSources.Count; i++) m_Sources.Add(nativeSources[i]);
        int accepted = 0;
        for (int i = 0; i < m_Sources.Count && accepted < Mathf.Clamp(m_Settings.MaxCasters, 32, 1536); i++)
        {
            var source = m_Sources[i];
            Vector3 foot = source.LocalToWorld.MultiplyPoint3x4(source.Foot);
            float margin = m_Settings.MaximumLength + 2;
            if (Mathf.Abs(foot.y - m_Camera.transform.position.y) > m_Camera.orthographicSize + margin
                || Mathf.Abs(foot.x - m_Camera.transform.position.x) > m_Camera.orthographicSize * m_Camera.aspect + margin) continue;
            if ((!source.CinematicReveal && !Visible(foot)) || source.Opacity <= .01f || source.Texture == null) continue;
            accepted++; if (i < monoCount) MonoCasters++; else NativeCasters++;
            if (SunStrength > .001f) { Add(source, default, false, SunStrength); SunShadows++; }
            int points = 0;
            foreach (var lamp in m_Lights)
            {
                float distance = Vector2.Distance(foot, new Vector2(lamp.x, lamp.y));
                if (distance >= lamp.z || lamp.w <= .001f) continue;
                float strength = lamp.w * m_Settings.TorchOpacity * Mathf.SmoothStep(1, 0, distance / lamp.z);
                Add(source, lamp, true, strength); TorchShadows++;
                if (++points >= Mathf.Clamp(m_Settings.TorchShadowsPerCaster, 1, 2)) break;
            }
        }
        foreach (var batch in m_Batches.Values) Flush(batch);
    }

    bool Visible(Vector3 point) => m_Fog.IsDisabled || m_Fog.TryGetCellState(m_Fog.FogTilemap.WorldToCell(point), out var state, out _) && state == FogCellState.Visible;

    void EvaluateSun()
    {
        float t = Mathf.Clamp01(m_Clock.CurrentPhaseProgress);
        float angle;
        if (m_Clock.CurrentPhase == DayNightPhase.Day)
        {
            angle = Mathf.Lerp(m_Settings.MorningAngle, m_Settings.EveningAngle, t);
            SunLength = Mathf.Lerp(m_Settings.HorizonLength, m_Settings.NoonLength, Mathf.Sin(t * Mathf.PI)); SunStrength = 1;
        }
        else if (m_Clock.CurrentPhase == DayNightPhase.Dusk)
        {
            angle = m_Settings.EveningAngle;
            SunLength = Mathf.Lerp(m_Settings.HorizonLength, m_Settings.DuskLength, t); SunStrength = 1 - Mathf.SmoothStep(0, 1, t);
        }
        else
        {
            angle = m_Settings.MorningAngle; SunLength = m_Settings.HorizonLength;
            SunStrength = m_Settings.DawnFraction > 0 ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1 - m_Settings.DawnFraction, 1, t)) : 0;
        }
        angle *= Mathf.Deg2Rad; SunDirection = -new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    Batch GetBatch(Texture texture)
    {
        if (m_Batches.TryGetValue(texture, out var batch)) return batch;
        var view = new GameObject("Silhouette batch " + texture.name, typeof(MeshFilter), typeof(MeshRenderer));
        view.transform.SetParent(transform, false);
        batch = new Batch { Material = new Material(m_Settings.ShadowMaterial), Mesh = new Mesh { name = "Batched sprite silhouettes" }, View = view.GetComponent<MeshRenderer>() };
        batch.Material.mainTexture = texture; batch.Mesh.MarkDynamic(); batch.Mesh.indexFormat = IndexFormat.UInt32;
        view.GetComponent<MeshFilter>().sharedMesh = batch.Mesh; batch.View.sharedMaterial = batch.Material;
        batch.View.sortingOrder = 20; batch.View.shadowCastingMode = ShadowCastingMode.Off; batch.View.receiveShadows = false;
        m_Batches.Add(texture, batch); return batch;
    }

    void Add(SpriteShadowFrame source, Vector4 lamp, bool point, float strength)
    {
        var b = GetBatch(source.Texture); int start = b.Vertices.Count, rows = point ? PointRows : 1;
        float sn = Mathf.Sin(source.Shake), cs = Mathf.Cos(source.Shake);
        float heightScale = source.LocalToWorld.lossyScale.y;
        var inverse = b.View.transform.worldToLocalMatrix;
        for (int row = 0; row <= rows; row++) for (int side = 0; side < 2; side++)
        {
            float t = row / (float)rows;
            Vector2 local = source.Min + new Vector2(side * source.Size.x, t * source.Size.y);
            local = Vector2.Scale(local, source.Flip);
            local = new Vector2(cs * local.x - sn * local.y, sn * local.x + cs * local.y);
            Vector2 anchor = source.LocalToWorld.MultiplyPoint3x4(new Vector3(local.x, source.Foot.y));
            float height = Mathf.Max(0, (local.y - source.Foot.y) * Mathf.Abs(heightScale) + source.HeightOffset);
            Vector2 travel;
            if (point)
            {
                float h = Mathf.Max(.1f, m_Settings.TorchHeight);
                float k = h / Mathf.Max(.01f, h - Mathf.Min(height, h * .85f));
                travel = (anchor - new Vector2(lamp.x, lamp.y)) * (k - 1);
            }
            else travel = SunDirection * (height * SunLength);
            Vector2 world = anchor + Vector2.ClampMagnitude(travel, Mathf.Max(0, m_Settings.MaximumLength));
            b.Vertices.Add(inverse.MultiplyPoint3x4(new Vector3(world.x, world.y, -.8f)));
            b.Uv.Add(new Vector2(source.UV.x + side * source.UV.z, source.UV.y + t * source.UV.w));
            b.Lamps.Add(point ? lamp : Vector4.zero);
            // Red holds the per-caster reveal flag even when other sprites share this batch.
            b.Colors.Add(new Color(source.CinematicReveal ? 1 : 0, 1, 1, Mathf.Clamp01(strength * source.Opacity)));
        }
        for (int row = 0; row < rows; row++)
        {
            int v = start + row * 2; b.Indices.Add(v); b.Indices.Add(v + 2); b.Indices.Add(v + 1);
            b.Indices.Add(v + 2); b.Indices.Add(v + 3); b.Indices.Add(v + 1);
        }
    }

    void Flush(Batch b)
    {
        if (b.Vertices.Count == 0) return;
        b.Mesh.Clear(); b.Mesh.SetVertices(b.Vertices); b.Mesh.SetUVs(0, b.Uv); b.Mesh.SetUVs(1, b.Lamps); b.Mesh.SetColors(b.Colors);
        b.Mesh.SetTriangles(b.Indices, 0); b.Mesh.RecalculateBounds();
        b.Material.SetColor("_Color", m_Settings.ShadowColor); b.Material.SetFloat("_Cutoff", m_Settings.AlphaCutoff);
        b.Material.SetTexture("_GroundTex", m_GroundMask); b.Material.SetVector("_GroundBounds", m_GroundBounds);
        b.Material.SetTexture("_FogTex", m_Native.FogTexture != null ? m_Native.FogTexture : Texture2D.blackTexture);
        b.Material.SetVector("_FogBounds", m_Native.FogBounds); b.Material.SetFloat("_FogEnabled", m_Fog.IsDisabled ? 0 : 1);
        b.View.enabled = true; ActiveBatches++;
    }

    void OnDisable()
    {
        foreach (var b in m_Batches.Values) if (b.View != null) b.View.enabled = false;
        if (m_Depth != null) m_Depth.ContactShadowsEnabled = m_OldMonoContacts;
        if (m_Native != null) { m_Native.ContactShadowsEnabled = m_OldNativeContacts; m_Native.EmitShadowSprites = m_OldExport; }
        if (m_Night != null) m_Night.LocalLightRadius = m_OldRadius;
    }
    void OnDestroy()
    {
        OnDisable();
        foreach (var b in m_Batches.Values) { if(b.View!=null)Destroy(b.View.gameObject);Destroy(b.Mesh);Destroy(b.Material); }
        if (m_GroundMask != null) Destroy(m_GroundMask);
    }
}
