using UnityEngine;
using UnityEngine.UI;

// Positions in the existing prefab's 3760 x 2000 navigation space.
public sealed partial class ResearchTreePanel
{
    CanvasGroup m_Opening;
    bool m_Revealing;
    float m_EntranceStart;

    void LayoutBranches()
    {
        m_Opening = m_Overlay.GetComponent<CanvasGroup>();
        if (!m_Opening) m_Opening = m_Overlay.AddComponent<CanvasGroup>();
        var hall = (RectTransform)m_RootFallbackGlow.transform.parent;
        hall.anchoredPosition = new Vector2(0, 890);
        m_Viewport.Content.sizeDelta = new Vector2(3760, 2000);
        Row(-1250, 640, 0, Green, 1.28f, 0, "economy_tools");
        Row(0, 640, 0, Gold, 1.28f, 0, "military_archery");
        Row(1250, 640, 0, Blue, 1.28f, 0, "expansion_tower");
        Row(-1250, 320, 362, Green, 1, .36f, "economy_cargo economy_road economy_dusk");
        Row(0, 320, 526, Gold, 1, .36f, "military_volley military_hold military_training");
        Row(1250, 320, 362, Blue, 1, .36f, "expansion_beacon expansion_supply expansion_fortify");
        Row(-1250, 10, 190, Green, 1, .72f, "giant_axe golden_fever adrenaline_rush treasure_hunter battle_workers");
        Row(1250, 10, 190, Blue, 1, .72f, "frost_tower overdrive giant_ballista thunder_tower twin_turret");
        Row(-1350, -417, 164, Gold, .94f, .72f, "triple_shot piercing_arrow ricochet explosive_arrow arrow_rain");
        Row(-450, -417, 164, Gold, .94f, .72f, "titan_blood wide_slash blade_wave earth_splitter berserker");
        Row(450, -417, 164, Gold, .94f, .72f, "giant_spear skewer phantom_spear impaling_charge shockwave");
        Row(1350, -417, 164, Gold, .94f, .72f, "arcane_split chain_magic arcane_giant gravity_orb magic_nova");
        Row(0, -818, 399, Purple, 1, 1.08f,
            "combo_ammo combo_focus combo_rations endless_barrage army_of_giants crimson_legion arcane_cataclysm natures_wrath");

        Label("ECONOMY", -1250, 780, 460, 43, Green);
        Label("MILITARY", 0, 780, 390, 43, Gold);
        Label("EXPANSION", 1250, 780, 460, 43, Blue);
        Label("ARCHERS", -1350, -218, 310, 36, Gold);
        Label("WARRIORS", -450, -218, 310, 36, Gold);
        Label("LANCERS", 450, -218, 310, 36, Gold);
        Label("MONKS", 1350, -218, 310, 36, Gold);
        Label("SYNERGIES   /   CHOOSE ONE PER MATCH", 0, -641, 1160, 36, Purple);
    }

    Text Label(string title, float x, float y, float width, int size, Color tint)
    {
        var label = new GameObject(title, typeof(Text)).GetComponent<Text>();
        var rect = label.rectTransform;
        rect.SetParent(m_NodeContainer, false);
        rect.sizeDelta = new Vector2(width, size * 2.45f);
        rect.anchoredPosition = new Vector2(x, y);
        label.font = m_Overview.font;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 21;
        label.resizeTextMaxSize = size;
        label.text = title;
        label.color = tint;
        label.raycastTarget = false;
        var outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(.015f,.028f,.055f,.98f);
        outline.effectDistance = new Vector2(3,-3);
        return label;
    }

    void Row(float x, float y, float spacing, Color tint, float scale, float delay, string ids)
    {
        var list = ids.Split(' ');
        for (int i = 0; i < list.Length; i++)
        {
            var node = m_Nodes.Find(n => n.Id == list[i]);
            if (node == null) continue;
            float cx = x + (i - (list.Length - 1) * .5f) * spacing;
            var rect = (RectTransform)node.Button.transform;
            rect.anchoredPosition = new Vector2(cx, y);
            node.Tint = tint;
            node.Delay = delay;
            node.Scale = scale;
            rect.localScale = Vector3.one * scale;
            bool combo = node.Definition.Combined;
            if (combo) node.Frame.rectTransform.localRotation = Quaternion.Euler(0,0,45);
            bool compact = spacing > 0 && spacing <= 190;
            node.Caption = Label(compact ? node.Title.Replace(" ", "\n") : node.Title,
                cx, y - (compact ? 110 : combo ? 128 : 102 * scale), compact ? spacing - 4 : 350, compact ? 32 : 36, White);
            var link = node.Link;
            link.RefreshEndpoints();
            if (combo)
            {
                node.SecondLink.RefreshEndpoints();
                link.RouteSynergy();
                node.SecondLink.RouteSynergy();
            }
            else if (node.Id == "twin_turret")
                link.RouteOutside(1800, 640, 136);
            else if (y == -417)
            {
                float trunk = Mathf.Abs(x) > 500 ? Mathf.Sign(x) * 732 : x;
                link.RouteGroup(trunk, x);
            }
            else link.Route(y == 640 ? 890 : y == 320 ? 442 : 137);
        }
    }

    void RevealTree(bool guided)
    {
        m_Revealing = true;
        m_EntranceStart = Time.unscaledTime;
        foreach (var n in m_Nodes)
        {
            bool trace = n.Done || guided && !n.Definition.Combined;
            if (!trace) continue;
            n.Link.enabled = true;
            n.Link.Sweep(n.Delay + .08f, n.Tint);
            if (n.SecondLink)
            {
                n.SecondLink.enabled = true;
                n.SecondLink.Sweep(n.Delay + .08f, n.Tint);
            }
        }
        AnimateOpening();
    }

    void AnimateOpening()
    {
        if (!m_Revealing) return;
        float age = Time.unscaledTime - m_EntranceStart;
        m_Opening.alpha = Mathf.SmoothStep(0, 1, age / .24f);
        foreach (var n in m_Nodes)
        {
            float t = Mathf.Clamp01((age - n.Delay * .28f) / .34f);
            float pop = Mathf.Clamp01((age - n.Delay - .36f) / .32f);
            float pulse = n.Done ? Mathf.Sin(pop * Mathf.PI) * .14f : 0;
            if (n.Done) n.Frame.color = Color.Lerp(n.BaseFrame, Color.white, pulse * 4);
            n.Button.transform.localScale = Vector3.one * n.Scale * (Mathf.SmoothStep(.55f, 1, t) + pulse);
        }
        if (age >= 1.85f) m_Revealing = false;
    }
}
