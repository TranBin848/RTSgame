using UnityEngine;

public abstract class ActionSO : ScriptableObject
{
    public Sprite Icon;
    public string ActionName;
    public string Guid = System.Guid.NewGuid().ToString();
    public abstract void Excute(GameManager gameManager);

}
public interface IProductionAction
{
    void ExecuteAt(GameManager manager, Unit producer);
}
