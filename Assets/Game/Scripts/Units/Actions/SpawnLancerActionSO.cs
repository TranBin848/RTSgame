using UnityEngine;

[CreateAssetMenu(fileName = "SpawnLancerAction", menuName = "Game/Actions/SpawnLancer")]
public sealed class SpawnLancerActionSO : BarrackTrainingActionSO
{
    internal override string UnitName => "Lancer";
}
