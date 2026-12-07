using UnityEngine;

public class Barrack : ProductionBuilding
{
    [SerializeField] private GameObject m_WarriorPrefab;
    [SerializeField] private GameObject m_LancerPrefab;

    public override bool TryGetTrainingDefinition(ActionSO action, out GameObject prefab, out string message)
    {
        prefab = action switch
        {
            SpawnWarriorActionSO => m_WarriorPrefab,
            SpawnLancerActionSO => m_LancerPrefab,
            _ => null
        };
        message = action is BarrackTrainingActionSO training ? $"{training.UnitName} spawned" : null;
        return prefab != null;
    }

    public bool EnqueueWarriorSpawn(SpawnWarriorActionSO action) => EnqueueTraining(action);

    internal bool EnqueueTraining(BarrackTrainingActionSO action)
    {
        return !isUnderConstruction && TryGetTrainingDefinition(action, out var prefab, out var message)
            && EnqueueProduction(action, prefab, action.TrainDuration, message);
    }
}
