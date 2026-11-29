using UnityEngine;

public class Barrack : ProductionBuilding
{
    [SerializeField] private GameObject m_WarriorPrefab;

    public override bool TryGetTrainingDefinition(ActionSO action, out GameObject prefab, out string message)
    {
        prefab = m_WarriorPrefab;
        message = "Warrior spawned";
        return action is SpawnWarriorActionSO && prefab != null;
    }

    public bool EnqueueWarriorSpawn(SpawnWarriorActionSO action)
    {
        if (action == null)
        {
            return false;
        }

        return TryGetTrainingDefinition(action, out var prefab, out var message) && EnqueueProduction(action, prefab, action.TrainDuration, message);
    }
}
