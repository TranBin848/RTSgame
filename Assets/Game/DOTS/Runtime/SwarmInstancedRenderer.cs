using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace RTS.DOTS
{
    [DefaultExecutionOrder(200)]
    public sealed class SwarmInstancedRenderer : MonoBehaviour
    {
        public SwarmVisualLibrary Library;
        public bool DrawEntities = true;
        public SwarmSimulationSystem Simulation { get; set; }
        public int VisibleInstances { get; private set; }
        public int DrawCalls { get; private set; }
        public Texture FogTexture { get; set; }
        public Texture SoftFogTexture { get; set; }
        public Vector4 FogBounds { get; set; }
        public bool FogEnabled { get; set; }
        public Color EnvironmentColor { get; set; } = Color.white;
        Material m_ContactMaterial;
        Batch m_Contact;
        Mesh m_ContactMesh;
        MeshRenderer m_ContactView;
        readonly Vector3[] m_ContactVertices = new Vector3[4092];
        readonly Vector2[] m_ContactUvs = new Vector2[4092];
        readonly int[] m_ContactIndices = new int[6138];
        public bool ContactShadowsEnabled { get; set; } = true;
        public bool EmitShadowSprites { get; set; }
        readonly List<SpriteShadowFrame> m_ShadowSprites = new(1023);
        public IReadOnlyList<SpriteShadowFrame> ShadowSprites => m_ShadowSprites;
        public float ActorBrightnessBoost { get; set; }
        public float ActorHaloIntensity { get; set; }
        public float ActorHaloRadiusPixels { get; set; }
        public int ContactInstances { get; private set; }
        public bool HasDepthPresentation => m_ContactMaterial != null;

        public void SetDepthPresentation(Material contact)
        {
            if (m_ContactMaterial != null) Destroy(m_ContactMaterial);
            m_ContactMaterial = contact != null ? new Material(contact) { enableInstancing = true } : null;
            if (m_ContactMaterial != null) m_ContactMaterial.SetFloat("_ContactCore", .86f);
            if(contact!=null&&m_ContactView==null)
            {
                var view=new GameObject("Native contact batch");view.transform.SetParent(transform,true);
                m_ContactMesh=new Mesh{name="Native contact batch"};m_ContactMesh.MarkDynamic();view.AddComponent<MeshFilter>().sharedMesh=m_ContactMesh;
                m_ContactView=view.AddComponent<MeshRenderer>();m_ContactView.sortingOrder=20;m_ContactView.shadowCastingMode=ShadowCastingMode.Off;m_ContactView.receiveShadows=false;
                for(int i=0;i<1023;i++){int v=i*4,j=i*6;m_ContactUvs[v]=Vector2.zero;m_ContactUvs[v+1]=Vector2.right;m_ContactUvs[v+2]=Vector2.up;m_ContactUvs[v+3]=Vector2.one;m_ContactIndices[j]=v;m_ContactIndices[j+1]=v+2;m_ContactIndices[j+2]=v+1;m_ContactIndices[j+3]=v+2;m_ContactIndices[j+4]=v+3;m_ContactIndices[j+5]=v+1;}
            }
            if(m_ContactView!=null){m_ContactView.sharedMaterial=m_ContactMaterial;m_ContactView.enabled=false;}
            if(contact==null)
            {
                if(m_ContactView!=null)Destroy(m_ContactView.gameObject);if(m_ContactMesh!=null)Destroy(m_ContactMesh);
                m_ContactView=null;m_ContactMesh=null;
            }
            foreach (var batch in m_Batches.Values)
            {
                batch.Material.renderQueue = contact != null ? 3003 : 3001;
                batch.Material.SetFloat("_SwarmPointSampling", contact != null ? 1 : 0);
            }
        }

        sealed class Batch
        {
            public readonly Matrix4x4[] Matrices = new Matrix4x4[1023];
            public readonly Vector4[] UV = new Vector4[1023], Colors = new Vector4[1023];
            public readonly Vector4[] HaloColors = new Vector4[1023];
            public readonly Vector4[] HaloRadii = new Vector4[1023];
            public readonly float[] Brightness = new float[1023];
            public readonly float[] Actor = new float[1023];
            public readonly float[] HitFlash = new float[1023];
            public readonly MaterialPropertyBlock Properties = new();
            public Material Material;
            public int Count;
            public bool HasHalo;
        }
        struct FrameInfo { public Texture Texture; public Vector4 UV; public Vector2 Size, Center; }
        readonly Dictionary<Texture, Batch> m_Batches = new();
        readonly Dictionary<Sprite, FrameInfo> m_Frames = new();
        Mesh m_Quad;
        Shader m_Shader;
        Material m_HaloMaterial;
        MaterialPropertyBlock m_HaloProperties;
        Texture2D m_White, m_BladeWave;

        static Texture2D CreateCrescent()
        {
            var wave = new Texture2D(32, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 32; x++)
            {
                float t = (y - 31.5f) / 32;
                float edge = 1 - t * t;
                float d = edge * 29 - x;
                Color c = Color.Lerp(Color.white, new Color(.08f,.53f,1), d / 8);
                c.a = d < 0 ? 0 : Mathf.Clamp01(edge * 13 - d);
                wave.SetPixel(x,y,c);
            }
            wave.Apply(false, true);
            return wave;
        }
        Camera m_Camera;
        static readonly int UVId = Shader.PropertyToID("_UVRect"), ColorId = Shader.PropertyToID("_InstanceColor");
        static readonly int BrightnessId = Shader.PropertyToID("_InstanceBrightnessBoost");
        static readonly int HitFlashId = Shader.PropertyToID("_InstanceHitFlash");
        static readonly int HaloAtlasId = Shader.PropertyToID("_GlowAtlas");
        static readonly int HaloRadiusId = Shader.PropertyToID("_GlowInstanceRadius");
        static readonly int HaloTintId = Shader.PropertyToID("_GlowInstanceTint");

        void Awake()
        {
            m_Contact = new Batch();
            m_HaloProperties = new MaterialPropertyBlock();
            if (Library == null) Library = Resources.Load<SwarmVisualLibrary>("DOTS/SwarmVisualLibrary");
            var retainedMaterial = Resources.Load<Material>("DOTS/SwarmSprite");
            m_Shader = retainedMaterial != null ? retainedMaterial.shader : Shader.Find("RTS/DOTS/SwarmSprite");
            m_Quad = new Mesh { name = "Swarm shared quad" };
            m_Quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            m_Quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            m_Quad.triangles = new[] { 0, 1, 2, 2, 3, 0 };
            m_Quad.RecalculateBounds();
            m_White = new Texture2D(1, 1); m_White.SetPixel(0, 0, Color.white); m_White.Apply();
            if (Library != null)
                foreach (var visual in Library.Visuals)
                { Cache(visual.Idle); Cache(visual.Move); Cache(visual.Attack); Cache(visual.Dead); }
            EnsureBatch(m_White);
            m_BladeWave = CreateCrescent();
            EnsureBatch(m_BladeWave);
        }
        void Cache(Sprite[] frames)
        {
            if (frames == null) return;
            foreach (var sprite in frames)
            {
                if (sprite == null || m_Frames.ContainsKey(sprite)) continue;
                // Tight sprites trim transparent padding. Use matching mesh and UV bounds instead of
                // stretching their trimmed textureRect over the full source canvas.
                var vertices = sprite.vertices; var uv = sprite.uv;
                if (vertices.Length == 0 || uv.Length == 0) continue;
                Vector2 min = vertices[0], max = vertices[0], uvMin = uv[0], uvMax = uv[0];
                for (int i = 1; i < vertices.Length; i++) { min = Vector2.Min(min, vertices[i]); max = Vector2.Max(max, vertices[i]); }
                for (int i = 1; i < uv.Length; i++) { uvMin = Vector2.Min(uvMin, uv[i]); uvMax = Vector2.Max(uvMax, uv[i]); }
                m_Frames.Add(sprite, new FrameInfo
                {
                    Texture = sprite.texture,
                    UV = new Vector4(uvMin.x, uvMin.y, uvMax.x - uvMin.x, uvMax.y - uvMin.y),
                    Size = max - min, Center = (min + max) * 0.5f
                });
                EnsureBatch(sprite.texture);
            }
        }
        public void SetLibrary(SwarmVisualLibrary library)
        {
            if (library == null) return;
            Library = library;
            foreach (var visual in Library.Visuals)
            { Cache(visual.Idle); Cache(visual.Move); Cache(visual.Attack); Cache(visual.Dead); }
        }
        void EnsureBatch(Texture texture)
        {
            if (m_Batches.ContainsKey(texture) || m_Shader == null) return;
            var material = new Material(m_Shader) { name = "Swarm instanced sprites", enableInstancing = true };
            material.mainTexture = texture;
            if (HasDepthPresentation) { material.renderQueue = 3003; material.SetFloat("_SwarmPointSampling", 1); }
            m_Batches.Add(texture, new Batch { Material = material });
        }
        void LateUpdate()
        {
            m_ShadowSprites.Clear();
            VisibleInstances = 0; DrawCalls = 0; ContactInstances = 0; m_Contact.Count = 0;
            if(m_ContactView!=null)m_ContactView.enabled=false;
            if (!DrawEntities || Simulation == null || Simulation.World == null || !Simulation.World.IsCreated || m_Shader == null || !SystemInfo.supportsInstancing) return;
            if (m_Camera == null) m_Camera = Camera.main;
            if (m_Camera == null) return;
            foreach (var batch in m_Batches.Values)
            {
                batch.Count = 0;
                batch.HasHalo = false;
            }
            float vertical = m_Camera.orthographicSize + 5, horizontal = vertical * m_Camera.aspect + 5;
            Vector3 cameraPosition = m_Camera.transform.position;
            var data = Simulation.RenderData;
            for (int i = 0; i < data.Length; i++)
            {
                var item = data[i];
                if (math.abs(item.Position.x - cameraPosition.x) > horizontal || math.abs(item.Position.y - cameraPosition.y) > vertical) continue;
                SwarmVisualLibrary.Visual visual = Library != null && item.VisualId >= 0 && item.VisualId < Library.Visuals.Length ? Library.Visuals[item.VisualId] : null;
                Sprite sprite = visual?.Frame(item.State, item.Age, item.State == SwarmState.Attacking ? 0 : item.Entity.Index % 7);
                FrameInfo frame = sprite != null && m_Frames.TryGetValue(sprite, out var info) ? info : new FrameInfo
                { Texture = m_White, UV = new Vector4(0, 0, 1, 1), Size = Vector2.one * (item.Projectile != 0 ? 0.16f : 0.5f) };
                bool blade = (item.Effects & ShotEffect.Wave) != 0;
                if (blade) frame = new FrameInfo { Texture = m_BladeWave, UV = new Vector4(0,0,1,1), Size = new Vector2(.53f, 1.18f) };
                if (!m_Batches.TryGetValue(frame.Texture, out var batch)) continue;
                if (batch.Count == 1023) Flush(batch);
                float scale = (visual?.Scale ?? 1) * (item.VisualScale > 0 ? item.VisualScale : 1);
                float footY=item.Position.y+(visual?.FootOffset??0)*scale;
                if (ContactShadowsEnabled && HasDepthPresentation && item.Projectile == 0 && item.State != SwarmState.Dead && ContactInstances<1023)
                {
                    float width = Mathf.Clamp(frame.Size.x * scale * .34f, .48f, 1.18f);
                    int s = m_Contact.Count++;
                    m_Contact.Matrices[s] = Matrix4x4.TRS(new Vector3(item.Position.x, footY + width * .12f, -.8f),
                        Quaternion.identity, new Vector3(width, width * .42f, 1));
                    ContactInstances++;
                }
                bool rotate = blade || visual != null && visual.RotateWithVelocity;
                float angle = item.Spinning != 0 ? item.Age * 720 : rotate ? math.degrees(math.atan2(item.Direction.y, item.Direction.x)) : 0;
                float flip = !rotate && item.Direction.x < 0 ? -1 : 1;
                if (EmitShadowSprites && sprite != null && item.Projectile == 0 && item.State != SwarmState.Dead && m_ShadowSprites.Count < 1023)
                    m_ShadowSprites.Add(new SpriteShadowFrame
                    {
                        Texture = frame.Texture, UV = frame.UV, Min = frame.Center - frame.Size * .5f, Size = frame.Size,
                        Foot = new Vector2(0, visual?.FootOffset ?? 0), Flip = Vector2.one, HeightOffset = item.Height, Opacity = 1,
                        LocalToWorld = Matrix4x4.TRS(new Vector3(item.Position.x, item.Position.y, 0), Quaternion.identity, new Vector3(scale * flip, scale, 1))
                    });
                Quaternion rotation = Quaternion.Euler(0, 0, angle);
                Vector3 center = new(frame.Center.x * flip * scale, frame.Center.y * scale, 0);
                if (item.Projectile != 0) center = rotation * center;
                Vector3 position = new(item.Position.x + center.x, item.Position.y + item.Height + center.y,
                    -1f + (HasDepthPresentation&&item.Projectile==0?footY:item.Position.y) * 0.001f - (item.Projectile != 0 ? 0.1f : 0));
                int n = batch.Count++;
                var matrix = Matrix4x4.TRS(position, rotation, new Vector3(frame.Size.x * scale * flip, frame.Size.y * scale, 1));
                if (item.HitPose > 0)
                {
                    // The body provides ground travel. Lift the sprite clear of its contact shadow.
                    float elapsed = 1 - item.HitPose;
                    float launch = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .32f, elapsed));
                    float airborne = launch * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, .80f, elapsed)));
                    float landing = 1 - Mathf.Clamp01(Mathf.Abs(elapsed - .80f) / .20f);
                    float lean = item.HitDirection.x * .16f * airborne;
                    float squash = 1 + .04f * airborne - .09f * landing;
                    float foot = (visual?.FootOffset ?? 0) * scale;
                    float centerAboveFoot = center.y - foot;
                    matrix.m01 += lean * matrix.m11;
                    matrix.m03 += lean * centerAboveFoot;
                    matrix.m11 *= squash;
                    matrix.m13 += (squash - 1) * centerAboveFoot + .15f * airborne * scale;
                }
                batch.Matrices[n] = matrix;
                batch.UV[n] = frame.UV;
                Color tint = sprite != null ? Color.white : item.Faction == 0 ? Color.cyan : item.Projectile != 0 ? Color.yellow : new Color(0.8f, 0.25f, 0.2f);
                Color haloColor = Color.white;
                float spellRadius = 0;
                if (item.Projectile != 0 && sprite != null)
                {
                    switch (item.VisualId)
                    {
                        case 2 when item.Faction == 0:
                            haloColor = new Color(2.8f, .034f, .084f); spellRadius = 5; break;
                        case MonkSpellVisuals.Bolt:
                            haloColor = new Color(.92f, .08f, 1.8f); spellRadius = 6; break;
                        case MonkSpellVisuals.Impact:
                            haloColor = new Color(1.15f, .1f, 2.2f); spellRadius = 8; break;
                        case EnemyCombatVisuals.ShamanBolt:
                            haloColor = new Color(.42f, .025f, .72f); spellRadius = 6; break;
                        case EnemyCombatVisuals.ShamanImpact:
                            haloColor = new Color(.56f, .035f, .9f); spellRadius = 8; break;
                    }
                }
                if (item.Projectile == 0 && (item.Effects & ShotEffect.Gravity) != 0) tint = new Color(.85f,.48f,1);
                if (item.Projectile == 0 && (item.Effects & ShotEffect.Frost) != 0) tint = new Color(.44f,.82f,1);
                if ((item.Effects & ShotEffect.Frost) != 0) haloColor = new Color(.08f, 1.4f, 2.5f);
                if ((item.Effects & ShotEffect.Blast) != 0) haloColor = new Color(3, .8f, .1f);
                if ((item.Effects & ShotEffect.Wave) != 0) haloColor = new Color(.2f, 1, 2.5f);
                if (item.State == SwarmState.Dead) tint *= new Color(0.6f, 0.6f, 0.6f, Mathf.Clamp01(1 - item.Age / 0.8f));
                batch.Colors[n] = tint;
                batch.HaloColors[n] = spellRadius > 0 ? haloColor : tint;
                batch.Brightness[n] = item.Projectile == 0 ? ActorBrightnessBoost : 0;
                batch.Actor[n] = item.Projectile == 0 ? 1 : 0;
                batch.HitFlash[n] = item.HitFlash;
                bool halo = spellRadius > 0 || ActorHaloIntensity > 0 && ActorHaloRadiusPixels > 0 && sprite != null
                    && item.Projectile == 0 && item.State != SwarmState.Dead;
                float radius = spellRadius > 0 ? spellRadius : ActorHaloRadiusPixels;
                batch.HaloRadii[n] = halo ? new Vector4(
                    radius / Mathf.Max(1, frame.UV.z * frame.Texture.width),
                    radius / Mathf.Max(1, frame.UV.w * frame.Texture.height), spellRadius > 0 ? 1 : 0, 0) : Vector4.zero;
                batch.HasHalo |= halo;
                VisibleInstances++;
            }
            foreach (var batch in m_Batches.Values) Flush(batch);
            FlushContact();
        }
        void FlushContact()
        {
            if (m_Contact.Count == 0 || m_ContactMaterial == null) return;
            for(int i=0;i<m_Contact.Count;i++)
            {
                var m=m_Contact.Matrices[i];int v=i*4;
                m_ContactVertices[v]=m.MultiplyPoint3x4(new Vector3(-.5f,-.5f));m_ContactVertices[v+1]=m.MultiplyPoint3x4(new Vector3(.5f,-.5f));m_ContactVertices[v+2]=m.MultiplyPoint3x4(new Vector3(-.5f,.5f));m_ContactVertices[v+3]=m.MultiplyPoint3x4(new Vector3(.5f,.5f));
            }
            m_ContactMesh.Clear();m_ContactMesh.SetVertices(m_ContactVertices,0,m_Contact.Count*4);m_ContactMesh.SetUVs(0,m_ContactUvs,0,m_Contact.Count*4);m_ContactMesh.SetTriangles(m_ContactIndices,0,m_Contact.Count*6,0);m_ContactMesh.RecalculateBounds();
            m_Contact.Properties.SetTexture("_ContactFog", FogTexture != null ? FogTexture : m_White);
            m_Contact.Properties.SetVector("_ContactFogBounds", FogBounds);
            m_Contact.Properties.SetFloat("_ContactFogEnabled", FogEnabled ? 1 : 0);
            m_ContactView.SetPropertyBlock(m_Contact.Properties);m_ContactView.enabled=true;
            m_Contact.Count = 0;
        }
        void Flush(Batch batch)
        {
            if (batch.Count == 0) return;
            batch.Properties.SetVectorArray(UVId, batch.UV);
            batch.Properties.SetVectorArray(ColorId, batch.Colors);
            batch.Properties.SetFloatArray(BrightnessId, batch.Brightness);
            batch.Properties.SetFloatArray("_IsActor", batch.Actor);
            batch.Properties.SetFloatArray(HitFlashId, batch.HitFlash);
            batch.Properties.SetTexture("_SwarmFog", SoftFogTexture != null ? SoftFogTexture : FogTexture != null ? FogTexture : m_White);
            batch.Properties.SetFloat("_SwarmSoftFog", SoftFogTexture != null ? 1 : 0);
            batch.Properties.SetVector("_SwarmFogBounds", FogBounds);
            batch.Properties.SetFloat("_SwarmFogEnabled", FogEnabled ? 1 : 0);
            batch.Properties.SetColor("_SwarmLight", EnvironmentColor);
            Graphics.DrawMeshInstanced(m_Quad, 0, batch.Material, batch.Matrices, batch.Count, batch.Properties,
                ShadowCastingMode.Off, false, gameObject.layer, m_Camera, LightProbeUsage.Off);
            if (batch.HasHalo) DrawHalo(batch);
            batch.HasHalo = false;
            DrawCalls++; batch.Count = 0;
        }

        void DrawHalo(Batch batch)
        {
            if (m_HaloMaterial == null)
            {
                var shader = Resources.Load<Shader>("WorldSpriteGlow");
                if (shader == null || !shader.isSupported) return;
                m_HaloMaterial = new Material(shader) { name = "Swarm sprite color halos", enableInstancing = true, renderQueue = 3004 };
            }
            m_HaloProperties.SetTexture("_MainTex", batch.Material.mainTexture);
            m_HaloProperties.SetTexture("_FogTex", FogTexture != null ? FogTexture : m_White);
            m_HaloProperties.SetVector("_FogBounds", FogBounds);
            m_HaloProperties.SetFloat("_MaskFog", FogEnabled ? 1 : 0);
            m_HaloProperties.SetFloat("_OutsideOnly", 1);
            m_HaloProperties.SetFloat("_Intensity", ActorHaloIntensity);
            m_HaloProperties.SetVectorArray(HaloAtlasId, batch.UV);
            m_HaloProperties.SetVectorArray(HaloRadiusId, batch.HaloRadii);
            m_HaloProperties.SetVectorArray(HaloTintId, batch.HaloColors);
            Graphics.DrawMeshInstanced(m_Quad, 0, m_HaloMaterial, batch.Matrices, batch.Count, m_HaloProperties,
                ShadowCastingMode.Off, false, gameObject.layer, m_Camera, LightProbeUsage.Off);
            DrawCalls++;
        }

        void OnDestroy()
        {
            if (m_ContactMaterial != null) Destroy(m_ContactMaterial);
            if(m_ContactView!=null)Destroy(m_ContactView.gameObject);if(m_ContactMesh!=null)Destroy(m_ContactMesh);
            foreach (var batch in m_Batches.Values) if (batch.Material != null) Destroy(batch.Material);
            if (m_Quad != null) Destroy(m_Quad);
            if (m_HaloMaterial != null) Destroy(m_HaloMaterial);
            if (m_BladeWave != null) Destroy(m_BladeWave);
            if (m_White != null) Destroy(m_White);
        }
    }
}
