using UnityEngine;

public abstract class BarrackTrainingActionSO : ActionSO, IResourceCostAction, IProductionAction
{
    [SerializeField] private int m_GoldCost;
    [SerializeField] private int m_WoodCost;
    [SerializeField] private int m_MeatCost;
    [SerializeField] private float m_TrainDuration = 8f;

    public int GoldCost => m_GoldCost;
    public int WoodCost => m_WoodCost;
    public int MeatCost => m_MeatCost;
    public float TrainDuration => m_TrainDuration;
    internal abstract string UnitName { get; }

    public override void Excute(GameManager manager)
    {
        if (manager != null) ExecuteAt(manager, manager.ActiveUnit);
    }

    public void ExecuteAt(GameManager manager, Unit active)
    {
        if (manager == null) return;
        if (active is not Barrack barrack)
        {
            manager.ShowTextPopup("Select a Barrack to train units.", Color.yellow,
                active != null ? active.transform.position : Vector3.zero);
            return;
        }

        if (!barrack.IsProductionOwner(manager) || barrack.isUnderConstruction) return;
        if (manager.Gold < GoldCost || manager.Wood < WoodCost || manager.Meat < MeatCost)
        {
            manager.ShowTextPopup("Not enough resources", Color.red, barrack.transform.position);
            return;
        }

        if (!barrack.EnqueueTraining(this)) return;
        manager.AddResources(-GoldCost, -WoodCost, -MeatCost);
        manager.ShowTextPopup($"{UnitName} queued", Color.green, barrack.transform.position, .65f);
    }
}
