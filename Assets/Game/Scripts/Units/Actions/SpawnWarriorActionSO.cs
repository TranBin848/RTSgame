using UnityEngine;

[CreateAssetMenu(fileName = "SpawnWarriorAction", menuName = "Game/Actions/SpawnWarrior")]
public class SpawnWarriorActionSO : BarrackTrainingActionSO
{
    internal override string UnitName => "Warrior";
}
