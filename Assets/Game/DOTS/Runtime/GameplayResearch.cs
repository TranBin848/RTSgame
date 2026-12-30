using System;
using Unity.Entities;
using Unity.Collections;
using Unity.Mathematics;

namespace RTS.DOTS
{
    public enum ResearchResult : byte { Started, Unavailable, InvalidTechnology, InvalidTownHall, Busy, AlreadyUnlocked, InsufficientResources, MissingPrerequisite }
    [Serializable]
    public struct ResearchDefinition
    {
        public string Id, Prerequisite, SecondPrerequisite;
        public bool Combined => !string.IsNullOrEmpty(SecondPrerequisite);
        public int Wood, Gold, Meat;
        public float Duration, WoodMultiplier;
        public float CargoMultiplier, TrainingMultiplier, TowerMultiplier;
        public void Validate()
        {
            if (Wood < 0 || Gold < 0 || Meat < 0 || !math.isfinite(Duration) || Duration <= 0
                || !math.isfinite(WoodMultiplier) || WoodMultiplier < 1)
                throw new ArgumentException("Invalid research price, duration or multiplier.");
            if (!math.isfinite(CargoMultiplier) || CargoMultiplier < 0 || (CargoMultiplier > 0 && CargoMultiplier < 1)
                || !math.isfinite(TowerMultiplier) || TowerMultiplier < 0 || (TowerMultiplier > 0 && TowerMultiplier < 1)
                || !math.isfinite(TrainingMultiplier) || TrainingMultiplier < 0 || TrainingMultiplier > 1)
                throw new ArgumentException("Invalid cargo, tower or training modifier.");
        }
    }
    public struct PlayerResearch : IComponentData
    {
        public Entity TownHall;
        public float Elapsed;
        public byte Active, Unlocked;
        public ulong UnlockMask;
        public int Technology;
    }

    public readonly struct ConquestResearchProgress
    {
        public const int StrongholdId = 4;
        public const int TechnologiesPerRank = 6;
        public const int RankCount = 3;
        public const int StrongholdTechnologies = 24;
        public const int CampaignStrongholdTechnologies = 2 * TechnologiesPerRank;
        public const int DamagePercentPerRank = 25;
        public const int ProtectionPercentPerRank = 10;
        public const int CampaignProtectionPercentPerRank = 5;

        public readonly bool Enabled;
        public readonly int Completed;
        public readonly bool HasCombination;
        public readonly bool Campaign;
        readonly bool m_StrongholdShield, m_SupplyShield;
        public int Rank => math.min(RankCount, Completed / TechnologiesPerRank);
        public int ProtectionPercent => Rank * (Campaign ? CampaignProtectionPercentPerRank : ProtectionPercentPerRank);
        public bool CampaignResearchRequired => Campaign && Completed < CampaignStrongholdTechnologies;
        public bool StrongholdProtected => Enabled && (m_SupplyShield || CampaignResearchRequired
            || m_StrongholdShield && (Completed < StrongholdTechnologies || !HasCombination));
        public bool StrongholdSupplyProtected => Enabled && m_SupplyShield;

        internal ConquestResearchProgress(ulong completed, ulong combinations, bool strongholdShield, bool supplyShield, bool campaign)
        {
            Enabled = true;
            Completed = math.countbits(completed);
            HasCombination = (completed & combinations) != 0;
            Campaign = campaign;
            m_StrongholdShield = strongholdShield;
            m_SupplyShield = supplyShield;
        }
    }

    public partial class GameplaySimulationSystem
    {
        public const string EconomyToolsId = "economy_tools";
        ResearchDefinition m_ResearchDefinition;
        ResearchDefinition[] m_ResearchCatalog;
        bool m_ResearchConfigured;
        bool m_ConquestResearch;
        bool m_CampaignPricing;
        public bool UsesCampaignPricing => m_CampaignPricing;
        public int RegionalChoices { get; private set; }
        public int RegionalChoice(int id) => (RegionalChoices >> ((id - 1) * 2)) & 3;
        public void RestoreRegionalChoices(int choices)
        {
            RequireSnapshotMutable();
            RegionalChoices = choices;
        }
        public void ChooseRegionalReward(int id, int choice)
        {
            RequireSnapshotMutable();
            if (!UsesCampaignPricing || IsMatchOver || id < 1 || id > 4 || choice is not (1 or 2) || RegionalChoice(id) != 0) return;
            RegionalChoices |= choice << ((id - 1) * 2);
        }
        public float RegionalBuildFactor => RegionalChoice(1) == 2 ? .9f : 1f;
        public float RegionalConstructionSpeed => RegionalChoice(3) == 2 ? 1.15f : 1f;
        public float RegionalWoodFactor => RegionalChoice(1) == 1 ? 1.15f : 1f;
        bool m_StrongholdShield;
        public bool StrongholdSupplyProtected { get; set; }
        ulong m_CombinedResearchMask;
        public ConquestResearchProgress ConquestResearch => m_ResearchConfigured && m_ConquestResearch
            ? new ConquestResearchProgress(Research.UnlockMask, m_CombinedResearchMask, m_StrongholdShield,
                StrongholdSupplyProtected, m_CampaignPricing) : default;
        public bool CanUseArchery => !m_ResearchConfigured || IsTechnologyUnlocked("military_archery");
        public bool CanUseTowers => !m_ResearchConfigured || IsTechnologyUnlocked("expansion_tower");
        public float ResearchSpeed => (m_ConquestResearch ? 1f + .25f * math.clamp(OutpostCount - RemainingOutposts, 0, 3) : 1f)
            * (RegionalChoice(4) == 2 ? 1.2f : 1f);
        public float CargoMultiplier => Modifier("economy_cargo", 0) * (RegionalChoice(3) == 1 ? 1.15f : 1f);
        public float TrainingMultiplier => Modifier("military_training", 1) * (RegionalChoice(2) == 1 ? .85f : 1f);
        public float TowerMultiplier => Modifier("expansion_fortify", 2) * (RegionalChoice(2) == 2 ? 1.2f : 1f);
        float Modifier(string id, int kind)
        {
            if (!IsTechnologyUnlocked(id)) return 1;
            var definition = GetResearchDefinition(id);
            float value = kind == 0 ? definition.CargoMultiplier : kind == 1 ? definition.TrainingMultiplier : definition.TowerMultiplier;
            return value == 0 ? 1 : value;
        }
        public PlayerResearch Research => EntityManager.GetComponentData<PlayerResearch>(WalletEntity);
        public float ResearchDuration => !m_ResearchConfigured ? 0 : Research.Active != 0 ? m_ResearchCatalog[Research.Technology].Duration : m_ResearchDefinition.Duration;
        public ResearchDefinition ResearchSettings => m_ResearchDefinition;
        public string ActiveResearchId => Research.Active != 0 ? m_ResearchCatalog[Research.Technology].Id : null;
        public void ConfigureResearch(ResearchDefinition definition)
        {
            definition.Id = EconomyToolsId;
            ConfigureResearchCatalog(new[] { definition });
        }
        public void ConfigureResearchCatalog(ResearchDefinition[] definitions, bool conquest = false, bool strongholdShield = true,
            bool campaignPricing = false)
        { RequireSnapshotMutable();
            ValidateResearchCatalog(definitions);
            Dependency.Complete();
            if (m_ResearchConfigured) throw new InvalidOperationException("Research is already configured for this match.");
            m_LastMask = 0; m_Effects = 0;
            m_ResearchCatalog = (ResearchDefinition[])definitions.Clone();
            m_ConquestResearch = conquest;
            m_CampaignPricing = campaignPricing;
            RegionalChoices = 0;
            m_StrongholdShield = strongholdShield;
            StrongholdSupplyProtected = false;
            m_CombinedResearchMask = 0;
            for (int i = 0; i < m_ResearchCatalog.Length; i++)
            {
                ref var technology = ref m_ResearchCatalog[i];
                if (technology.Combined) m_CombinedResearchMask |= 1UL << i;
                if (!conquest) continue;
                if (technology.Id is "economy_road" or "economy_dusk" or "giant_axe" or "adrenaline_rush" or "battle_workers")
                {
                    // Keep a progression route open when army upkeep has exhausted nearby gold.
                    technology.Wood = (int)Math.Min(int.MaxValue, (long)ConquestResearchCost(technology.Wood, 75) + technology.Gold);
                    technology.Gold = 0;
                }
                else if (technology.Combined || technology.Id is "economy_tools" or "economy_cargo" or "military_archery"
                    or "military_training" or "expansion_tower")
                {
                    technology.Wood = ConquestResearchCost(technology.Wood, technology.Combined ? 70 : 55);
                    technology.Gold = ConquestResearchCost(technology.Gold, technology.Combined ? 50 : 35);
                }
                else
                {
                    technology.Wood = (int)Math.Min(int.MaxValue, (long)ConquestResearchCost(technology.Wood, 45)
                        + ConquestResearchCost(technology.Gold, 40));
                    technology.Gold = 0;
                }
                technology.Meat = ConquestResearchCost(technology.Meat, 50);
            }
            m_ResearchDefinition = m_ResearchCatalog[FindTechnology(EconomyToolsId)]; m_ResearchConfigured = true;
        }
        static int ConquestResearchCost(int price, int percent) => (int)Math.Min(int.MaxValue, ((long)price * percent + 99) / 100);
        public static void ValidateResearchCatalog(ResearchDefinition[] definitions)
        {
            if (definitions == null || definitions.Length == 0 || definitions.Length > 64)
                throw new ArgumentException("Research catalog must contain 1 to 64 supported technologies.");
            var ids = new System.Collections.Generic.Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var definition in definitions)
            {
                definition.Validate();
                if (!IsSupportedTechnology(definition.Id) || ids.ContainsKey(definition.Id))
                    throw new ArgumentException("Unknown or duplicate technology ID.");
                ids.Add(definition.Id, ids.Count);
            }
            if (!ids.ContainsKey(EconomyToolsId)) throw new ArgumentException("Catalog requires economy_tools.");
            for (int i = 0; i < definitions.Length; i++)
            {
                Visit(i, 0);
            }
            void Visit(int index, ulong path)
            {
                ulong bit = 1UL << index;
                if ((path & bit) != 0) throw new ArgumentException("Cyclic research prerequisites.");
                foreach (var parent in new[] { definitions[index].Prerequisite, definitions[index].SecondPrerequisite })
                {
                    if (string.IsNullOrEmpty(parent)) continue;
                    if (!ids.TryGetValue(parent, out int next)) throw new ArgumentException("Missing prerequisite.");
                    Visit(next, path | bit);
                }
            }
        }
        static bool IsSupportedTechnology(string id) => id == EconomyToolsId || id == "economy_cargo" || id == "military_archery"
            || id == "military_training" || id == "expansion_tower" || id == "expansion_fortify"
            || id == "economy_road"
            || id == "economy_dusk"
            || id == "military_hold"
            || id == "military_volley"
            || id == "expansion_beacon"
            || id == "expansion_supply"
            || id == "combo_ammo"
            || id == "combo_focus"
            || id == "combo_rations" || EvolutionTree.Find(id) != 0;
        ulong m_LastMask;
        Evolution m_Effects;
        internal Evolution Upgrades
        {
            get
            {
                if (!m_ResearchConfigured) return 0;
                ulong mask = Research.UnlockMask;
                if (m_LastMask == mask) return m_Effects;
                m_LastMask = mask;
                m_Effects = 0;
                for (int i = 0; i < m_ResearchCatalog.Length; i++)
                    if ((mask & (1UL << i)) != 0) m_Effects |= EvolutionTree.Find(m_ResearchCatalog[i].Id);
                return m_Effects;
            }
        }
        int FindTechnology(string id)
        {
            if (m_ResearchCatalog != null) for (int i = 0; i < m_ResearchCatalog.Length; i++) if (m_ResearchCatalog[i].Id == id) return i;
            return -1;
        }
        public bool HasTechnology(string id) => m_ResearchConfigured && FindTechnology(id) >= 0;
        public ResearchDefinition GetResearchDefinition(string id)
        {
            int index = FindTechnology(id);
            if (index < 0) throw new ArgumentException("Unknown technology ID.", nameof(id));
            return ResearchQuote(index);
        }
        ResearchDefinition ResearchQuote(int index)
        {
            var definition = m_ResearchCatalog[index];
            if (!m_CampaignPricing || (Research.UnlockMask & (1UL << index)) != 0) return definition;
            int percent = 100 + 10 * math.min(6, math.countbits(Research.UnlockMask) / 5);
            if (RegionalChoice(4) == 1) percent = (percent * 90 + 99) / 100;
            definition.Wood = ConquestResearchCost(definition.Wood, percent);
            definition.Gold = ConquestResearchCost(definition.Gold, percent);
            definition.Meat = ConquestResearchCost(definition.Meat, percent);
            return definition;
        }
        public bool IsTechnologyUnlocked(string id)
        {
            int index = FindTechnology(id);
            return index >= 0 && (Research.UnlockMask & (1UL << index)) != 0;
        }
        public int TechnologyCount => m_ResearchCatalog?.Length ?? 0;
        public string GetTechnologyId(int index) => index >= 0 && index < TechnologyCount ? m_ResearchCatalog[index].Id : null;
        // A guided match can reach the lesson with a root already researched or in progress.
        public void GrantTutorialRoots()
        {
            RequireSnapshotMutable();
            Dependency.Complete();
            if (!m_ResearchConfigured || IsMatchOver) return;
            var state = Research;
            var stats = Statistics;
            for (int i = 0; i < m_ResearchCatalog.Length; i++)
            {
                var d = m_ResearchCatalog[i];
                if (d.Id is not (EconomyToolsId or "military_archery" or "expansion_tower")
                    || !string.IsNullOrEmpty(d.Prerequisite) || d.Combined || (state.UnlockMask & (1UL << i)) != 0) continue;
                if (state.Active != 0 && state.Technology == i)
                {
                    state.Active = 0;
                    state.Elapsed = 0;
                    state.TownHall = Entity.Null;
                }
                state.UnlockMask |= 1UL << i;
                if (d.Id == EconomyToolsId) state.Unlocked = 1;
                stats.ResearchCompleted++;
            }
            EntityManager.SetComponentData(WalletEntity, state);
            EntityManager.SetComponentData(WalletEntity, stats);
        }

        public ResearchResult StartResearch(string id, Entity townHall)
        { RequireSnapshotMutable();
            Dependency.Complete();
            if (IsMatchOver || !IsConfigured || !m_ResearchConfigured || World.GetOrCreateSystemManaged<SwarmSimulationSystem>().Paused)
                return ResearchResult.Unavailable;
            int technology = FindTechnology(id);
            if (technology < 0) return ResearchResult.InvalidTechnology;
            if (!CanResearch(townHall)) return ResearchResult.InvalidTownHall;
            var state = Research;
            if (state.Active != 0) return ResearchResult.Busy;
            if (IsTechnologyUnlocked(id)) return ResearchResult.AlreadyUnlocked;
            var wallet = Wallet; var cost = ResearchQuote(technology);
            if (!string.IsNullOrEmpty(cost.Prerequisite) && !IsTechnologyUnlocked(cost.Prerequisite)) return ResearchResult.MissingPrerequisite;
            if (cost.Combined && (!IsTechnologyUnlocked(cost.SecondPrerequisite) || HasCombinedTechnology())) return ResearchResult.MissingPrerequisite;
            if (wallet.Wood < cost.Wood || wallet.Gold < cost.Gold || wallet.Meat < cost.Meat)
                return ResearchResult.InsufficientResources;
            wallet.Wood -= cost.Wood; wallet.Gold -= cost.Gold; wallet.Meat -= cost.Meat;
            EntityManager.SetComponentData(WalletEntity, wallet);
            RecordWalletAdjustment(-cost.Wood, -cost.Gold, -cost.Meat);
            state.TownHall = townHall; state.Active = 1; state.Elapsed = 0; state.Technology = technology;
            EntityManager.SetComponentData(WalletEntity, state);
            return ResearchResult.Started;
        }
        bool HasCombinedTechnology() => (Research.UnlockMask & m_CombinedResearchMask) != 0;
        bool CanResearch(Entity hall)
        {
            return EntityManager.Exists(hall) && EntityManager.HasComponent<GameplayDepot>(hall)
                && EntityManager.GetComponentData<GameplayDepot>(hall).TownHall != 0
                && EntityManager.HasComponent<CombatBody>(hall)
                && EntityManager.GetComponentData<CombatBody>(hall).Faction == 0
                && EntityManager.GetComponentData<CombatBody>(hall).Health > 0
                && EntityManager.HasComponent<GameplayConstruction>(hall)
                && EntityManager.GetComponentData<GameplayConstruction>(hall).Active == 0;
        }
        void TickResearch(float deltaTime)
        {
            var state = Research;
            if (state.Active == 0) return;
            if (!CanResearch(state.TownHall)) { state.Active = 0; state.Elapsed = 0; state.TownHall = Entity.Null; }
            else
            {
                float duration = m_ResearchCatalog[state.Technology].Duration;
                state.Elapsed = math.min(duration, state.Elapsed + deltaTime * ResearchSpeed);
                if (state.Elapsed >= duration)
                {
                    state.Active = 0; state.UnlockMask |= 1UL << state.Technology;
                    var stats = Statistics; stats.ResearchCompleted++; EntityManager.SetComponentData(WalletEntity, stats);
                    m_Events.Enqueue(new GameplayEvent { Kind = GameplayEventKind.ResearchComplete, Entity = state.TownHall,
                        RequestId = state.Technology, Position = EntityManager.GetComponentData<CombatBody>(state.TownHall).Position });
                    if (m_ResearchCatalog[state.Technology].Id == EconomyToolsId) state.Unlocked = 1;
                    state.TownHall = Entity.Null;
                }
            }
            EntityManager.SetComponentData(WalletEntity, state);
        }
        public bool TryReadDepot(Entity entity, out GameplayDepot depot)
        {
            depot = default;
            if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<GameplayDepot>(entity)) return false;
            depot = EntityManager.GetComponentData<GameplayDepot>(entity);
            return depot.TownHall == 0 && depot.ResourceMask != 0 && UsableBuilding(entity);
        }

        bool UsableBuilding(Entity entity) =>
            EntityManager.GetComponentData<GameplayConstruction>(entity).Active == 0 &&
            EntityManager.GetComponentData<CombatBody>(entity).Health > 0 &&
            EntityManager.GetComponentData<CombatBody>(entity).Faction == 0;

        public bool IssueArrows(Entity depotEntity)
        {
            if (SnapshotFenced || IsMatchOver || m_Combat == null || m_Combat.Paused || !IsTechnologyUnlocked("combo_ammo")
                || !TryReadDepot(depotEntity, out var depot) || depot.Crates == 0) return false;
            using var buildings = m_Buildings.ToEntityArray(Allocator.Temp);
            Entity best = Entity.Null;
            float bestDistance = float.MaxValue;
            var origin = EntityManager.GetComponentData<CombatBody>(depotEntity).Position;
            foreach (var entity in buildings)
            {
                var actor = EntityManager.GetComponentData<GameplayActor>(entity);
                if (actor.Kind != GameplayKind.Tower || actor.AmmoShots != 0 || !UsableBuilding(entity)) continue;
                float d = math.distancesq(origin, EntityManager.GetComponentData<CombatBody>(entity).Position);
                if (d <= 36 && d < bestDistance) { best = entity; bestDistance = d; }
            }
            if (best == Entity.Null) return false;
            var tower = EntityManager.GetComponentData<GameplayActor>(best);
            tower.AmmoShots = 3; depot.Crates--;
            var stats = Statistics; stats.IssuedCrates++; EntityManager.SetComponentData(WalletEntity, stats);
            EntityManager.SetComponentData(best, tower);
            EntityManager.SetComponentData(depotEntity, depot);
            return true;
        }

        void ServiceDepots(NativeArray<Entity> depots, NativeArray<Entity> actors)
        {
            if (ResearchPhase == 2) return;
            foreach (var entity in depots)
            {
                if (!TryReadDepot(entity, out var depot)) continue;
                bool dawn = ResearchPhase == 0;
                if (dawn ? depot.LastRepairDay == ResearchDay : depot.LastMealDay == ResearchDay) continue;
                if (dawn) depot.LastRepairDay = ResearchDay; else depot.LastMealDay = ResearchDay;
                int stock = dawn ? depot.Crates : depot.SupplyDay == ResearchDay ? depot.Rations : 0;
                var origin = EntityManager.GetComponentData<CombatBody>(entity).Position;
                while (stock > 0)
                {
                    Entity best = Entity.Null;
                    float bestDistance = float.MaxValue;
                    foreach (var ally in actors)
                    {
                        var actor = EntityManager.GetComponentData<GameplayActor>(ally);
                        bool building = actor.Kind is GameplayKind.Tower or GameplayKind.Building or GameplayKind.TownHall;
                        if (dawn ? !building || !UsableBuilding(ally) : actor.Kind != GameplayKind.Soldier) continue;
                        var body = EntityManager.GetComponentData<CombatBody>(ally);
                        if (body.Faction != 0 || body.Health <= 0 || body.Health >= actor.MaxHealth) continue;
                        float d = math.distancesq(origin, body.Position);
                        if (d <= 36 && d < bestDistance) { best = ally; bestDistance = d; }
                    }
                    if (best == Entity.Null) break;
                    var target = EntityManager.GetComponentData<CombatBody>(best);
                    int max = EntityManager.GetComponentData<GameplayActor>(best).MaxHealth;
                    target.Health = math.min(max, target.Health + math.ceil(max * (dawn ? .1f : .2f)));
                    EntityManager.SetComponentData(best, target);
                    stock--;
                    if (dawn) depot.Crates--; else { depot.Rations--; depot.RationsUsed++; }
                }
                EntityManager.SetComponentData(entity, depot);
            }
        }

        public static int EffectiveGatherAmount(int amount, float multiplier)
            => amount <= 0 ? 0 : math.max(1, (int)math.floor(amount * multiplier + 0.5f));
    }
}
