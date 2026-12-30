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
    const float HitDuration = .24f;
    float m_HitTime = HitDuration;
    MaterialPropertyBlock m_SpawnProperties;
    float m_EntryTime = float.PositiveInfinity;

    float m_DepositTime = 1;
    internal void PlayDeposit() => m_DepositTime = 0;

    internal void PlayShelterEntry() => m_EntryTime = 0;

    protected override void OnUnitSpawned() => m_SpawnPunchTime = 0;
    protected override bool UsesDoorExit => true;

    protected override void OnDamageReceived(int damage)
    {
        base.OnDamageReceived(damage);
        m_HitTime = 0;
    }

    void LateUpdate()
    {
        const float entryDuration = .24f;
        if (m_SpawnPunchTime >= m_SpawnPunchDuration && m_HitTime >= HitDuration && m_EntryTime >= entryDuration && m_DepositTime >= 1) return;
        m_DepositTime = Mathf.Min(1, m_DepositTime + Time.deltaTime / .34f);
        float bounce = .065f * Mathf.Sin(m_DepositTime * Mathf.PI * 2) * (1 - m_DepositTime);
        m_EntryTime = Mathf.Min(entryDuration, m_EntryTime + Time.deltaTime);
        float entryScale = Mathf.Sin(m_EntryTime / entryDuration * Mathf.PI) * .025f;
        m_HitTime = CurrentState == UnitState.Dead ? HitDuration : Mathf.Min(HitDuration, m_HitTime + Time.deltaTime);
        float hit = m_HitTime / HitDuration;
        float recoil = Mathf.Sin(hit * Mathf.PI * 4) * (1 - hit) * 2.6f;
        m_SpawnPunchTime = CurrentState == UnitState.Dead ? m_SpawnPunchDuration
            : Mathf.Min(m_SpawnPunchDuration, m_SpawnPunchTime + Mathf.Min(Time.deltaTime, .05f));
        float t = m_SpawnPunchTime / m_SpawnPunchDuration;
        SetSpawnPunch(1 + bounce + entryScale + Mathf.Sin(t * Mathf.PI) * (1 - t) * m_SpawnPunchScale,
            (Mathf.Sin(t * Mathf.PI * 2) * (1 - t) * m_SpawnTiltDegrees + recoil) * Mathf.Deg2Rad);
    }

    void SetSpawnPunch(float scale, float tilt)
    {
        if (SpriteRenderer == null) return;
        m_SpawnProperties ??= new MaterialPropertyBlock();
        SpriteRenderer.GetPropertyBlock(m_SpawnProperties);
        m_SpawnProperties.SetFloat("_ProductionScale", scale);
        m_SpawnProperties.SetFloat("_ProductionTilt", tilt);
        m_SpawnProperties.SetColor("_FlashColor", new Color(1, .13f, .11f));
        m_SpawnProperties.SetFloat("_FlashAmount", .78f * Mathf.Clamp01(1 - m_HitTime / .18f));
        m_SpawnProperties.SetFloat("_ProductionPivotY", SpriteRenderer.sprite != null ? SpriteRenderer.sprite.bounds.min.y : 0);
        SpriteRenderer.SetPropertyBlock(m_SpawnProperties);
    }

    void OnDisable()
    {
        m_SpawnPunchTime = float.PositiveInfinity;
        m_HitTime = HitDuration;
        m_EntryTime = float.PositiveInfinity;
        m_DepositTime = 1;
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
