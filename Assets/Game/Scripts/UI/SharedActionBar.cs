using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class SharedActionBar : MonoBehaviour
{
    [SerializeField] RectTransform m_Requirements;
    [SerializeField] RectTransform m_ConstructionRow, m_WorkerButton;
    [SerializeField] TMP_Text m_GoldAmount, m_WoodAmount, m_MeatAmount;
    [SerializeField] float m_TooltipGap = 30;
    [SerializeField] float m_ProductionCostGap = 18;
    [SerializeField] float m_ResourceSpacing = 64;

    GameManager m_Game;
    internal (int Gold, int Wood) QuoteConstruction(BuildActionSo action) => m_Game.QuoteConstruction(action);
    SharedCommandButton[] m_Commands;
    TMP_Text[] m_Amounts;
    SharedCommandButton m_Hovered, m_Pinned;
    float m_PinUntil;
    bool m_LayoutDirty = true;
    bool m_WasWorkerSelected;
    public TMP_FontAsset LabelFont => m_WorkerButton.GetComponentInChildren<TMP_Text>(true).font;
    public float WarningHeight => m_WasWorkerSelected ? 185 : 100;

    internal void Bind(GameManager game)
    {
        if (m_Game != null) return;
        m_Game = game;
        m_Amounts = new[] { m_GoldAmount, m_WoodAmount, m_MeatAmount };
        m_Commands = GetComponentsInChildren<SharedCommandButton>(true);
        foreach (var slot in m_Commands) slot.Bind(this);
        Refresh();
    }

    void ReplayConstructionReveal()
    {
        int index = 0;
        foreach (var slot in m_Commands)
            if (slot.Action is BuildActionSo) slot.ReplayReveal(index++ * .035f);
    }

    internal void Hover(SharedCommandButton slot, bool enter)
    {
        if (enter) { m_Hovered = slot; m_Pinned = null; }
        else if (m_Hovered == slot) m_Hovered = null;
    }

    void OnDisable() { m_Hovered = m_Pinned = null; }

    void Update()
    {
        if (m_Game == null) return;
        Refresh();
        if (!m_Game.CanUseSharedBar) return;
        foreach (var slot in m_Commands)
        {
            if (!slot.isActiveAndEnabled || slot.Key == KeyCode.None || !Input.GetKeyDown(slot.Key)) continue;
            InvokeCommand(slot);
            break;
        }
    }

    void Refresh()
    {
        bool worker = m_Game.SelectedUnits.Count == 1 && m_Game.ActiveUnit is WorkerUnit w && w.IsSelectable;
        if (worker && !m_WasWorkerSelected) ReplayConstructionReveal();
        m_WasWorkerSelected = worker;
        var structures = m_Game.GetPlayerStructures();
        foreach (var slot in m_Commands)
        {
            var action = slot.Action;
            slot.Producer = action is IProductionAction ? FindProducer(structures, action) : null;
            bool visible = action switch
            {
                null => false,
                BuildActionSo => worker,
                IProductionAction => slot.Producer != null,
                _ => true
            };
            if (slot.gameObject.activeSelf != visible)
            {
                slot.gameObject.SetActive(visible);
                m_LayoutDirty = true;
            }
            slot.RefreshAffordability(m_Game.Gold >= slot.Gold
                && m_Game.Wood >= slot.Wood && m_Game.Meat >= slot.Meat);
            slot.SetProgress(m_Game.TryGetCommandProgress(action, out float progress), progress);
            if (visible) continue;
            if (m_Hovered == slot) m_Hovered = null;
            if (m_Pinned == slot) m_Pinned = null;
        }

        if (m_LayoutDirty)
        {
            var production = (RectTransform)m_WorkerButton.parent;
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(production);
            var position = m_ConstructionRow.anchoredPosition;
            position.x = m_WorkerButton.gameObject.activeSelf
                ? transform.InverseTransformPoint(m_WorkerButton.position).x
                : production.anchoredPosition.x;
            m_ConstructionRow.anchoredPosition = position;
            m_LayoutDirty = false;
        }

        if (Time.unscaledTime >= m_PinUntil) m_Pinned = null;
        var target = m_Pinned != null ? m_Pinned : m_Hovered;
        m_Requirements.gameObject.SetActive(target != null && m_Game.CanUseSharedBar);
        if (!m_Requirements.gameObject.activeSelf) return;

        var pos = transform.InverseTransformPoint(target.transform.position);
        Rect button = ((RectTransform)target.transform).rect;
        float offsetY = target.Action is BuildActionSo
            ? button.yMax + m_TooltipGap + 3 * Mathf.Sin(Time.unscaledTime * 2.6f)
            : button.yMin - m_ProductionCostGap;
        m_Requirements.anchoredPosition = new Vector2(pos.x, pos.y + offsetY);
        RefreshCosts(target);
    }

    ProductionBuilding FindProducer(IReadOnlyList<StructureUnit> structures, ActionSO action)
    {
        foreach (var structure in structures)
        {
            if (structure is ProductionBuilding p && p.isActiveAndEnabled && p.IsSelectable
                && !p.isUnderConstruction && p.IsProductionOwner(m_Game)
                && (p is not ArcheryRange || m_Game.CanTrainArchers)
                && p.Actions != null && Array.IndexOf(p.Actions, action) >= 0)
                return p;
        }
        return null;
    }

    void RefreshCosts(SharedCommandButton target)
    {
        int count = (target.Gold > 0 ? 1 : 0) + (target.Wood > 0 ? 1 : 0) + (target.Meat > 0 ? 1 : 0);
        int shown = 0;
        for (int i = 0; i < m_Amounts.Length; i++)
        {
            int cost = i == 0 ? target.Gold : i == 1 ? target.Wood : target.Meat;
            var label = m_Amounts[i];
            var item = (RectTransform)label.transform.parent;
            item.gameObject.SetActive(cost > 0);
            if (cost <= 0) continue;
            item.anchoredPosition = new Vector2((shown++ - (count - 1) * .5f) * m_ResourceSpacing, 0);
            int owned = i == 0 ? m_Game.Gold : i == 1 ? m_Game.Wood : m_Game.Meat;
            label.SetText("{0}", cost);
            label.color = owned >= cost ? new Color32(143, 234, 148, 255) : new Color32(255, 114, 103, 255);
        }
    }

    internal void InvokeCommand(SharedCommandButton slot)
    {
        if (m_Game == null || !m_Game.CanUseSharedBar) return;
        Refresh();
        if (!slot.isActiveAndEnabled) return;

        var build = slot.Action as BuildActionSo;
        bool locked = build != null && !m_Game.CanBuild(build);
        if (locked || m_Game.Gold < slot.Gold || m_Game.Wood < slot.Wood || m_Game.Meat < slot.Meat)
        {
            slot.PlayFeedback(false);
            if (locked)
            {
                string message = m_Game.IsConstructionBusy(build) ? "Already building this structure"
                    : build.StructureUnitPrefab is TowerUnit ? "Research: expansion_tower"
                    : build.StructureUnitPrefab is ArcheryRange ? "Research: military_archery" : "Construction unavailable";
                m_Game.ShowTextPopup(message, new Color32(255, 158, 126, 255), m_Game.ActiveUnit.transform.position);
            }
            m_Pinned = slot;
            m_PinUntil = Time.unscaledTime + 2;
            Refresh();
            return;
        }
        slot.PlayFeedback(true);
        if (build != null) m_Game.CancelBuildProcess();
        if (slot.Action is IProductionAction training) training.ExecuteAt(m_Game, slot.Producer);
        else slot.Action.Excute(m_Game);
    }
}
