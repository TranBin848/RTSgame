using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class FourRivalsPreview : MonoBehaviour
{
    [Serializable]
    internal sealed class Rival
    {
        public string Name;
        [Header("Camp buildings")]
        public Sprite Keep, LeftWing, RightWing, SupplyBuilding;
        [Header("Garrison")]
        [Min(1)] public int CoreHealth;
        [Min(0)] public int Guards;
        [Min(1)] public int BaseRaid;
        [Min(0)] public int TroopHealthBonusPercent;
        [Min(0)] public int TroopDamageBonusPercent;
        [Range(.1f, 12f)] public float RecruitmentSeconds;
        public EnemyUnit Leader;
        public EnemyUnit[] Roster;
        [Tooltip("Optional roster unit that can leave camp to observe the player base.")]
        public EnemyUnit Scout;
        public bool OpportunityRaids;
        [Range(0.1f, 1f)] public float RaidThreshold = .6f;
        [Range(0.4f, 0.95f)] public float HomeReserve = .4f;
        [Min(1)] public int EntryDay;
        [Min(0)] public int OpeningRaid;
        [Min(0)] public int TributeGold;
        [TextArea] public string Declaration;
        [TextArea] public string ArrivalGreeting;
        public AudioClip GreetingVoice, WarVoice;
        [Range(.8f, 1.6f)] public float ChatterPitch = 1.25f;
        [Header("Campaign supply")]
        public string RegionalSupply;
        [Min(1)] public int SupplyHealth;
        [Min(1)] public int SupplyCapacity;
        [Min(0)] public int InitialSupply;
        [Min(0)] public int RegionalReserve;
        [Min(0f)] public float SupplyPerSecond;
        [Min(1)] public int RecruitCost;
    }

    internal const int RivalCount = 2;
    internal const int CampaignCount = 4;
    internal const int RegionCount = 5;
    const string ResourcePath = "FourRivalsPreview";

    [Tooltip("Ordered by region ID. Element 0 is the Forest and element 1 is the Mine.")]
    [SerializeField] Rival[] m_Rivals;

    internal Rival GetRival(int regionId) => m_Rivals[regionId - 1];

    internal static bool IsPreviewLayout(int regionCount, int outpostCount) =>
        regionCount == RegionCount && outpostCount == RivalCount;

    internal int Count => m_Rivals.Length;

    internal static FourRivalsPreview Load(bool campaign = false)
    {
        var prefab = Resources.Load<GameObject>(campaign ? "FourRivalsCampaign" : ResourcePath);
        var configuration = prefab ? prefab.GetComponent<FourRivalsPreview>() : null;
        int expected = campaign ? CampaignCount : RivalCount;
        if (!configuration || configuration.m_Rivals == null || configuration.m_Rivals.Length != expected)
            throw new InvalidOperationException($"Four Rivals requires an ordered {expected}-rival prefab.");

        foreach (var rival in configuration.m_Rivals)
        {
            if (campaign && rival != null && (!rival.Keep || !rival.LeftWing || !rival.RightWing || !rival.SupplyBuilding))
                throw new InvalidOperationException($"Missing camp building sprites for {rival.Name}.");
            if (rival == null || string.IsNullOrWhiteSpace(rival.Name) || rival.CoreHealth < 1
                || rival.Guards < 0 || rival.BaseRaid < 1 || rival.OpeningRaid < 0
                || rival.TroopHealthBonusPercent < 0 || rival.TroopDamageBonusPercent < 0
                || rival.EntryDay < 1 || rival.TributeGold < 0 || string.IsNullOrWhiteSpace(rival.Declaration)
                || !(rival.RecruitmentSeconds >= .1f && rival.RecruitmentSeconds <= 12f)
                || rival.Roster == null || rival.Roster.Length == 0)
                throw new InvalidOperationException("Invalid rival definition in the Four Rivals preview prefab.");
            foreach (var unit in rival.Roster)
                if (!unit || unit == rival.Leader)
                    throw new InvalidOperationException($"The roster for {rival.Name} needs valid prefabs distinct from the leader.");
            if (rival.Scout && Array.IndexOf(rival.Roster, rival.Scout) < 0)
                throw new InvalidOperationException($"The scout for {rival.Name} must be in its regular roster.");
            if (rival.OpportunityRaids && (!rival.Scout || !(rival.RaidThreshold is >= .1f and <= 1f)
                || !(rival.HomeReserve is >= .4f and <= .95f)))
                throw new InvalidOperationException($"Invalid opportunity raid settings for {rival.Name}.");
            if (campaign && string.IsNullOrWhiteSpace(rival.ArrivalGreeting))
                throw new InvalidOperationException($"Missing arrival greeting for {rival.Name}.");
            if (campaign && (string.IsNullOrWhiteSpace(rival.RegionalSupply) || rival.SupplyHealth <= 0
                || rival.RecruitCost <= 0 || rival.SupplyCapacity < rival.RecruitCost
                || rival.InitialSupply < 0 || rival.InitialSupply > rival.SupplyCapacity || rival.RegionalReserve < 0
                || !(rival.SupplyPerSecond >= 0) || float.IsInfinity(rival.SupplyPerSecond)))
                throw new InvalidOperationException($"Invalid campaign supply settings for {rival.Name}.");
        }

        return configuration;
    }
}
