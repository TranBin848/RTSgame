using System;
using System.Collections.Generic;
using System.Linq;
using RTS.SaveLoad;
using UnityEngine;

public partial class EnemyWaveManager
{
    enum CampaignEvent { DeclaredWar = 1, TributeOffered, TributePaid, TributeRefused, Conquered, LastStand }
    readonly List<RivalJournalSaveData> m_CampaignJournal = new();
    bool m_LastRivalAnnounced;

    internal int PendingRegionalReward
    {
        get
        {
            if (!Campaign || m_Camps == null) return 0;
            foreach (var camp in m_Camps)
                if (IsLost(camp.Core) && m_Bridge.Gameplay.RegionalChoice(camp.Id) == 0) return camp.Id;
            return 0;
        }
    }

    internal Sprite RegionalPortrait(int id) => Preview.GetRival(id).Leader.UnitIcon;

    internal void ChooseRegionalReward(int id, bool second)
    {
        if (RivalMatchActive && !TributePending && id > 0 && id == PendingRegionalReward)
            m_Bridge.Gameplay.ChooseRegionalReward(id, second ? 2 : 1);
    }

    void RecordCampaignEvent(int rival, CampaignEvent kind)
    {
        if (!Campaign) return;
        m_CampaignJournal.Add(new RivalJournalSaveData
        {
            RivalId = rival, Kind = (int)kind, Day = GetCurrentDay(), Time = ScoutingTime
        });
    }

    void AnnounceLastRival()
    {
        if (m_LastRivalAnnounced) return;
        m_LastRivalAnnounced = true;
        if (m_CampaignJournal.Any(entry => entry.Kind == (int)CampaignEvent.LastStand)) return;
        var camp = m_Camps.First(c => c.WasAlive);
        RecordCampaignEvent(camp.Id, CampaignEvent.LastStand);
        SetRivalNotice(camp, "The other banners have fallen. Mine will fly until the end.");
    }

    internal string CampaignResult()
    {
        if (!Campaign) return "";
        var conquered = m_CampaignJournal.Where(entry => entry.Kind == (int)CampaignEvent.Conquered)
            .Select(entry => $"{Preview.GetRival(entry.RivalId).Name} (D{entry.Day})").ToArray();
        var time = TimeSpan.FromSeconds(ScoutingTime);
        string order = conquered.Length == 0 ? "" : "\n" + string.Join("  →  ", conquered);
        return $"Seed {m_Generator.GeneratedMap.Seed}  ·  {time:h\\:mm\\:ss}  ·  Standard  ·  Four Rivals{order}";
    }
}
