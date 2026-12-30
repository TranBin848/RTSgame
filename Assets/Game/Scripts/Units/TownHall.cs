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
    Transform m_HealthBar;
    SpriteRenderer m_HealthFill, m_HealthShine;
    Sprite m_BarSprite;
    int m_ShownHealth = -1;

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
        UpdateHealthBar();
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

    void UpdateHealthBar()
    {
        if (!IsPlayer || MaxHealth <= 0 || SpriteRenderer == null) return;
        bool visible = CurrentHealth > 0 && CurrentState != UnitState.Dead && SpriteRenderer.enabled;
        if (!visible)
        {
            if (m_HealthBar != null) m_HealthBar.gameObject.SetActive(false);
            return;
        }
        if (m_HealthBar == null)
        {
            var root = new GameObject("Town Hall Health");
            m_HealthBar = root.transform;
            m_HealthBar.SetParent(transform, false);
            m_BarSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1);
            AddBarPart("Shadow", new Color32(11, 19, 26, 255), new Vector2(2.28f, .22f), new Vector2(0, -.032f), 40);
            AddBarPart("Frame", new Color32(169, 131, 68, 255), new Vector2(2.24f, .19f), Vector2.zero, 41);
            AddBarPart("Track", new Color32(37, 26, 31, 255), new Vector2(2.12f, .115f), Vector2.zero, 42);
            m_HealthFill = AddBarPart("Health", Color.white, new Vector2(2.12f, .115f), Vector2.zero, 43);
            m_HealthShine = AddBarPart("Highlight", new Color32(255, 233, 169, 136), new Vector2(2.12f, .022f), new Vector2(0, .033f), 44);
            foreach (float side in new[] { -1f, 1f })
            {
                var cap = AddBarPart("Cap", new Color32(220, 178, 97, 255), new Vector2(.14f, .14f), new Vector2(side * 1.12f, 0), 45);
                cap.transform.localRotation = Quaternion.Euler(0, 0, 45);
            }
        }
        m_HealthBar.gameObject.SetActive(true);
        m_HealthBar.position = new Vector3(transform.position.x, SpriteRenderer.bounds.max.y + .16f, transform.position.z);
        if (m_ShownHealth == CurrentHealth) return;
        m_ShownHealth = CurrentHealth;
        float fraction = Mathf.Clamp01((float)CurrentHealth / MaxHealth);
        m_HealthFill.color = Color.Lerp(new Color32(186, 51, 47, 255), new Color32(116, 185, 80, 255), Mathf.Clamp01((fraction - .22f) / .56f));
        SetFill(m_HealthFill, fraction, 0);
        SetFill(m_HealthShine, fraction, .033f);
    }

    SpriteRenderer AddBarPart(string part, Color color, Vector2 scale, Vector2 offset, int order)
    {
        var view = new GameObject(part).AddComponent<SpriteRenderer>();
        view.transform.SetParent(m_HealthBar, false);
        view.transform.localPosition = offset;
        view.transform.localScale = new Vector3(scale.x, scale.y, 1);
        view.sprite = m_BarSprite;
        view.color = color;
        view.sortingLayerID = SpriteRenderer.sortingLayerID;
        view.sortingOrder = order;
        return view;
    }

    static void SetFill(SpriteRenderer view, float fraction, float y)
    {
        float width = 2.12f * fraction;
        view.transform.localPosition = new Vector3((width - 2.12f) / 2, y, 0);
        Vector3 scale = view.transform.localScale;
        scale.x = width;
        view.transform.localScale = scale;
    }

    protected override void OnDestroy()
    {
        if (m_BarSprite != null) Destroy(m_BarSprite);
        base.OnDestroy();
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
