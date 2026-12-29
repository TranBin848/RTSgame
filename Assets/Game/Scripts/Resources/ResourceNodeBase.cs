using UnityEngine;

public abstract class ResourceNodeBase : MonoBehaviour, IResourceNode
{
    [Header("Colliders")]
    [Tooltip("Collider vật lý bóp nhỏ ở gốc cây/chân đá để chặn Pathfinding")]
    [SerializeField] private CapsuleCollider2D m_Collider;
    
    [Tooltip("Collider to (Is Trigger = true) bao trùm toàn bộ Sprite để bắt Click chuột")]
    [SerializeField] private Collider2D m_ClickCollider;

    [Header("Visuals & Interaction")]
    [SerializeField] private Animator m_Animator;
    static readonly int HitTrigger = UnityEngine.Animator.StringToHash("Hit");
    RuntimeAnimatorController m_CheckedController;
    bool m_HasHitTrigger;
    [SerializeField] private float m_InteractionRadius = 0.1f;
    [Tooltip("Số lượng Nông dân tối đa có thể khai thác cùng lúc")]
    [SerializeField] private int m_MaxWorkers = 4;

    private int m_ClaimedCount = 0;
    private bool m_Depleted;
    private SwarmGameBridge m_Bridge;
    private TilemapManager m_Map;
    public bool IsInitialized => m_Bridge != null;

    public void Initialize(SwarmGameBridge bridge, TilemapManager map)
    {
        if (bridge == null || !bridge.IsInitialized || map == null)
            throw new System.ArgumentException("Resource node requires an initialized bridge and map.");
        if (IsInitialized && (m_Bridge != bridge || m_Map != map))
            throw new System.InvalidOperationException("Resource node is already bound to different dependencies.");
        m_Bridge = bridge;
        m_Map = map;
        if (bridge.Fog != null)
            foreach (var affectable in GetComponentsInChildren<FogOfWarAffectable>(true)) affectable.Initialize(bridge.Fog);
    }

    internal void Unbind(SwarmGameBridge bridge)
    {
        if (m_Bridge != bridge) return;
        foreach (var affectable in GetComponentsInChildren<FogOfWarAffectable>(true)) affectable.Unbind();
        m_Bridge = null;
        m_Map = null;
        m_ClaimedCount = 0;
        if (m_Collider != null) m_Collider.enabled = true;
    }

    public abstract ResourceType ResourceType { get; }
    
    // IsClaimed giờ mang ý nghĩa là "Đã hết chỗ trống" (Full)
    public bool IsClaimed => m_Bridge != null && m_Bridge.TryResourceClaimState(this, out var resource)
        ? resource.IsDepleted || resource.Claims >= resource.Capacity : m_ClaimedCount >= m_MaxWorkers;
    public int MaxWorkers => m_MaxWorkers;
    public Vector3 DotsCenter => m_Collider != null ? transform.TransformPoint(m_Collider.offset) : transform.position;
    // Claims disable the blocking capsule, so its live bounds may be empty.
    public float DotsRadius
    {
        get
        {
            if (m_Collider == null) return m_InteractionRadius;
            Vector3 size = Vector3.Scale(m_Collider.size, transform.lossyScale);
            return Mathf.Min(m_InteractionRadius, .5f * Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.y)));
        }
    }
    public Vector3 ClickCenter => m_ClickCollider != null ? m_ClickCollider.bounds.center : transform.position;
    protected virtual void OnDestroy() { if (m_Bridge != null) m_Bridge.UnregisterResource(this); }
    public void ApplyDotsClaims(int claims, bool depleted = false)
    {
        if (claims == m_ClaimedCount && depleted == m_Depleted) return;
        m_ClaimedCount = claims;
        bool blocksPath = depleted ? ResourceType == ResourceType.Wood : claims == 0;
        bool blockerChanged = m_Collider != null && m_Collider.enabled != blocksPath;
        if (blockerChanged) m_Collider.enabled = blocksPath;
        if (depleted && !m_Depleted)
        {
            if (m_ClickCollider != null) m_ClickCollider.enabled = false;
            var art = GetComponentInChildren<SpriteRenderer>(true);
            var replacement = Resources.Load<Sprite>((int)ResourceType == 0 ? "ExhaustedTree" : "ExhaustedGold");
            if (art != null && replacement != null)
            {
                foreach (var animator in GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                art.sprite = replacement;
                art.color = Color.white;
            }
        }
        m_Depleted = depleted;
        if (blockerChanged) UpdatePathfindingNode();
    }
    
    public float InteractionRadius => m_InteractionRadius;
    protected CapsuleCollider2D Collider => m_Collider;
    protected Animator Animator => m_Animator;

    protected virtual void Awake()
    {
        if (m_Collider == null)
        {
            m_Collider = GetComponent<CapsuleCollider2D>();
        }

        if (m_ClickCollider == null)
        {
            m_ClickCollider = GetComponent<BoxCollider2D>();
        }

        if (m_Animator == null)
        {
            m_Animator = GetComponent<Animator>();
        }

        OnInitialize();
    }

    public bool TryClaim()
    {
        if (m_Bridge != null) return m_Bridge.ClaimResource(this);
        if (IsClaimed)
        {
            return false;
        }

        m_ClaimedCount++;
        // Khi người đầu tiên bước vào khai thác, tắt Collider chặn đường
        if (m_ClaimedCount == 1)
        {
            if (m_Collider != null)
            {
                m_Collider.enabled = false;
            }
            UpdatePathfindingNode();
        }
        
        return true;
    }

    public void Release()
    {
        if (m_Bridge != null) { m_Bridge.ReleaseResource(this); return; }
        m_ClaimedCount = Mathf.Max(0, m_ClaimedCount - 1);
        // Khi người cuối cùng rời đi, bật lại Collider chặn đường
        if (m_ClaimedCount == 0)
        {
            if (m_Collider != null)
            {
                m_Collider.enabled = true;
            }
            UpdatePathfindingNode();
        }
    }

    private void UpdatePathfindingNode()
    {
        var tilemapManager = m_Map;
        if (tilemapManager != null && tilemapManager.CanServePathfindingRequests())
        {
            if (m_Collider != null)
            {
                Bounds bounds = new Bounds(DotsCenter, Vector3.Scale(m_Collider.size, transform.lossyScale));
                Vector3Int min = tilemapManager.WalkableTilemap.WorldToCell(bounds.min);
                Vector3Int max = tilemapManager.WalkableTilemap.WorldToCell(bounds.max);

                // Thêm padding 1 ô để bao phủ tất cả các ô bị đè lên
                min.x -= 1; min.y -= 1;
                max.x += 1; max.y += 1;

                int width = max.x - min.x + 1;
                int height = max.y - min.y + 1;

                tilemapManager.UpdateNodesInArea(min, width, height);
            }
            else
            {
                Vector3Int tilePos = tilemapManager.WalkableTilemap.WorldToCell(transform.position);
                tilemapManager.UpdateNodesInArea(tilePos, 1, 1);
            }
        }
    }

    public void Hit()
    {
        if (m_Animator != null && m_Animator.isActiveAndEnabled && m_Animator.runtimeAnimatorController != null)
        {
            // Gold has an idle animation only. Check once per controller, including pooled views.
            if (m_CheckedController != m_Animator.runtimeAnimatorController)
            {
                m_CheckedController = m_Animator.runtimeAnimatorController;
                m_HasHitTrigger = false;
                for (int i = 0; i < m_Animator.parameterCount; i++)
                {
                    var parameter = m_Animator.GetParameter(i);
                    if (parameter.nameHash != HitTrigger || parameter.type != AnimatorControllerParameterType.Trigger) continue;
                    m_HasHitTrigger = true;
                    break;
                }
            }
            if (m_HasHitTrigger) m_Animator.SetTrigger(HitTrigger);
        }

        var flash = GetComponent<SpriteHitFlash>();
        if (flash == null) flash = gameObject.AddComponent<SpriteHitFlash>();
        flash.Play();
    }

    public Vector3 GetInteractionPoint(Vector3 requesterPosition)
    {
        // Lấy tâm thực sự của mỏ tài nguyên dựa trên Collider vật lý thay vì gốc Transform (do lệch tâm Custom Axis)
        Vector3 centerPoint = m_Collider != null ? transform.TransformPoint(m_Collider.offset) : transform.position;

        // Toán học đường tròn: Trả về một điểm nằm trên viền đường tròn.
        // Hướng từ tâm thực sự về phía con Worker (requesterPosition).
        Vector3 directionToRequester = (requesterPosition - centerPoint).normalized;
        
        // Vị trí = Tâm + (Hướng * Bán kính)
        return centerPoint + directionToRequester * m_InteractionRadius;
    }

    protected void SetInteractionRadius(float radius)
    {
        m_InteractionRadius = radius;
    }

    protected virtual void OnInitialize()
    {
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        
        // Vẽ Gizmo vòng tròn dựa trên tâm của Collider
        Vector3 centerPoint = transform.position;
        if (m_Collider != null)
        {
            centerPoint = transform.TransformPoint(m_Collider.offset);
        }
        else
        {
            var col = GetComponent<CapsuleCollider2D>();
            if (col != null) centerPoint = transform.TransformPoint(col.offset);
        }

        Gizmos.DrawWireSphere(centerPoint, m_InteractionRadius);
    }

}
