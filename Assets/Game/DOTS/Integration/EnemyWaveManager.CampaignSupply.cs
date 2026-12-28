using System;
using RTS.DOTS;
using RTS.SaveLoad;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public partial class EnemyWaveManager
{
    struct RivalSupplyBudget
    {
        public float Stock, Reserve;
    }

    void InitializeSupplies(RivalSupplySaveData[] saved)
    {
        if (saved is { Length: > 0 })
        {
            foreach (var entry in saved)
            {
                var camp = m_Camps[entry.RivalId - 1];
                camp.Budget = new RivalSupplyBudget { Stock = entry.Stock, Reserve = entry.Reserve };
            }
            return;
        }

        foreach (var camp in m_Camps)
        {
            camp.Budget = new RivalSupplyBudget { Stock = camp.Rival.InitialSupply, Reserve = camp.Rival.RegionalReserve };
            if (IsLost(camp.Core)) continue;
            var settings = EnemySpawnSettings.Default;
            settings.Radius = .5f;
            settings.Health = camp.Rival.SupplyHealth;
            settings.Damage = 0;
            settings.Speed = 0;
            if (!Swarm.TryResolveSpawnPosition(camp.Home + CampLayout.Station(2), settings.Radius, out float2 position))
                throw new InvalidOperationException($"Cannot place {camp.Rival.RegionalSupply}.");
            camp.Supply = Spawn(camp, settings, position, OutpostOrder.Supply);
            if (camp.Supply == Entity.Null) throw new InvalidOperationException($"Cannot spawn {camp.Rival.RegionalSupply}.");
        }
    }

    void AccrueSupply(Camp camp, float deltaTime)
    {
        if (IsLost(camp.Supply)) return;
        float delivered = Mathf.Min(camp.Rival.SupplyPerSecond * deltaTime,
            Mathf.Min(camp.Budget.Reserve, Mathf.Max(0, camp.Rival.SupplyCapacity - camp.Budget.Stock)));
        camp.Budget.Stock += delivered;
        camp.Budget.Reserve -= delivered;
    }

    internal string SupplyTargetName(Entity entity)
    {
        if (!Campaign || m_Camps == null) return null;
        foreach (var camp in m_Camps)
            if (camp.Supply == entity) return camp.Rival.RegionalSupply;
        return null;
    }

    RivalSupplySaveData[] CaptureSupplies()
    {
        if (!Campaign || m_Camps == null) return Array.Empty<RivalSupplySaveData>();
        var supply = new RivalSupplySaveData[m_Camps.Length];
        for (int i = 0; i < supply.Length; i++)
        {
            var camp = m_Camps[i];
            supply[i] = new RivalSupplySaveData { RivalId = camp.Id, Stock = camp.Budget.Stock, Reserve = camp.Budget.Reserve };
        }
        return supply;
    }
}
