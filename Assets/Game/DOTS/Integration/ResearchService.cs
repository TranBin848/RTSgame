using System;
using RTS.DOTS;

public interface IResearchService
{
    PlayerResearch State { get; }
    ConquestResearchProgress ConquestProgress { get; }
    float Duration { get; }
    float Speed { get; }
    ResearchDefinition Definition { get; }
    ResearchDefinition GetDefinition(string id);
    bool HasTechnology(string id);
    bool IsUnlocked(string id);
    bool TryReadDepot(Unit unit, out GameplayDepot depot);
    bool IssueArrows(Unit unit);
    string ActiveTechnology { get; }
    ResearchResult Start(string technologyId, TownHall townHall);
}

public sealed class ResearchService : IResearchService
{
    readonly SwarmGameBridge m_Bridge;
    public ResearchService(SwarmGameBridge bridge)
    {
        if (bridge == null || !bridge.IsInitialized) throw new ArgumentException("Research requires an initialized gameplay bridge.", nameof(bridge));
        m_Bridge = bridge;
    }
    public PlayerResearch State => m_Bridge.Gameplay.Research;
    public ConquestResearchProgress ConquestProgress => m_Bridge.Gameplay.ConquestResearch;
    public float Duration => m_Bridge.Gameplay.ResearchDuration;
    public float Speed => m_Bridge.Gameplay.ResearchSpeed;
    public ResearchDefinition Definition => m_Bridge.Gameplay.ResearchSettings;
    public ResearchDefinition GetDefinition(string id) => m_Bridge.Gameplay.GetResearchDefinition(id);
    public bool HasTechnology(string id) => m_Bridge.Gameplay.HasTechnology(id);
    public bool IsUnlocked(string id) => m_Bridge.Gameplay.IsTechnologyUnlocked(id);
    public bool TryReadDepot(Unit unit, out GameplayDepot depot)
    {
        depot = default;
        return unit != null && unit.IsDotsControlled && m_Bridge.Gameplay.TryReadDepot(unit.DotsEntity, out depot);
    }
    public bool IssueArrows(Unit unit) => unit != null && unit.IsDotsControlled && !ProceduralMapRuntime.IsCompositionBlocked
        && m_Bridge.Gameplay.IssueArrows(unit.DotsEntity);
    public string ActiveTechnology => m_Bridge.Gameplay.ActiveResearchId;
    public ResearchResult Start(string technologyId, TownHall townHall)
    {
        if (ProceduralMapRuntime.IsCompositionBlocked || !m_Bridge.IsSceneBound) return ResearchResult.Unavailable;
        if (townHall == null || !townHall.IsDotsControlled) return ResearchResult.InvalidTownHall;
        var result = m_Bridge.Gameplay.StartResearch(technologyId, townHall.DotsEntity);
        CrownAudio.Play(result == ResearchResult.Started ? "Quill" : "Deny");
        return result;
    }
}
