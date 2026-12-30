using UnityEngine;
using UnityEngine.UI;

// Positions in the existing prefab's 3760 x 2000 navigation space.
public sealed partial class ResearchTreePanel
{
    CanvasGroup m_Opening;
    bool m_Revealing;
    float m_EntranceStart;

    RectTransform m_Hall;
    readonly System.Collections.Generic.List<RectTransform> m_Ribbons = new();

    void Ribbon(string title, float x, float y, float width, int size, Color tint)
    {
        var art = new GameObject(title + " banner", typeof(ResearchTreeMarks)).GetComponent<ResearchTreeMarks>();
        art.Ribbon = true;
        art.color = tint;
        art.raycastTarget = false;
        var rect = art.rectTransform;
        rect.SetParent(m_NodeContainer, false);
        rect.sizeDelta = new Vector2(width, size + 24);
        rect.anchoredPosition = new Vector2(x,y);
        var label = Label(title,0,0,width-54,size,tint);
        label.rectTransform.SetParent(rect,false);
        m_Ribbons.Add(rect);
    }

    void LayoutBranches()
    {
        m_Opening = m_Overlay.GetComponent<CanvasGroup>();
        if (!m_Opening) m_Opening = m_Overlay.AddComponent<CanvasGroup>();
        var hall = (RectTransform)m_RootFallbackGlow.transform.parent;
        m_Hall = hall;
        hall.anchoredPosition = new Vector2(0, 925);
        Label("Town Hall",0,843,320,34,new Color(1,.92f,.78f));
        m_Viewport.Content.sizeDelta = new Vector2(3760, 2000);
        Row(-1250, 640, 0, Green, 1.28f, 0, "economy_tools");
        Row(0, 640, 0, Gold, 1.28f, 0, "military_archery");
        Row(1250, 640, 0, Blue, 1.28f, 0, "expansion_tower");
        Row(-1250, 320, 362, Green, 1, .23f, "economy_cargo economy_road economy_dusk");
        Row(0, 320, 526, Gold, 1, .23f, "military_volley military_hold military_training");
        Row(1250, 320, 362, Blue, 1, .23f, "expansion_beacon expansion_supply expansion_fortify");
        Row(-1250, 10, 190, Green, 1, .46f, "giant_axe golden_fever adrenaline_rush treasure_hunter battle_workers");
        Row(1250, 10, 190, Blue, 1, .46f, "frost_tower overdrive giant_ballista thunder_tower twin_turret");
        Row(-1350, -417, 164, Gold, .94f, .46f, "triple_shot piercing_arrow ricochet explosive_arrow arrow_rain");
        Row(-450, -417, 164, Gold, .94f, .46f, "titan_blood wide_slash blade_wave earth_splitter berserker");
        Row(450, -417, 164, Gold, .94f, .46f, "giant_spear skewer phantom_spear impaling_charge shockwave");
        Row(1350, -417, 164, Gold, .94f, .46f, "arcane_split chain_magic arcane_giant gravity_orb magic_nova");
        Row(0, -818, 399, Purple, 1, .69f,
            "combo_ammo combo_focus combo_rations endless_barrage army_of_giants crimson_legion arcane_cataclysm natures_wrath");

        Ribbon("ECONOMY", -1250, 757, 358, 43, Green);
        Ribbon("MILITARY", 0, 757, 358, 43, Gold);
        Ribbon("EXPANSION", 1250, 757, 358, 43, Blue);
        Ribbon("ARCHERS", -1350, -222, 262, 35, Gold);
        Ribbon("WARRIORS", -450, -222, 262, 35, Gold);
        Ribbon("LANCERS", 450, -222, 262, 35, Gold);
        Ribbon("MONKS", 1350, -222, 262, 35, Gold);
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
            node.Marks = new GameObject("Status",typeof(ResearchTreeMarks)).GetComponent<ResearchTreeMarks>();
            node.Marks.raycastTarget = false;
            node.Marks.rectTransform.SetParent(rect,false);
            // The square frame sprite contains transparent padding around its pixel border.
            node.Marks.rectTransform.sizeDelta = node.Frame.rectTransform.rect.size * (combo ? 1f : .78f);
            node.Marks.color = tint;
            node.Marks.Diamond = combo;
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
            else link.Route(y == 640 ? 807 : y == 320 ? 442 : 137);
        }
    }

    void RevealTree(bool guided)
    {
        m_Revealing = true;
        m_EntranceStart = Time.unscaledTime;
        foreach (var n in m_Nodes)
        {
            float start = .18f + n.Delay * 2.45f;
            n.PopAt = n.Done ? m_EntranceStart + start + ResearchTreeGraphic.SweepTime : float.NegativeInfinity;
            n.Marks.BurstAt = float.NegativeInfinity;
            n.Marks.SetVerticesDirty();
            bool trace = n.Done || guided && !n.Definition.Combined;
            if (!trace) continue;
            n.Link.enabled = true;
            n.Link.Sweep(start, n.Tint);
            if (n.SecondLink)
            {
                n.SecondLink.enabled = true;
                n.SecondLink.Sweep(start, n.Tint);
            }
        }
        AnimateOpening();
    }

    void AnimateOpening()
    {
        if (!m_Revealing && Time.unscaledTime > m_EffectUntil) return;
        if (m_Burst != null && Time.unscaledTime >= m_Burst.Marks.BurstAt)
        {
            Pulse(m_Burst);
            CrownAudio.TreeButton(m_Burst.Definition.Combined ? "Unlock" : "Research",.26f);
            if (m_Burst.Definition.Combined) CrownAudio.TreeButton("Burst",.16f);
            m_Burst = null;
        }
        float age = Time.unscaledTime - m_EntranceStart;
        m_Opening.alpha = Mathf.SmoothStep(0, 1, age / .42f);
        if (m_Revealing)
        {
            m_Hall.localScale = Vector3.one * (.82f * Mathf.SmoothStep(.45f,1,age/.48f) + .055f*Mathf.Sin(Mathf.Clamp01(age/.66f)*Mathf.PI));
            for (int i=0;i<m_Ribbons.Count;i++)
            {
                float delay = i<3 ? .09f+Mathf.Abs(i-1)*.055f : .35f+Mathf.Abs(i-4.5f)*.04f;
                m_Ribbons[i].localScale = new Vector3(Mathf.SmoothStep(.01f,1,(age-delay)/.48f),1,1);
            }
        }
        foreach (var n in m_Nodes)
        {
            float t = Mathf.Clamp01((age - .12f - n.Delay * 1.45f) / .52f);
            float pop = Mathf.Clamp01((Time.unscaledTime - n.PopAt) / .46f);
            float pulse = pop < 1 ? Mathf.Sin(pop * Mathf.PI) * (n.Done ? .09f : .06f) : 0;
            n.Frame.color = Color.Lerp(n.BaseFrame, Color.white, pulse * 4);
            n.Button.transform.localScale = Vector3.one * n.Scale * (Mathf.SmoothStep(.55f, 1, t) + pulse);
        }
        if (age >= 3.20f) m_Revealing = false;
    }
}
