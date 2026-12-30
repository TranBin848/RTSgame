using UnityEngine;

public sealed class ConstructionFeedback : MonoBehaviour
{
    readonly GameObject[] m_Puffs = new GameObject[4];
    int m_Next;
    SpriteHitFlash m_Flash;

    public void Strike(StructureUnit site, Vector3 builder)
    {
        var art = site.SpriteRenderer;
        if (!m_Flash && !art.TryGetComponent(out m_Flash))
            m_Flash = art.gameObject.AddComponent<SpriteHitFlash>();
        m_Flash.PlaySelection();
        // Track the timber, even after the renderer switches to the middle construction stage.
        var foundation = site.ConstructionAction.FoundationSprite;
        var b = foundation ? foundation.bounds : art.sprite.bounds;
        var center = art.transform.TransformPoint(b.center - Vector3.up * (.295f * b.size.y));
        float radius = b.size.x * Mathf.Abs(art.transform.lossyScale.x) * .34f;
        Vector3 contact = center + Vector3.ClampMagnitude(builder - center, radius * .58f);
        for (int side = -1; side <= 1; side += 2)
        {
            int slot = m_Next++ % m_Puffs.Length;
            if (!m_Puffs[slot])
                m_Puffs[slot] = Instantiate(Resources.Load<GameObject>(side < 0 ? "WorldEffects/Dust1" : "WorldEffects/Dust2"), transform);
            var puff = m_Puffs[slot];
            puff.SetActive(false);
            puff.transform.position = contact + new Vector3(side * (slot < 2 ? .28f : .48f), slot < 2 ? .08f : 0);
            puff.transform.localScale = Vector3.one * (side < 0 ? 1.25f : .93f);
            var view = puff.GetComponent<SpriteRenderer>();
            view.sortingLayerID = art.sortingLayerID;
            view.sortingOrder = Mathf.Max(32, art.sortingOrder + 1);
            view.color = new Color(1, .86f, .65f, .88f);
            puff.SetActive(true);
        }
    }
}
