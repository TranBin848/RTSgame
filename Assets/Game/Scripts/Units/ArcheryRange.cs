using UnityEngine;

public class ArcheryRange : ProductionBuilding
{
    [SerializeField] private GameObject m_ArcherPrefab;
    [SerializeField] private GameObject m_MonkPrefab;

    public override bool TryGetTrainingDefinition(ActionSO action, out GameObject prefab, out string message)
    {
        prefab = action switch
        {
            SpawnArcherActionSO => m_ArcherPrefab,
            SpawnMonkActionSO => m_MonkPrefab,
            _ => null
        };
        message = action is ArcheryTrainingActionSO training ? $"{training.UnitName} spawned" : null;
        return prefab != null;
    }

    public bool EnqueueArcherSpawn(SpawnArcherActionSO action) => EnqueueTraining(action);

    internal bool EnqueueTraining(ArcheryTrainingActionSO action)
    {
        return !isUnderConstruction && TryGetTrainingDefinition(action, out var prefab, out var message)
            && EnqueueProduction(action, prefab, action.TrainDuration, message);
    }
}
