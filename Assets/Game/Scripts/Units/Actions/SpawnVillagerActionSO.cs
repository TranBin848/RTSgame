using UnityEngine;

[CreateAssetMenu(fileName = "SpawnVillagerAction", menuName = "Game/Actions/SpawnVillager")]
public class SpawnVillagerActionSO : ActionSO, IResourceCostAction, IProductionAction
{
    [SerializeField] private int m_MeatCost = 0;
    [SerializeField] private float m_TrainDuration = 8f;

    public int GoldCost => 0;
    public int WoodCost => 0;
    public int MeatCost => m_MeatCost;
    public float TrainDuration => m_TrainDuration;

    public override void Excute(GameManager manager)
    {
        if (manager == null)
        {
            Debug.LogWarning("GameManager is null when executing spawn villager action.");
            return;
        }

        ExecuteAt(manager, manager.ActiveUnit);
    }

    public void ExecuteAt(GameManager manager, Unit active)
    {
        if (active == null)
        {
            manager.ShowTextPopup("No active town hall selected.", Color.red, Vector3.zero);
            return;
        }

        if (active is TownHall townHall)
        {
            if (!townHall.IsProductionOwner(manager)) return;
            if (manager.Meat < m_MeatCost)
            {
                manager.ShowTextPopup("Not enough resources", Color.red, townHall.transform.position);
                return;
            }

            if (!townHall.EnqueueVillagerSpawn(this)) return;
            manager.AddResources(0, 0, -m_MeatCost);
            manager.ShowTextPopup("Villager queued", Color.green, townHall.transform.position, .65f);
        }
        else
        {
            manager.ShowTextPopup("Select a Town Hall to spawn villagers.", Color.yellow, active.transform.position);
        }
    }
}
