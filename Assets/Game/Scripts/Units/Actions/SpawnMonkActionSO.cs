using UnityEngine;

[CreateAssetMenu(fileName = "SpawnMonkAction", menuName = "Game/Actions/SpawnMonk")]
public sealed class SpawnMonkActionSO : ArcheryTrainingActionSO
{
    internal override string UnitName => "Monk";
}
