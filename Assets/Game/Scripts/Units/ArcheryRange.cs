using UnityEngine;

public class ArcheryRange : ProductionBuilding
{
    [SerializeField] private GameObject m_ArcherPrefab;

    public override bool TryGetTrainingDefinition(ActionSO action, out GameObject prefab, out string message)
    {
        prefab = m_ArcherPrefab;
        message = "Archer spawned";
        return action is SpawnArcherActionSO && prefab != null;
    }

    public bool EnqueueArcherSpawn(SpawnArcherActionSO action)
    {
        if (action == null)
        {
            return false;
        }

        return TryGetTrainingDefinition(action, out var prefab, out var message) && EnqueueProduction(action, prefab, action.TrainDuration, message);
    }
}
