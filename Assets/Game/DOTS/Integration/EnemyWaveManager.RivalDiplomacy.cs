using UnityEngine;

public partial class EnemyWaveManager
{
    const int TributeRivalId = 2;
    const int TributeRivalBit = 1 << (TributeRivalId - 1);
    internal const float ParleyScoutDelay = 25f;
    int m_RivalHostileMask, m_TributeOfferedDay, m_TruceUntilDay;
    float m_RivalNoticeUntil;

    internal string RivalNotice { get; private set; }
    internal Sprite RivalPortrait { get; private set; }
    internal bool HasRivalNotice => Time.time < m_RivalNoticeUntil;
    internal int TributeGold => Preview.GetRival(TributeRivalId).TributeGold;
    internal string TributeNotice => $"{Preview.GetRival(TributeRivalId).Name}\n{TributeDemand(m_Camps[TributeRivalId - 1])}";
    internal Sprite TributePortrait => Preview.GetRival(TributeRivalId).Leader?.UnitIcon;
    internal bool RivalMatchActive => !m_Bridge.Gameplay.IsMatchOver && !SnapshotFenced && !Swarm.Paused && Time.timeScale > 0;
    internal bool TributePending => Preview && !Campaign && m_Camps != null
        && m_TributeOfferedDay == GetCurrentDay() && m_TruceUntilDay == 0
        && (m_RivalHostileMask & TributeRivalBit) == 0
        && m_DayNightCycleManager.CurrentPhase == DayNightPhase.Day
        && !IsLost(m_Camps[TributeRivalId - 1].Core);

    internal bool IsHostile(int rivalId) => !Preview || (m_RivalHostileMask & (1 << (rivalId - 1))) != 0;

    internal int RivalArrivalDay(int id)
    {
        int scheduled = m_Camps[id - 1].Rival.EntryDay;
        if (Campaign && id > 1)
            foreach (var entry in m_CampaignJournal)
                if (entry.RivalId == id - 1 && entry.Kind == (int)CampaignEvent.Conquered)
                    return RTS.DOTS.RivalCombatBalance.ArrivalDay(id, scheduled, entry.Day);
        return scheduled;
    }

    internal int PendingRivalArrival
    {
        get
        {
            if (!Campaign || m_Camps == null) return 0;
            int day = GetCurrentDay();
            foreach (var camp in m_Camps)
                if (day >= RivalArrivalDay(camp.Id) && !IsHostile(camp.Id) && !IsLost(camp.Core)
                    && (camp.Id != TributeRivalId || day >= m_TruceUntilDay))
                    return camp.Id;
            return 0;
        }
    }

    internal (Vector2 Center, FourRivalsPreview.Rival Rival, SpriteRenderer Gate, SpriteRenderer[] Stations) RivalArrival(int id)
    {
        var camp = m_Camps[id - 1];
        return ((Vector2)camp.Home, camp.Rival, camp.Tower, camp.Stations);
    }

    internal bool ResolveRivalArrival(int id, bool offerPeace)
    {
        if (id <= 0 || id != PendingRivalArrival || SnapshotFenced || m_Bridge.Gameplay.IsMatchOver) return false;
        var camp = m_Camps[id - 1];
        if (id == TributeRivalId) m_TruceUntilDay = 0;
        if (offerPeace)
        {
            camp.Scouting.RivalId = id;
            camp.Scouting.NextSampleAt = ScoutingTime + ParleyScoutDelay;
        }
        DeclareWar(camp, null);
        SendOpeningRaid(camp);
        return true;
    }

    void SendOpeningRaid(Camp camp)
    {
        if (camp.Rival.OpeningRaid <= 0) return;
        bool launched = false;
        camp.Troops.RemoveAll(IsLost);
        int remaining = Mathf.Min(camp.Rival.OpeningRaid, camp.Troops.Count - camp.GuardCount);
        foreach (var entity in camp.Troops)
        {
            if (remaining <= 0) break;
            var agent = Entities.GetComponentData<RTS.DOTS.SwarmAgent>(entity);
            if (agent.Order != RTS.DOTS.OutpostOrder.Guard
                || camp.Rival.Leader && agent.VisualId == camp.Rival.Leader.DotsVisualId)
                continue;
            // The introduction pauses simulation. Path data may rebuild on the first tick back in play.
            SetExpeditionOrder(entity, RTS.DOTS.OutpostOrder.Raid);
            launched = true;
            remaining--;
        }
        if (launched) CrownAudio.Play("RaidHorn", .46f * GameFlowMenu.AlertVolume, .8f);
    }

    internal string NeutralRivalName(Unity.Entities.Entity target)
    {
        if (!Preview || m_Camps == null || !Entities.HasComponent<RTS.DOTS.SwarmAgent>(target)) return null;
        int id = Entities.GetComponentData<RTS.DOTS.SwarmAgent>(target).OutpostId;
        return id > 0 && id <= m_Camps.Length && !IsHostile(id) ? m_Camps[id - 1].Rival.Name : null;
    }

    internal int NeutralRivalEntryDay(Unity.Entities.Entity target)
    {
        if (!Campaign || NeutralRivalName(target) == null) return 0;
        return RivalArrivalDay(Entities.GetComponentData<RTS.DOTS.SwarmAgent>(target).OutpostId);
    }

    internal bool ResolveTribute(bool pay)
    {
        if (!RivalMatchActive) return false;
        UpdateRivalDiplomacy(m_DayNightCycleManager.CurrentPhase);
        if (!TributePending || pay && m_GameManager.Gold < TributeGold) return false;
        var camp = m_Camps[TributeRivalId - 1];
        if (pay)
        {
            m_GameManager.AddResources(-TributeGold, 0, 0);
            m_TruceUntilDay = GetCurrentDay() + 1;
            RecordCampaignEvent(camp.Id, CampaignEvent.TributePaid);
            SetRivalNotice(camp, "Tribute accepted. The truce lasts until dawn.");
        }
        else
        {
            RecordCampaignEvent(camp.Id, CampaignEvent.TributeRefused);
            DeclareWar(camp, "Tribute refused.");
        }
        return true;
    }

    void UpdateRivalDiplomacy(DayNightPhase phase)
    {
        int provoked = Swarm.ConsumeOutpostProvocations();
        int day = GetCurrentDay();
        foreach (var camp in m_Camps)
        {
            if (IsHostile(camp.Id) || IsLost(camp.Core)) continue;
            bool tributeRival = camp.Id == TributeRivalId;
            if ((provoked & (1 << (camp.Id - 1))) != 0)
            {
                if (tributeRival) m_TruceUntilDay = 0;
                DeclareWar(camp, "Your attack has started a war.");
                continue;
            }
            if (Campaign || day < camp.Rival.EntryDay) continue;
            if (!tributeRival || camp.Rival.TributeGold == 0)
            {
                DeclareWar(camp, camp.Rival.Declaration);
                continue;
            }
            if (m_TruceUntilDay != 0)
            {
                if (day >= m_TruceUntilDay)
                {
                    m_TruceUntilDay = 0;
                    DeclareWar(camp, "The truce has ended.");
                }
                continue;
            }
            if (m_TributeOfferedDay == 0 && phase == DayNightPhase.Day)
            {
                m_TributeOfferedDay = day;
                RecordCampaignEvent(camp.Id, CampaignEvent.TributeOffered);
                SetRivalNotice(camp, TributeDemand(camp));
            }
            else if (phase != DayNightPhase.Day || m_TributeOfferedDay < day)
                DeclareWar(camp, "The deadline for tribute has passed.");
        }
        SyncRivalHostility();
    }

    void DeclareWar(Camp camp, string message)
    {
        m_RivalHostileMask |= 1 << (camp.Id - 1);
        RecordCampaignEvent(camp.Id, CampaignEvent.DeclaredWar);
        SyncRivalHostility();
        if (message != null) SetRivalNotice(camp, message);
    }

    string TributeDemand(Camp camp)
    {
        return camp.Rival.Declaration;
    }

    void SyncRivalHostility() => Swarm.PassiveOutpostMask = ((1 << m_Camps.Length) - 1) & ~m_RivalHostileMask;

    void SetRivalNotice(Camp camp, string message)
    {
        RivalNotice = $"{camp.Rival.Name}\n{message}";
        RivalPortrait = camp.Rival.Leader ? camp.Rival.Leader.UnitIcon : null;
        m_RivalNoticeUntil = Time.time + 8f;
    }
}
