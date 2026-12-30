using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// All offsets are render data. Actor transforms, pivots, colliders and ECS state are never moved.
[DefaultExecutionOrder(150)]
public sealed class WorldDepthPresentation : MonoBehaviour
{
    internal static readonly int NightSpriteBrightnessBoostId = Shader.PropertyToID("_NightSpriteBrightnessBoost");
    internal static readonly int CostumeAccentId = Shader.PropertyToID("_CostumeAccent");
    internal static float CostumeAccent(float nightBoost) => .05f + .24f * Mathf.Clamp01(nightBoost);
    internal const float BuildingBrightnessScale = .65f;
    internal const float ActorHaloStrength = .55f;
    internal const float ActorHaloRadiusPixels = 4;

    internal static readonly Color RedHalo = new(1f, .02f, .065f);
    internal static readonly Color GoldHalo = new(1f, .54f, .012f);
    internal static readonly Color VioletHalo = new(.52f, .045f, 1f);
    internal static float MilitaryHaloStrength(float boost) => 1.6f + 3.5f * Mathf.Clamp01(boost);

    sealed class Body
    {
        public SpriteRenderer Renderer;
        public Unit Unit;
        public ResourceNodeBase Resource;
        public RTS.WorldGlow.SpriteGlow Glow;
        public bool OwnsGlow;
        public Material OriginalMaterial;
        public int OriginalOrder;
        public bool TallDecor;
        public Collider2D GroundCollider;
        public readonly MaterialPropertyBlock Original = new(), Properties = new();
    }
    readonly List<Body> m_Bodies = new();
    readonly HashSet<SpriteRenderer> m_Seen = new();
    readonly List<ResourceNodeBase> m_Resources = new();
    readonly List<Unit> m_ResourceUnits = new();
    readonly Matrix4x4[] m_Matrices = new Matrix4x4[1023];
    readonly Vector3[] m_Vertices = new Vector3[4092];
    readonly Vector2[] m_Uvs = new Vector2[4092];
    readonly int[] m_Indices = new int[6138];
    MaterialPropertyBlock m_Draw;
    GameManager m_Game;
    DayNightCycleManager m_Clock;
    FogOfWarManager m_Fog;
    Camera m_Camera;
    RTS.DOTS.SwarmInstancedRenderer m_Native;
    Transform m_ResourceRoot;
    IReadOnlyList<SpriteRenderer> m_Scenery;
    EnvironmentPresentationDefinition m_Definition;
    Material m_BodyMaterial, m_ShadowMaterial;
    Texture2D m_Memory;
    Vector4 m_GlowFogBounds;
    Color32[] m_FogPixels;
    Mesh m_ShadowMesh;
    MeshRenderer m_ShadowView;
    float m_NextScan;
    public bool IsInitialized => m_Game != null;
    public bool ContactShadowsEnabled { get; set; } = true;
    public bool SpriteGlowEnabled { get; set; } = true;
    readonly Dictionary<Sprite, RTS.DOTS.SpriteShadowFrame> m_ShadowFrames = new();
    MaterialPropertyBlock m_ShadowProperties;
    static bool CanCastShadow(Unit unit) => unit == null || unit is SheepUnit || unit.CurrentState != UnitState.Dead;

    public void CollectShadowSprites(List<RTS.DOTS.SpriteShadowFrame> output)
    {
        foreach (var body in m_Bodies)
        {
            var r = body.Renderer;
            if (r == null || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy || r.sprite == null || r.color.a <= .01f
                || !CanCastShadow(body.Unit)) continue;
            var sprite = r.sprite;
            if (sprite.packed && (sprite.packingMode != SpritePackingMode.Rectangle || sprite.packingRotation != SpritePackingRotation.None)) continue;
            if (!m_ShadowFrames.TryGetValue(sprite, out var frame))
            {
                var rect = sprite.textureRect;
                frame = new RTS.DOTS.SpriteShadowFrame {
                    Texture = sprite.texture, Min = (sprite.textureRectOffset - sprite.pivot) / sprite.pixelsPerUnit,
                    Size = rect.size / sprite.pixelsPerUnit,
                    UV = new Vector4(rect.x / sprite.texture.width, rect.y / sprite.texture.height, rect.width / sprite.texture.width, rect.height / sprite.texture.height)
                };
                m_ShadowFrames.Add(sprite, frame);
            }
            var foot = body.Resource is Tree ? r.transform.position : Ground(r, body.GroundCollider);
            frame.Foot = r.transform.InverseTransformPoint(foot); frame.LocalToWorld = r.transform.localToWorldMatrix;
            frame.Flip = new Vector2(r.flipX ? -1 : 1, r.flipY ? -1 : 1); frame.Opacity = r.color.a;
            r.GetPropertyBlock(m_ShadowProperties); frame.Shake = m_ShadowProperties.GetFloat("_HitShake");
            frame.CinematicReveal = m_ShadowProperties.GetFloat("_CinematicCampSprite") > .5f;
            Vector4 exitOffset = m_ShadowProperties.GetVector("_SpawnExitOffset");
            frame.LocalToWorld = Matrix4x4.Translate(new Vector3(exitOffset.x, exitOffset.y, 0)) * frame.LocalToWorld;
            float productionScale = m_ShadowProperties.GetFloat("_ProductionScale");
            float productionTilt = m_ShadowProperties.GetFloat("_ProductionTilt");
            if (productionScale > 0 && (productionScale != 1 || productionTilt != 0))
            {
                var pivot = new Vector3(0, m_ShadowProperties.GetFloat("_ProductionPivotY"));
                frame.LocalToWorld *= Matrix4x4.Rotate(Quaternion.Euler(0, 0, frame.Shake * Mathf.Rad2Deg))
                    * Matrix4x4.Translate(pivot)
                    * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, productionTilt * Mathf.Rad2Deg), Vector3.one * productionScale)
                    * Matrix4x4.Translate(-pivot);
                frame.Shake = 0;
            }
            output.Add(frame);
        }
    }
    public int RegisteredBodies => m_Bodies.Count;
    public int FadedOccluders { get; private set; }
    public int ContactCount { get; private set; }
    public int SelectionRingCount => 0;
    public float ShadowStretch => m_Clock.CurrentPhase == DayNightPhase.Dusk
        ? 1 + .8f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(m_Clock.CurrentPhaseProgress)) : 1;

    public void Initialize(GameManager game, DayNightCycleManager clock, FogOfWarManager fog, Camera camera,
        EnvironmentPresentationDefinition definition, RTS.DOTS.SwarmInstancedRenderer native, Transform resourceRoot, IReadOnlyList<SpriteRenderer> scenery)
    {
        if (game == null || clock == null || fog == null || camera == null || native == null || definition == null
            || definition.FootDepthMaterial == null || definition.ContactShadowMaterial == null || !camera.orthographic
            || resourceRoot == null || scenery == null || resourceRoot.gameObject.scene != gameObject.scene
            || game.gameObject.scene != gameObject.scene || fog.gameObject.scene != gameObject.scene)
            throw new ArgumentException("World depth requires its scene game/clock/fog/camera/native and retained presentation materials.");
        if (IsInitialized)
        {
            if (m_Game != game || m_Clock != clock || m_Fog != fog || m_Camera != camera || m_Native != native || m_Definition != definition || m_ResourceRoot != resourceRoot || m_Scenery != scenery)
                throw new InvalidOperationException("World depth already has another scene context.");
            return;
        }
        m_Game = game; m_Clock = clock; m_Fog = fog; m_Camera = camera; m_Native = native;
        m_Draw = new MaterialPropertyBlock();
        m_ShadowProperties = new MaterialPropertyBlock();
        m_ResourceRoot = resourceRoot; m_Definition = definition; m_Scenery = scenery;
        m_BodyMaterial = new Material(definition.FootDepthMaterial) { name = "E5 shared foot depth" };
        m_ShadowMaterial = new Material(definition.ContactShadowMaterial) { name = "E5 shared contacts", enableInstancing = true };
        for(int i=0;i<1023;i++)
        {
            int v=i*4,j=i*6;m_Uvs[v]=Vector2.zero;m_Uvs[v+1]=Vector2.right;m_Uvs[v+2]=Vector2.up;m_Uvs[v+3]=Vector2.one;
            m_Indices[j]=v;m_Indices[j+1]=v+2;m_Indices[j+2]=v+1;m_Indices[j+3]=v+2;m_Indices[j+4]=v+3;m_Indices[j+5]=v+1;
        }
        m_ShadowView=CreateBatch("E5 contact batch",m_ShadowMaterial,20,out m_ShadowMesh);
        native.SetDepthPresentation(definition.ContactShadowMaterial);
        fog.OnFogUpdated += RefreshFog;
        RefreshFog();
    }

    void RefreshFog()
    {
        if (!m_Fog.IsInitialized) return;
        var bounds = m_Fog.Bounds;
        if (m_Memory == null)
        {
            m_Memory = new Texture2D(bounds.size.x, bounds.size.y, TextureFormat.RGBA32, false)
                { name = "E5 explored visibility", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            m_FogPixels = new Color32[bounds.size.x * bounds.size.y];
        }
        for (int y = 0; y < bounds.size.y; y++) for (int x = 0; x < bounds.size.x; x++)
        {
            m_Fog.TryGetCellState(new Vector3Int(bounds.xMin + x, bounds.yMin + y, 0), out var state, out _);
            byte value = state == FogCellState.Visible ? (byte)255 : state == FogCellState.Explored ? (byte)115 : (byte)0;
            m_FogPixels[y * bounds.size.x + x] = new Color32(value, value, value, 255);
        }
        m_Memory.SetPixels32(m_FogPixels); m_Memory.Apply(false, false);
        var min = m_Fog.FogTilemap.CellToWorld(bounds.min); var max = m_Fog.FogTilemap.CellToWorld(bounds.max);
        m_BodyMaterial.SetTexture("_DepthFog", m_Fog.SoftCoverage != null ? m_Fog.SoftCoverage : m_Memory);
        m_BodyMaterial.SetFloat("_DepthSoftFog", m_Fog.SoftCoverage != null ? 1 : 0);
        m_BodyMaterial.SetFloat("_DepthExploredOpacity", m_Fog.ExploredOpacity);
        m_GlowFogBounds = new Vector4(min.x, min.y, max.x - min.x, max.y - min.y);
        m_BodyMaterial.SetVector("_DepthFogBounds", m_GlowFogBounds);
        m_BodyMaterial.SetFloat("_DepthFogEnabled", m_Fog.IsDisabled ? 0 : 1);
    }

    void Add(SpriteRenderer renderer, Unit unit, ResourceNodeBase resource, bool tallDecor = false)
    {
        if (renderer == null || !m_Seen.Add(renderer)) return;
        foreach (var body in m_Bodies)
            if (body.Renderer == renderer)
            {
                if (body.Glow == null) body.Glow = renderer.GetComponent<RTS.WorldGlow.SpriteGlow>();
                return;
            }
        var groundCollider=renderer.GetComponent<CapsuleCollider2D>() as Collider2D;
        if(groundCollider==null)foreach(var candidate in renderer.GetComponents<Collider2D>())if(!candidate.isTrigger){groundCollider=candidate;break;}
        var b = new Body { Renderer = renderer, Unit = unit, Resource = resource, TallDecor = tallDecor, GroundCollider=groundCollider, OriginalMaterial = renderer.sharedMaterial, OriginalOrder = renderer.sortingOrder };
        b.Glow = renderer.GetComponent<RTS.WorldGlow.SpriteGlow>();
        if (b.Glow == null && unit is (HumanoidUnit or StructureUnit))
        {
            b.Glow = renderer.gameObject.AddComponent<RTS.WorldGlow.SpriteGlow>();
            b.OwnsGlow = true;
            b.Glow.SetSpriteColorHalo(0, ActorHaloRadiusPixels);
        }
        renderer.GetPropertyBlock(b.Original); m_Bodies.Add(b);
    }

    readonly List<SpriteRenderer> m_Outposts = new();

    public void RegisterOutpost(SpriteRenderer renderer)
    {
        m_Outposts.Add(renderer);
        Add(renderer, null, null, true);
    }

    void Scan()
    {
        m_Seen.Clear();
        foreach (bool player in new[] { true, false }) foreach (var unit in m_Game.GetFriendlyUnits(player))
            if (unit != null && unit.IsSceneInitialized && unit.isActiveAndEnabled) Add(unit.SpriteRenderer, unit, null);
        foreach (var structure in m_Game.GetPlayerStructures())
            if (structure != null && structure.IsSceneInitialized && structure.isActiveAndEnabled) Add(structure.SpriteRenderer, structure, null);
        if (m_ResourceRoot != null)
        {
            m_Resources.Clear(); m_ResourceRoot.GetComponentsInChildren(false, m_Resources);
            foreach (var resource in m_Resources) if (resource.IsInitialized) Add(resource.GetComponent<SpriteRenderer>(), null, resource);
            m_ResourceUnits.Clear(); m_ResourceRoot.GetComponentsInChildren(false, m_ResourceUnits);
            foreach (var unit in m_ResourceUnits) if (unit.IsSceneInitialized && unit.isActiveAndEnabled) Add(unit.SpriteRenderer, unit, null);
        }
        foreach (var renderer in m_Outposts) Add(renderer, null, null, true);
        foreach (var renderer in m_Scenery) if (renderer != null && renderer.name == "Old Watchpost") Add(renderer, null, null, true);
        for (int i = m_Bodies.Count - 1; i >= 0; i--)
            if (m_Bodies[i].Renderer == null || !m_Seen.Contains(m_Bodies[i].Renderer)) { Restore(m_Bodies[i]); m_Bodies.RemoveAt(i); }
    }

    bool Visible(Vector3 position) => m_Fog.IsInitialized && (m_Fog.IsDisabled || m_Fog.TryGetCellState(m_Fog.FogTilemap.WorldToCell(position), out var state, out _) && state == FogCellState.Visible);

    static Vector3 Ground(SpriteRenderer renderer,Collider2D collider)
    {
        if(collider==null)return renderer.transform.position;
        float half=collider is CapsuleCollider2D capsule?capsule.size.y*.5f:collider is BoxCollider2D box?box.size.y*.5f:collider is CircleCollider2D circle?circle.radius:0;
        return collider.transform.TransformPoint(collider.offset-Vector2.up*half);
    }

    readonly List<(Bounds bounds, float ground)> m_VisibleSheep = new();

    void CacheVisibleSheep()
    {
        m_VisibleSheep.Clear();
        foreach (var unit in m_ResourceUnits)
        {
            if (unit == null || unit is not SheepUnit || !unit.isActiveAndEnabled
                || unit.SpriteRenderer == null || !unit.SpriteRenderer.enabled || unit.SpriteRenderer.color.a < .9f
                || !Visible(unit.transform.position)) continue;
            var bounds = unit.Collider != null ? unit.Collider.bounds : unit.SpriteRenderer.bounds;
            if (unit.Collider != null) bounds.Expand(new Vector3(.15f, .6f, 0));
            m_VisibleSheep.Add((bounds, Ground(unit.SpriteRenderer, unit.Collider).y));
        }
    }

    bool Occluded(Body body, float roofY)
    {
        var bounds = body.Renderer.bounds;
        bounds.Expand(new Vector3(-bounds.size.x*.25f,0,0));
        if (body.Resource is Tree)
        {
            float ground = Ground(body.Renderer, body.GroundCollider).y;
            foreach (var sheep in m_VisibleSheep)
                if (sheep.ground > ground + .05f && sheep.bounds.max.x > bounds.min.x && sheep.bounds.min.x < bounds.max.x
                    && sheep.bounds.max.y > roofY && sheep.bounds.min.y < bounds.max.y) return true;
        }
        foreach (var unit in m_Game.SelectedUnits)
        {
            if (unit == null || unit.IsBuilding || !unit.IsSelectable || unit.SpriteRenderer == null || !unit.SpriteRenderer.enabled
                || unit.SpriteRenderer.color.a < .9f || !Visible(unit.transform.position)
                || Ground(unit.SpriteRenderer,unit.Collider).y <= Ground(body.Renderer,body.GroundCollider).y + .05f) continue;
            var selected = unit.Collider != null ? unit.Collider.bounds : unit.SpriteRenderer.bounds;
            if(unit.Collider!=null)selected.Expand(new Vector3(.15f,.6f,0));
            if (selected.max.x > bounds.min.x && selected.min.x < bounds.max.x && selected.max.y > roofY
                && selected.min.y < bounds.max.y && selected.max.y > bounds.min.y) return true;
        }
        return false;
    }

    void LateUpdate() => RefreshPresentation();
    public void RegisterSpawnedUnit(Unit unit)
    {
        if (unit == null) return;
        Add(unit.SpriteRenderer, unit, null);
        RefreshPresentation();
    }

    public void RefreshPresentation()
    {
        if (!IsInitialized) return;
        m_BodyMaterial.SetFloat("_OutlineWidth", Mathf.Clamp(m_Definition.FootDepthMaterial.GetFloat("_OutlineWidth"), 0, 4));
        if (Time.unscaledTime >= m_NextScan) { Scan(); m_NextScan = Time.unscaledTime + .25f; }
        CacheVisibleSheep();
        FadedOccluders = 0; ContactCount = 0;
        int count = 0;
        float spriteBoost = m_Definition.Evaluate(m_Clock.CurrentPhase, m_Clock.CurrentPhaseProgress).SpriteBrightnessBoost;
        m_Native.ActorBrightnessBoost = spriteBoost;
        float halo = SpriteGlowEnabled ? spriteBoost * ActorHaloStrength : 0;
        m_Native.ActorHaloIntensity = halo;
        m_Native.ActorHaloRadiusPixels = ActorHaloRadiusPixels;
        foreach (var b in m_Bodies)
        {
            var r = b.Renderer; if (r == null || !r.gameObject.activeInHierarchy) continue;
            var foot = Ground(r,b.GroundCollider);
            if (b.OwnsGlow && b.Unit is WarriorUnit)
            {
                var color = b.Unit is MonkUnit ? VioletHalo : b.Unit is LancerUnit ? GoldHalo : RedHalo;
                b.Glow.SetColoredHalo(color, SpriteGlowEnabled ? MilitaryHaloStrength(spriteBoost) : 0, ActorHaloRadiusPixels);
            }
            else if (b.OwnsGlow)
                b.Glow.SetSpriteColorHalo(halo, ActorHaloRadiusPixels);
            if (b.Glow != null)
                b.Glow.SetDepthContext(foot, m_Memory, m_GlowFogBounds, !m_Fog.IsDisabled, Visible(foot));
            float roof = Mathf.Max(foot.y + .2f, r.bounds.min.y + r.bounds.size.y * .43f);
            bool canFade = b.Resource is Tree || b.Unit is StructureUnit || b.TallDecor;
            bool fade = r.enabled && r.color.a > .9f && Visible(foot) && canFade && Occluded(b, roof);
            if (fade) FadedOccluders++;
            r.sharedMaterial = m_BodyMaterial; r.sortingOrder = 25;
            r.GetPropertyBlock(b.Properties);
            // Preserve prefab emission while this renderer uses the shared depth material.
            var emission = b.Glow != null ? b.Glow.EmissionMaterial : b.OriginalMaterial;
            bool emits = emission != null && emission.HasProperty("_EmissionEnabled");
            b.Properties.SetFloat("_EmissionEnabled", emits ? emission.GetFloat("_EmissionEnabled") : 0);
            if (emits)
            {
                b.Properties.SetColor("_EmissionColor", emission.GetColor("_EmissionColor"));
                b.Properties.SetFloat("_EmissionIntensity", emission.GetFloat("_EmissionIntensity"));
                b.Properties.SetFloat("_EmissionThreshold", emission.GetFloat("_EmissionThreshold"));
                b.Properties.SetFloat("_EmissionUseSpriteColor", emission.GetFloat("_EmissionUseSpriteColor"));
            }
            // The axe contact pose overlaps the trunk. Keep the worker in front without moving its shadow or collider.
            float depthY = b.Unit is WorkerUnit worker && worker.CurrentState == UnitState.Chopping ? foot.y - 1f : foot.y;
            b.Properties.SetFloat("_DepthFootY", depthY); b.Properties.SetFloat("_DepthRoofY", roof);
            b.Properties.SetFloat("_DepthFade", fade ? 1 : 0);
            b.Properties.SetFloat("_SelectionOutline", b.Unit != null && b.Unit.IsSelectable && b.Unit.isTargeted ? 1 : 0);
            bool military = b.Unit is WarriorUnit;
            float accent = military && SpriteGlowEnabled ? CostumeAccent(spriteBoost) : 0;
            if (b.Unit is MonkUnit && b.Unit.CurrentState == UnitState.Attacking) accent *= 1.35f;
            b.Properties.SetFloat(CostumeAccentId, accent);
            float boost = b.Unit switch
            {
                StructureUnit => spriteBoost * BuildingBrightnessScale,
                WarriorUnit => 0,
                HumanoidUnit => spriteBoost,
                _ => 0
            };
            b.Properties.SetFloat(NightSpriteBrightnessBoostId, boost);
            b.Properties.SetFloat("_DepthMobile", b.Unit != null && !b.Unit.IsBuilding ? 1 : 0); r.SetPropertyBlock(b.Properties);
            if (!ContactShadowsEnabled) continue;
            if (!r.enabled || r.color.a < .9f || !Visible(foot) || !CanCastShadow(b.Unit)) continue;
            float vertical = m_Camera.orthographicSize + 4, horizontal = vertical * m_Camera.aspect;
            if (Mathf.Abs(foot.x - m_Camera.transform.position.x) > horizontal || Mathf.Abs(foot.y - m_Camera.transform.position.y) > vertical) continue;
            if (ContactCount >= 512) continue;
            float width = Mathf.Clamp(r.bounds.size.x * .55f, .35f, b.Unit is StructureUnit ? 3 : 1.5f);
            m_Matrices[count] = Matrix4x4.TRS(foot + new Vector3((ShadowStretch - 1) * .12f, 0, -.8f), Quaternion.Euler(0,0,-20), new Vector3(width * ShadowStretch, width * .32f, 1));
            count++; ContactCount++;
        }
        Draw(m_ShadowMesh,m_ShadowView,count);
    }

    MeshRenderer CreateBatch(string name,Material material,int order,out Mesh mesh)
    {
        var view=new GameObject(name);view.transform.SetParent(transform,true);
        mesh=new Mesh{name=name};mesh.MarkDynamic();view.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=view.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.sortingOrder=order;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.enabled=false;return renderer;
    }
    void Draw(Mesh mesh,MeshRenderer renderer, int count)
    {
        renderer.enabled=count>0&&m_Fog.IsInitialized;if(!renderer.enabled)return;
        for(int i=0;i<count;i++)
        {
            var m=m_Matrices[i];int v=i*4;
            m_Vertices[v]=m.MultiplyPoint3x4(new Vector3(-.5f,-.5f));m_Vertices[v+1]=m.MultiplyPoint3x4(new Vector3(.5f,-.5f));
            m_Vertices[v+2]=m.MultiplyPoint3x4(new Vector3(-.5f,.5f));m_Vertices[v+3]=m.MultiplyPoint3x4(new Vector3(.5f,.5f));
        }
        mesh.Clear();mesh.SetVertices(m_Vertices,0,count*4);mesh.SetUVs(0,m_Uvs,0,count*4);mesh.SetTriangles(m_Indices,0,count*6,0);mesh.RecalculateBounds();
        m_Draw.SetTexture("_ContactFog", m_Native.FogTexture != null ? m_Native.FogTexture : Texture2D.blackTexture);
        m_Draw.SetVector("_ContactFogBounds", m_Native.FogBounds); m_Draw.SetFloat("_ContactFogEnabled", m_Fog.IsDisabled ? 0 : 1);
        renderer.SetPropertyBlock(m_Draw);
    }

    static void Restore(Body body)
    {
        if (body.Glow != null)
        {
            body.Glow.ClearDepthContext();
            if (body.OwnsGlow)
            {
                body.Glow.enabled = false;
                Destroy(body.Glow);
            }
        }
        if (body.Renderer == null) return;
        body.Renderer.sharedMaterial = body.OriginalMaterial; body.Renderer.sortingOrder = body.OriginalOrder;
        body.Renderer.SetPropertyBlock(body.Original);
    }
    void OnDestroy()
    {
        if (m_Fog != null) m_Fog.OnFogUpdated -= RefreshFog;
        foreach (var body in m_Bodies) Restore(body);
        if (m_Native != null)
        {
            m_Native.ActorBrightnessBoost = 0;
            m_Native.ActorHaloIntensity = 0;
            m_Native.SetDepthPresentation(null);
        }
        if(m_ShadowView!=null)Destroy(m_ShadowView.gameObject);
        foreach (var owned in new UnityEngine.Object[] { m_BodyMaterial,m_ShadowMaterial,m_ShadowMesh,m_Memory }) if (owned != null) Destroy(owned);
    }
}
