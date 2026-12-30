using System;
using System.Collections.Generic;
using RTS.DOTS;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public partial class EnemyWaveManager
{
    sealed class Camp
    {
        public int Id, GuardCount, BaseRaid, MaxHealth;
        public FourRivalsPreview.Rival Rival;
        public RTS.SaveLoad.RivalScoutSaveData Scouting;
        public RTS.SaveLoad.RivalAmbushSaveData Ambush;
        public string AmbushDecision;
        public Entity Core;
        public Entity Supply;
        public RivalSupplyBudget Budget;
        public bool WasAlive, Announced;
        public float2 Home;
        public readonly List<Entity> Troops = new();
        public SpriteRenderer Tower;
        public readonly SpriteRenderer[] Stations = new SpriteRenderer[3];
        public StructureHealthBar HealthBar;
        public int Quota(int day) => Mathf.RoundToInt(BaseRaid * Mathf.Min(2.5f, 1 + .15f * (day - 1)));
    }

    public bool Conquest { get; internal set; }
    internal FourRivalsPreview Preview { get; set; }
    internal bool Campaign { get; set; }
    Camp[] m_Camps;
    readonly List<ResourceNodeBase> m_RichNodes = new();
    int m_RichSeen;
    float m_NextNotice;
    internal bool OutpostSpotted { get; private set; }
    internal bool RichNodeSpotted => m_RichSeen != 0;
    FogOfWarManager m_CampFog;
    SwarmSimulationSystem Swarm => m_Bridge.Simulation;
    EntityManager Entities => Swarm.EntityManager;
    public int CampCount => Preview ? Preview.Count : m_Generator.GeneratedMap.Layout.Regions.Length - 1;
    public int RemainingCamps => m_Bridge.Gameplay.RemainingOutposts;
    public bool TryCamp(int index, out Vector3 position)
    {
        position = default;
        if (m_Camps == null || index >= m_Camps.Length) return false;
        var camp = m_Camps[index];
        position = (Vector2)camp.Home;
        return Swarm.TryGetBody(camp.Core, out _);
    }

    internal SpriteRenderer CoreSprite(Entity target)
    {
        if (m_Camps != null)
            foreach (var camp in m_Camps)
                if (camp != null && camp.Core == target) return camp.Tower;
        return null;
    }

    internal bool TryPickGate(Vector2 point, out Entity target)
    {
        target = Entity.Null;
        if (m_Camps == null) return false;
        foreach (var camp in m_Camps)
        {
            Vector2 delta = point - (Vector2)camp.Home;
            if (Mathf.Abs(delta.x) > 1.36f || delta.y < -.78f || delta.y > 1.55f
                || !camp.Tower.gameObject.activeInHierarchy || IsLost(camp.Core)) continue;
            target = camp.Core;
            return true;
        }
        return false;
    }

    internal bool IsProtectedStronghold(Entity target) => m_Camps != null
        && m_Camps.Length >= ConquestResearchProgress.StrongholdId
        && target == m_Camps[ConquestResearchProgress.StrongholdId - 1].Core
        && m_Bridge.Gameplay.ConquestResearch.StrongholdProtected;

    public void InitializeOutposts(WorldDepthPresentation depth, FogOfWarManager fog, Texture2D atlas, bool restoring)
    {
        m_CampFog = fog;
        m_Bridge.Outposts = this;
        var map = m_Generator.GeneratedMap;
        var homes = new float2[CampCount];
        m_Camps = new Camp[homes.Length];
        if (!Campaign)
        {
            if (!atlas) throw new InvalidOperationException("Missing outpost sprite atlas.");
            int half = atlas.width / 2;
            Sprite Slice(int x, int y, float width, float pivot) => Sprite.Create(atlas,
                new Rect(x * half, y * half, half, half), new Vector2(.5f, pivot), half / width, 0, SpriteMeshType.FullRect);
            m_CampArt = new[] { Slice(0, 1, 3.05f, .37f), Slice(0, 0, 2.35f, .24f),
                Slice(1, 1, 2.65f, .25f), Slice(1, 0, 1.65f, .32f) };
        }
        for (int id = 1; id <= homes.Length; id++)
        {
            var region = map.Layout.Regions[id];
            var tile = m_Generator.OriginCell + new Vector3Int(region.X, region.Y, 0);
            float2 center = (Vector2)m_TilemapManager.WalkableTilemap.GetCellCenterWorld(tile);
            var rival = Preview ? Preview.GetRival(id) : null;
            var camp = m_Camps[id - 1] = new Camp
            {
                Id = id,
                Rival = rival,
                GuardCount = rival?.Guards ?? (id == 1 ? 4 : id == 4 ? 15 : 8),
                BaseRaid = rival?.BaseRaid ?? (id == 1 ? 3 : id == 4 ? 10 : 6),
                MaxHealth = rival?.CoreHealth ?? (id == 1 ? 800 : id == 4 ? 3000 : 1600),
                Home = center
            };
            if (restoring) continue;
            var settings = EnemySpawnSettings.Default;
            settings.Speed = settings.Damage = 0;
            settings.Health = camp.MaxHealth;
            settings.Radius = .75f;
            if (!Swarm.TryResolveSpawnPosition(center, settings.Radius, out camp.Home))
                throw new InvalidOperationException($"No room for outpost {id}");
            camp.Core = Spawn(camp, settings, camp.Home, OutpostOrder.Core);
            if (camp.Core == Entity.Null) throw new InvalidOperationException($"Cannot create outpost {id}");
            if (rival != null && rival.Leader && !SpawnCampUnit(camp, rival.Leader))
                throw new InvalidOperationException($"Cannot place the leader for {rival.Name}.");
            for (int n = camp.Troops.Count; n < camp.GuardCount + camp.BaseRaid; n++) Recruit(camp);
        }
        if (restoring)
        {
            var firstScout = new bool[m_Camps.Length];
            foreach (var entity in Swarm.OutpostRoster())
            {
                var a = Entities.GetComponentData<SwarmAgent>(entity);
                if (a.OutpostId == 0 || !Swarm.TryGetBody(entity, out _)) continue;
                var camp = m_Camps[a.OutpostId - 1];
                camp.Home = a.Home;
                if (a.Order == OutpostOrder.Core) camp.Core = entity;
                else if (a.Order == OutpostOrder.Supply) camp.Supply = entity;
                else
                {
                    var body = Entities.GetComponentData<CombatBody>(entity);
                    a.GuardPost = FindPost(camp, body.Radius, body.Position - camp.Home);
                    if (a.Order == OutpostOrder.Scout)
                    {
                        a.ScoutWing = (sbyte)(firstScout[a.OutpostId - 1] ? 1 : -1);
                        firstScout[a.OutpostId - 1] = true;
                    }
                    Entities.SetComponentData(entity, a);
                    camp.Troops.Add(entity);
                }
            }
        }
        if (Campaign)
        {
            InitializeSupplies(restoring ? MatchLoadBootstrap.Pending.Wave.RivalSupplies : null);
            m_Bridge.Gameplay.RestoreRegionalChoices(restoring ? MatchLoadBootstrap.Pending.Wave.RivalRewardChoices : 0);
        }
        foreach (var camp in m_Camps)
        {
            homes[camp.Id - 1] = camp.Home;
            camp.WasAlive = Swarm.TryGetBody(camp.Core, out _);
            camp.Announced = restoring && fog.IsWorldPositionExplored((Vector2)camp.Home);
            OutpostSpotted |= camp.Announced && camp.WasAlive;
            var rival = camp.Rival;
            CreateCampView(camp, Campaign
                ? new[] { rival.Keep, rival.LeftWing, rival.RightWing, rival.SupplyBuilding }
                : m_CampArt);
            depth.RegisterOutpost(camp.Tower);
            foreach (var station in camp.Stations) depth.RegisterOutpost(station);
            Enrich(camp, camp.Id == 1 || camp.Id == 3 ? 0 : 1, restoring);
            if (camp.Id == 4) Enrich(camp, 0, restoring);
        }
        if (!restoring && m_Generator.SaveSettings.FrontierEconomy) InitializeResourceStock();
        if (restoring)
            foreach (var node in m_RichNodes)
                if (fog.IsWorldPositionExplored(node.DotsCenter)) m_RichSeen |= 1 << (int)node.ResourceType;
        Swarm.ConfigureOutpostRoutes(homes);
        if (Preview)
        {
            if (restoring)
            {
                RestoreScouting(MatchLoadBootstrap.Pending.Wave.RivalScouting);
                RestoreAmbushes(MatchLoadBootstrap.Pending.Wave.RivalAmbushes);
                m_CampaignJournal.AddRange(MatchLoadBootstrap.Pending.Wave.RivalJournal);
                SyncRivalHostility();
            }
            else UpdateRivalDiplomacy(m_DayNightCycleManager.CurrentPhase);
        }
        RefreshCamps();
    }

    Entity Spawn(Camp camp, EnemySpawnSettings settings, float2 position, OutpostOrder order)
    {
        var entity = Swarm.SpawnEnemy(position, settings);
        if (entity == Entity.Null) return entity;
        var agent = Entities.GetComponentData<SwarmAgent>(entity);
        agent.OutpostId = camp.Id;
        agent.Home = camp.Home;
        agent.Order = order;
        agent.Target = Entity.Null;
        Entities.SetComponentData(entity, agent);
        return entity;
    }

    // Rebuild reservations from live entities only during recruitment or restore.
    float2 FindPost(Camp camp, float radius, float2 preferred)
    {
        var occupied = new float2[camp.Troops.Count];
        for (int i = 0; i < occupied.Length; i++)
            occupied[i] = Entities.GetComponentData<SwarmAgent>(camp.Troops[i]).GuardPost;

        float best = float.PositiveInfinity;
        float2 result = default;
        for (int row = -5; row <= 5; row++)
        for (int col = -5; col <= 5; col++)
        {
            float2 candidate = new float2((col + (row & 1) * .5f) * 1.92f, row * 1.7f);
            if (math.lengthsq(candidate) > 64 || CampLayout.Clearance(candidate) < .22f) continue;
            float score = math.distancesq(candidate, preferred);
            if (score >= best) continue;
            bool taken = false;
            foreach (var post in occupied)
                if (math.distancesq(candidate, post) < 2.89f) { taken = true; break; }
            if (taken || !Swarm.TryResolveSpawnPosition(camp.Home + candidate, radius, out var resolved)
                || math.distancesq(resolved, camp.Home + candidate) > .001f) continue;
            best = score;
            result = candidate;
        }
        return result;
    }

    // Sample at recruitment intervals, not every frame. A tree or new building
    // can cut off the last approach even though the post itself is walkable.
    void RecoverBlockedGuards(Camp camp)
    {
        foreach (var entity in camp.Troops)
        {
            var a = Entities.GetComponentData<SwarmAgent>(entity);
            if (a.Order != OutpostOrder.Guard || a.Target != Entity.Null) continue;
            var body = Entities.GetComponentData<CombatBody>(entity);
            float2 offset = body.Position - camp.Home;
            if (math.distancesq(offset, a.GuardPost) > 1 && math.any(a.LastApproachPosition != 0)
                && math.distancesq(offset, a.LastApproachPosition) < 1)
            {
                // Prefer the ground already reached. Two nearer grid points can
                // both be behind the same tree, causing endless reassignment.
                bool free = math.lengthsq(offset) <= 64 && CampLayout.Clearance(offset) > .22f;
                foreach (var other in camp.Troops)
                    if (other != entity && math.distancesq(offset, Entities.GetComponentData<SwarmAgent>(other).GuardPost) < 2.89f)
                    { free = false; break; }
                float2 alternate = free ? offset : FindPost(camp, body.Radius, offset);
                if (math.any(alternate != 0))
                {
                    a.GuardPost = alternate;
                    a.CampRepath = 0;
                }
            }
            a.LastApproachPosition = offset;
            Entities.SetComponentData(entity, a);
        }
    }

    void Recruit(Camp camp, bool pay = false)
    {
        if (pay && camp.Budget.Stock < camp.Rival.RecruitCost) return;
        int n = camp.Troops.Count;
        var unit = camp.Rival == null
            ? LegacyRecruit(camp, n)
            : camp.Rival.Roster[n % camp.Rival.Roster.Length];
        if (SpawnCampUnit(camp, unit) && pay) camp.Budget.Stock -= camp.Rival.RecruitCost;
    }

    bool SpawnCampUnit(Camp camp, EnemyUnit unit)
    {
        int n = camp.Troops.Count;
        var settings = unit.GetDotsSettings();
        settings.VisualId = unit.DotsVisualId;
        settings.ProjectileVisualId = unit.DotsProjectileVisualId;
        if (Campaign)
        {
            settings.Health *= 1 + camp.Rival.TroopHealthBonusPercent * .01f;
            settings.Damage = Mathf.RoundToInt(settings.Damage * (1 + camp.Rival.TroopDamageBonusPercent * .01f));
        }
        float angle = n * 2.4f;
        var preferred = new float2(math.cos(angle), math.sin(angle)) * (3f + n % 4 * 1.15f);
        float2 post = FindPost(camp, settings.Radius, preferred);
        if (!math.any(post != 0)) return false;
        var entity = Spawn(camp, settings, camp.Home + post, OutpostOrder.Guard);
        if (entity == Entity.Null) return false;
        var agent = Entities.GetComponentData<SwarmAgent>(entity);
        agent.GuardPost = post;
        Entities.SetComponentData(entity, agent);
        camp.Troops.Add(entity);
        return true;
    }

    EnemyUnit LegacyRecruit(Camp camp, int n)
    {
        bool boss = camp.Id == 4 && !camp.Troops.Exists(e =>
            Entities.GetComponentData<SwarmAgent>(e).VisualId == EnemyCombatVisuals.Minotaur);
        int slot = boss ? 4 : camp.Id switch
        {
            2 when n % 2 == 0 => 1,
            3 when n % 3 == 1 => 2,
            4 when n % 5 == 2 => 3,
            >= 3 when n % 3 == 0 => 1,
            _ => 0
        };
        return TacticalPlan.PrefabForSlot(slot).GetComponent<EnemyUnit>();
    }

    int m_Discovered;
    float m_NextDiscovery;
    void DiscoverVisibleTroops(Camp camp)
    {
        if (m_Discovered == 31) return;
        foreach (var entity in camp.Troops)
        {
            if (!Swarm.TryGetBody(entity, out var body)) continue;
            int slot = Entities.GetComponentData<SwarmAgent>(entity).VisualId switch
            {
                EnemyCombatVisuals.Gnoll => 1, EnemyCombatVisuals.Lancer => 2,
                EnemyCombatVisuals.Shaman => 3, EnemyCombatVisuals.Minotaur => 4,
                SkullAttackTiming.VisualId => 0, _ => -1
            };
            if (slot < 0) continue;
            if ((m_Discovered & (1 << slot)) != 0 || !m_CampFog.IsWorldPositionVisible((Vector2)body.Position)) continue;
            m_Discovered |= 1 << slot;
            Spawned?.Invoke(new WaveSpawnRecord { Day = GetCurrentDay(), PrefabSlot = slot, Position = (Vector2)body.Position });
        }
    }

    int MusterNightRaid(Camp camp, int requested)
    {
        int guards = 0;
        foreach (var entity in camp.Troops)
            if (Entities.GetComponentData<SwarmAgent>(entity).Order == OutpostOrder.Guard) guards++;
        int sent = 0;
        int available = Mathf.Min(requested, guards - Mathf.Max(2, camp.GuardCount / 2));
        foreach (var entity in camp.Troops)
        {
            if (sent >= available) break;
            var agent = Entities.GetComponentData<SwarmAgent>(entity);
            if (agent.Order != OutpostOrder.Guard || agent.Target != Entity.Null
                || camp.Rival.Leader && agent.VisualId == camp.Rival.Leader.DotsVisualId) continue;
            SetExpeditionOrder(entity, OutpostOrder.Rally);
            sent++;
        }
        return sent;
    }

    void ChangeOrders(DayNightPhase phase)
    {
        if (Preview) UpdateRivalDiplomacy(phase);
        bool rally = false, raid = false;
        foreach (var camp in m_Camps)
        {
            bool alive = Swarm.TryGetBody(camp.Core, out _) && IsHostile(camp.Id);
            camp.Troops.RemoveAll(IsLost);
            int day = GetCurrentDay();
            int scheduled = Campaign ? RivalCombatBalance.NightRaidSize(camp.Id, day) : 0;
            if (phase == DayNightPhase.Dusk && alive && scheduled > 0)
                rally |= MusterNightRaid(camp, scheduled) > 0;
            int quota = Mathf.Min(camp.Quota(day), camp.Troops.Count - camp.GuardCount);
            foreach (var entity in camp.Troops)
            {
                var a = Entities.GetComponentData<SwarmAgent>(entity);
                if (phase == DayNightPhase.Day && a.Order == OutpostOrder.Raid)
                    a.Order = OutpostOrder.Return;
                else if (phase == DayNightPhase.Dusk && alive && scheduled == 0 && camp.Rival?.OpportunityRaids != true
                    && a.Order == OutpostOrder.Guard && quota-- > 0)
                    a.Order = OutpostOrder.Rally;
                else if (phase == DayNightPhase.Night && a.Order == OutpostOrder.Rally)
                    a.Order = alive ? OutpostOrder.Raid : OutpostOrder.Guard;
                else continue;
                rally |= a.Order == OutpostOrder.Rally;
                raid |= a.Order == OutpostOrder.Raid;
                a.ThinkTimer = 0;
                a.Target = Entity.Null;
                a.Windup = -1;
                Entities.SetComponentData(entity, a);
            }
        }
        // Phase warnings are global and never reveal which route is under attack.
        if (rally) CrownAudio.Play("Muster", .21f * GameFlowMenu.AlertVolume);
        if (raid) CrownAudio.Play("RaidHorn", .29f * GameFlowMenu.AlertVolume);
    }

    bool IsLost(Entity entity) => !Swarm.TryGetBody(entity, out _);

    void TickCamps(float dt)
    {
        if (Preview)
        {
            UpdateRivalDiplomacy(m_DayNightCycleManager.CurrentPhase);
            TickScouting();
            TickAmbushes();
        }
        RefreshCamps();
        if (m_DayNightCycleManager.CurrentPhase != DayNightPhase.Day) return;
        foreach (var camp in m_Camps)
        {
            if (IsLost(camp.Core)) continue;
            if (Campaign) AccrueSupply(camp, dt);
            var core = Entities.GetComponentData<SwarmAgent>(camp.Core);
            core.RecruitmentTimer = Mathf.Max(0, core.RecruitmentTimer - dt);
            if (core.RecruitmentTimer > 0) { Entities.SetComponentData(camp.Core, core); continue; }
            camp.Troops.RemoveAll(IsLost);
            RecoverBlockedGuards(camp);
            if (camp.Troops.Count < camp.GuardCount + camp.Quota(GetCurrentDay())) Recruit(camp, pay: Campaign);
            core.RecruitmentTimer = camp.Rival?.RecruitmentSeconds ?? (camp.Id == 3 ? 3 : 6);
            Entities.SetComponentData(camp.Core, core);
        }
    }

    void RefreshCamps()
    {
        bool checkVisibility = Time.time >= m_NextDiscovery;
        if (checkVisibility) m_NextDiscovery = Time.time + .2f;
        int alive = 0;
        Vector3? fallen = null;
        if (Campaign)
        {
            var stronghold = m_Camps[ConquestResearchProgress.StrongholdId - 1];
            m_Bridge.Gameplay.StrongholdSupplyProtected = !IsLost(stronghold.Supply) && !IsLost(stronghold.Core);
        }
        bool shielded = m_Bridge.Gameplay.ConquestResearch.StrongholdProtected;
        foreach (var camp in m_Camps)
        {
            if (checkVisibility) DiscoverVisibleTroops(camp);
            bool active = Swarm.TryGetBody(camp.Core, out var body);
            if (active) alive++;
            else if (camp.WasAlive)
            {
                if (Campaign)
                {
                    RecordCampaignEvent(camp.Id, CampaignEvent.Conquered);
                    WithdrawDefeatedRival(camp);
                }
                if (m_CampFog.IsWorldPositionVisible((Vector2)camp.Home)
                    && CrownAudio.InView((Vector2)camp.Home, out _)) fallen = (Vector2)camp.Home;
            }
            camp.WasAlive = active;
            bool visible = active && m_CampFog.IsWorldPositionVisible((Vector2)camp.Home);
            if (visible && checkVisibility && !camp.Announced && Time.time >= m_NextNotice
                && CrownAudio.InView((Vector2)camp.Home, out _))
            {
                camp.Announced = OutpostSpotted = true;
                CrownAudio.World(camp.Id == 4 ? "KeepSight" : "CampSight", (Vector2)camp.Home, .23f);
                m_NextNotice = Time.time + 1.8f;
            }
            foreach (var station in camp.Stations)
            {
                bool show = m_CampFog.IsWorldPositionVisible(station.transform.position);
                if (station.enabled != show) station.enabled = show;
                bool intact = active && (!Campaign || station != camp.Stations[2] || !IsLost(camp.Supply));
                if (show) station.color = intact ? CampTint : new Color(.55f, .5f, .48f);
            }
            if (camp.Tower.gameObject.activeSelf != visible) camp.Tower.gameObject.SetActive(visible);
            if (visible)
            {
                camp.HealthBar.SetHealth((float)body.Health / camp.MaxHealth,
                    shielded && camp.Id == ConquestResearchProgress.StrongholdId ? StrongholdShieldColor : CampHealthColor);
            }
        }
        m_Bridge.Gameplay.SetOutpostProgress(m_Camps.Length, alive);
        if (Campaign && alive == 1) AnnounceLastRival();
        if (fallen.HasValue && alive > 0) CrownAudio.World("CampFall", fallen.Value, .3f);
        if (!checkVisibility || m_RichSeen == 3 || Time.time < m_NextNotice || alive == 0) return;
        foreach (var node in m_RichNodes)
        {
            if (!node) continue;
            int bit = 1 << (int)node.ResourceType;
            if ((m_RichSeen & bit) != 0 || !m_CampFog.IsWorldPositionVisible(node.DotsCenter)
                || !CrownAudio.InView(node.DotsCenter, out _)) continue;
            m_RichSeen |= bit;
            CrownAudio.World(node.ResourceType == ResourceType.Wood ? "RichGrove" : "RichVein", node.DotsCenter, .19f);
            m_NextNotice = Time.time + 1.2f;
            break;
        }
    }

    void WithdrawDefeatedRival(Camp camp)
    {
        if (!IsLost(camp.Supply)) Swarm.Remove(camp.Supply);
        var away = math.normalizesafe(camp.Home - Swarm.Goal, new float2(1, 0));
        foreach (var entity in camp.Troops)
        {
            if (!Swarm.TryGetBody(entity, out var body)) continue;
            var agent = Entities.GetComponentData<SwarmAgent>(entity);
            agent.Order = OutpostOrder.Guard;
            agent.State = SwarmState.Retreating;
            agent.StateTimer = 0;
            agent.Target = Entity.Null;
            agent.Windup = -1;
            agent.RetreatGoal = body.Position + away * 24;
            body.Targetable = 0;
            Entities.SetComponentData(entity, body);
            Entities.SetComponentData(entity, agent);
        }
    }

    Color CampTint => Campaign ? Color.white : new Color(.78f, .79f, .73f);
    static readonly Color CampHealthColor = new(1, .22f, .12f);
    static readonly Color StrongholdShieldColor = new(.34f, .78f, 1);
    Sprite[] m_CampArt;
    void CreateCampView(Camp camp, Sprite[] art)
    {
        var sprite = art[0];
        var tower = camp.Tower = new GameObject(camp.Rival?.Name ?? $"Ruined Keep {camp.Id}").AddComponent<SpriteRenderer>();
        tower.transform.SetParent(transform, false);
        tower.transform.position = (Vector2)camp.Home;
        tower.sprite = sprite;
        tower.color = CampTint;
        string[] labels = { "Barracks tent", "Training yard", "Camp kitchen" };
        for (int j = 0; j < camp.Stations.Length; j++)
        {
            var prop = camp.Stations[j] = new GameObject(Campaign ? art[j + 1].name : labels[j]).AddComponent<SpriteRenderer>();
            prop.transform.SetParent(transform, false);
            prop.transform.position = (Vector2)(camp.Home + CampLayout.Station(j));
            prop.sprite = art[j + 1];
            if (Campaign)
            {
                // Each faction shares one atlas PPU. Fit the wings and supply to their own footprints.
                var size = prop.sprite.bounds.size;
                float scale = j == 2 ? Mathf.Min(1.7f / size.x, 1.85f / size.y)
                    : Mathf.Min(2.1f / size.x, 2.25f / size.y);
                prop.transform.localScale = new Vector3(scale, scale, 1);
            }
            prop.color = CampTint;
        }
        if (Campaign)
        {
            camp.Stations[2].name = camp.Rival.RegionalSupply;
            if (Swarm.TryGetBody(camp.Supply, out var supply))
                camp.Stations[2].transform.position = (Vector2)supply.Position;
        }
        camp.HealthBar = StructureHealthBar.Create(tower, 300);
        camp.HealthBar.transform.localScale = Vector3.one * .8f;
        camp.HealthBar.transform.localPosition = new Vector3(0, sprite.bounds.max.y + .09f);
        if (Campaign && camp.Rival.Leader && camp.Rival.Leader.UnitIcon)
        {
            var portrait = new GameObject("Leader emblem").AddComponent<SpriteRenderer>();
            portrait.transform.SetParent(tower.transform, false);
            portrait.sprite = camp.Rival.Leader.UnitIcon;
            portrait.transform.localPosition = new Vector3(0, sprite.bounds.max.y + .58f);
            portrait.transform.localScale = Vector3.one * (.65f / portrait.sprite.bounds.size.x);
            portrait.sortingOrder = 302;
        }

    }

    void InitializeResourceStock()
    {
        for (int index = 0; index < m_Generator.GeneratedMap.Resources.Count; index++)
        {
            var view = m_Generator.SavePlacementView(index);
            if (view == null || !view.TryGetComponent<ResourceNodeBase>(out var node)) continue;
            var entity = m_Bridge.RegisterResource(node);
            var resource = Entities.GetComponentData<GameplayResource>(entity);
            if (resource.Type is not (0 or 1)) continue;
            resource.InitialStock = (resource.Type, resource.Richness) switch
            {
                (0, 1) => 200, (0, 2) => 350, (0, _) => 80,
                _ => SwarmGameBridge.DefaultStock(resource.Type, resource.Richness)
            };
            resource.RemainingStock = resource.InitialStock;
            Entities.SetComponentData(entity, resource);
        }
    }

    void Enrich(Camp camp, int type, bool restoring)
    {
        var map = m_Generator.GeneratedMap;
        var nodes = new List<ResourceNodeBase>();
        for (int n = 0; n < map.Resources.Count; n++)
        {
            var p = map.Resources[n];
            if (p.IsStartingResource || map.Layout.RegionIds[map.Index(p.X, p.Y)] != camp.Id) continue;
            var view = m_Generator.SavePlacementView(n);
            if (view != null && view.TryGetComponent<ResourceNodeBase>(out var node) && (int)node.ResourceType == type)
                nodes.Add(node);
        }
        float Distance(ResourceNodeBase node) => math.distancesq((float2)(Vector2)node.DotsCenter, camp.Home);
        nodes.Sort((a, b) => Distance(a).CompareTo(Distance(b)));
        for (int n = 0; n < Mathf.Min(nodes.Count, type == 0 ? 4 : 2); n++)
        {
            var node = nodes[n];
            m_RichNodes.Add(node);
            var entity = m_Bridge.RegisterResource(node);
            var resource = Entities.GetComponentData<GameplayResource>(entity);
            if (!restoring || resource.InitialStock == 0)
                resource.Richness = (byte)(camp.Id == 4 && (type == 1 || m_Generator.SaveSettings.FrontierEconomy) ? 2 : 1);
            if (!restoring && type == 1)
                resource.InitialStock = resource.RemainingStock = SwarmGameBridge.DefaultStock(type, resource.Richness);
            Entities.SetComponentData(entity, resource);
            node.name = type == 0 ? "Ancient Tree" : "Rich Gold";
            Color tint = type == 0 ? new Color(.45f, 1, .82f) : new Color(1, .83f, .35f);
            if (m_Generator.SaveSettings.FrontierEconomy)
                tint = resource.Richness == 2 ? (type == 0 ? new Color(.37f, .72f, 1f) : new Color(.71f, .48f, 1f))
                    : new Color(.53f, 1f, .76f);
            foreach (var renderer in node.GetComponentsInChildren<SpriteRenderer>()) renderer.color = tint;
        }
    }
}
