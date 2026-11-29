using UnityEngine;

public class TownHall : ProductionBuilding
{
    [SerializeField] private GameObject m_VillagerPrefab;

    public override bool TryGetTrainingDefinition(ActionSO action, out GameObject prefab, out string message)
    {
        prefab = m_VillagerPrefab;
        message = "Villager spawned";
        return action is SpawnVillagerActionSO && prefab != null;
    }

    public bool EnqueueVillagerSpawn(SpawnVillagerActionSO action)
    {
        if (action == null)
        {
            return false;
        }

        return TryGetTrainingDefinition(action, out var prefab, out var message) && EnqueueProduction(action, prefab, action.TrainDuration, message);
    }
}
