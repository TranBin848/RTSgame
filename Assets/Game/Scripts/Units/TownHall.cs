using UnityEngine;

public class TownHall : ProductionBuilding
{
    [SerializeField] private GameObject m_VillagerPrefab;
    [SerializeField] private Projectile m_DefenseArrow;
    public Projectile DotsProjectilePrefab => m_DefenseArrow;
    [SerializeField, Min(.01f)] float m_SpawnPunchDuration = .36f;
    [SerializeField, Range(0, .2f)] float m_SpawnPunchScale = .055f;
    [SerializeField, Range(0, 5)] float m_SpawnTiltDegrees = 1.4f;
    float m_SpawnPunchTime = float.PositiveInfinity;
    MaterialPropertyBlock m_SpawnProperties;

    protected override void OnUnitSpawned() => m_SpawnPunchTime = 0;
    protected override bool UsesDoorExit => true;

    void LateUpdate()
    {
        if (m_SpawnPunchTime >= m_SpawnPunchDuration) return;
        m_SpawnPunchTime = CurrentState == UnitState.Dead ? m_SpawnPunchDuration
            : Mathf.Min(m_SpawnPunchDuration, m_SpawnPunchTime + Mathf.Min(Time.deltaTime, .05f));
        float t = m_SpawnPunchTime / m_SpawnPunchDuration;
        SetSpawnPunch(1 + Mathf.Sin(t * Mathf.PI) * (1 - t) * m_SpawnPunchScale,
            Mathf.Sin(t * Mathf.PI * 2) * (1 - t) * m_SpawnTiltDegrees * Mathf.Deg2Rad);
    }

    void SetSpawnPunch(float scale, float tilt)
    {
        if (SpriteRenderer == null) return;
        m_SpawnProperties ??= new MaterialPropertyBlock();
        SpriteRenderer.GetPropertyBlock(m_SpawnProperties);
        m_SpawnProperties.SetFloat("_ProductionScale", scale);
        m_SpawnProperties.SetFloat("_ProductionTilt", tilt);
        m_SpawnProperties.SetFloat("_ProductionPivotY", SpriteRenderer.sprite != null ? SpriteRenderer.sprite.bounds.min.y : 0);
        SpriteRenderer.SetPropertyBlock(m_SpawnProperties);
    }

    void OnDisable()
    {
        m_SpawnPunchTime = float.PositiveInfinity;
        SetSpawnPunch(1, 0);
    }

    public override bool TryGetTrainingDefinition(ActionSO action, out GameObject prefab, out string message)
    {
        prefab = m_VillagerPrefab;
        message = "Villager spawned";
        return action is SpawnVillagerActionSO && prefab != null;
    }

    public bool EnqueueVillagerSpawn(SpawnVillagerActionSO action)
    {
        if (action == null)
        {
            return false;
        }

        return TryGetTrainingDefinition(action, out var prefab, out var message) && EnqueueProduction(action, prefab, action.TrainDuration, message);
    }
}
