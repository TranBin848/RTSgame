using RTS.DOTS;
using UnityEngine;

public sealed class MonkBolt : Projectile
{
    [SerializeField] GameObject m_ImpactPrefab;

    protected override void OnImpact(Vector3 position)
    {
        if (m_ImpactPrefab == null) return;
        var impact = Instantiate(m_ImpactPrefab, position, Quaternion.identity);
        Destroy(impact, MonkSpellVisuals.ImpactDuration);
    }
}
