using UnityEngine;

public sealed partial class ResearchTreePanel
{
    Material m_Liquid;
    float m_OpenedAt, m_PulseTime = -10;
    int m_PreviousResearch = -1;
    Vector4 m_Ripple;
    Node m_InProgress;

    void CreateLiquid()
    {
        var shader = Resources.Load<Shader>("ResearchLiquid");
        m_LiquidImage.enabled = shader && shader.isSupported;
        if (!m_LiquidImage.enabled) return;
        m_Liquid = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        m_LiquidImage.material = m_Liquid;
    }


    Vector2 LiquidPoint(Node node)
    {
        var overlay = (RectTransform)m_Overlay.transform;
        return (Vector2)overlay.InverseTransformPoint(node.Button.transform.position) / overlay.rect.size + Vector2.one * .5f;
    }

    void Pulse(Node node)
    {
        if (!m_Liquid || node == null || !IsOpen) return;
        var overlay = (RectTransform)m_Overlay.transform;
        var frame = node.Frame.rectTransform;
        float radius = overlay.InverseTransformVector(frame.TransformVector(Vector3.right * frame.rect.width)).magnitude
            * .54f / overlay.rect.height;
        var point = LiquidPoint(node);
        m_Ripple = new Vector4(point.x, point.y, radius, 0);
        m_PulseTime = Time.unscaledTime;
    }

    void UpdateLiquidProgress(int count)
    {
        if (!m_Liquid) return;
        if (m_PreviousResearch >= 0 && count > m_PreviousResearch) Pulse(m_InProgress);
        m_PreviousResearch = count;
        Vector4 weight = Vector4.zero;
        foreach (var n in m_Nodes)
        {
            if (n.Id == m_Research.ActiveTechnology) m_InProgress = n;
            if (!m_Research.IsUnlocked(n.Id)) continue;
            weight[n.Tint == Green ? 0 : n.Tint == Blue ? 1 : n.Tint == Purple ? 2 : 3] += .06f;
        }
        m_Liquid.SetVector("_Branches", weight);
    }

    void AnimateLiquid()
    {
        if (!m_Liquid) return;
        Vector2 hover = m_Hovered == null ? Vector2.one * -3 : LiquidPoint(m_Hovered);
        var size = ((RectTransform)m_Overlay.transform).rect.size;
        Vector2 shift = m_Viewport.Content.anchoredPosition / size * .05f;
        float now = Time.unscaledTime;
        m_Liquid.SetVector("_Flow", new Vector4(now, now - m_OpenedAt, shift.x, shift.y));
        m_Liquid.SetVector("_Focus", new Vector4(hover.x, hover.y, now - m_PulseTime, size.x / size.y));
        m_Liquid.SetVector("_Ripple", m_Ripple);
    }

    bool m_ChosenSynergy;
    static string EvolutionTitle(string id) => id switch
    {
        "triple_shot" => "Triple Shot",
        "piercing_arrow" => "Piercing Arrow",
        "ricochet" => "Ricochet",
        "explosive_arrow" => "Explosive Arrow",
        "arrow_rain" => "Arrow Rain",
        "arcane_split" => "Arcane Split",
        "chain_magic" => "Chain Magic",
        "arcane_giant" => "Arcane Giant",
        "gravity_orb" => "Gravity Orb",
        "magic_nova" => "Magic Nova",
        "titan_blood" => "Titan Blood",
        "wide_slash" => "Wide Slash",
        "blade_wave" => "Blade Wave",
        "earth_splitter" => "Earth Splitter",
        "berserker" => "Berserker",
        "giant_spear" => "Giant Spear",
        "skewer" => "Skewer",
        "phantom_spear" => "Phantom Spear",
        "impaling_charge" => "Impaling Charge",
        "shockwave" => "Shockwave",
        "twin_turret" => "Twin Turret",
        "giant_ballista" => "Giant Ballista",
        "frost_tower" => "Frost Tower",
        "thunder_tower" => "Thunder Tower",
        "overdrive" => "Overdrive",
        "giant_axe" => "Giant Axe",
        "golden_fever" => "Golden Fever",
        "treasure_hunter" => "Treasure Hunter",
        "adrenaline_rush" => "Adrenaline Rush",
        "battle_workers" => "Battle Workers",
        "army_of_giants" => "Army of Giants",
        "arcane_cataclysm" => "Arcane Cataclysm",
        "endless_barrage" => "Endless Barrage",
        "crimson_legion" => "Crimson Legion",
        "natures_wrath" => "Nature's Wrath",
        _ => ""
    };
}
