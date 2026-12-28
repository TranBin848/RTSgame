using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class RivalDiplomacyView : MonoBehaviour
{
    [SerializeField] GameObject m_Card, m_Choices;
    [SerializeField] Image m_Portrait;
    [SerializeField] Text m_Notice, m_PayLabel;
    [SerializeField] Button m_Pay, m_Refuse;
    EnemyWaveManager m_Waves;
    GameManager m_Game;
    Text m_RefuseLabel;
    int m_Reward;
    static readonly string[,] RegionalLabels =
    {
        { "Wood +15%", "Building cost −10%" },
        { "Training time −15%", "Tower power +20%" },
        { "Cargo +15%", "Build speed +15%" },
        { "Research cost −10%", "Research speed +20%" }
    };

    internal void Bind(EnemyWaveManager waves, GameManager game)
    {
        m_Waves = waves;
        m_Game = game;
        m_RefuseLabel = m_Refuse.GetComponentInChildren<Text>(true);
        m_Pay.onClick.AddListener(() => Choose(false));
        m_Refuse.onClick.AddListener(() => Choose(true));
    }

    void Choose(bool second)
    {
        if (m_Reward > 0) m_Waves.ChooseRegionalReward(m_Reward, second);
        else m_Waves.ResolveTribute(!second);
    }

    void LateUpdate()
    {
        if (!m_Waves) return;
        bool pending = m_Waves.TributePending;
        m_Reward = pending || m_Waves.HasRivalNotice ? 0 : m_Waves.PendingRegionalReward;
        bool show = m_Waves.RivalMatchActive && (pending || m_Waves.HasRivalNotice || m_Reward > 0);
        m_Card.SetActive(show);
        if (!show) return;
        m_Choices.SetActive(pending || m_Reward > 0);
        m_Pay.interactable = !pending || m_Game.Gold >= m_Waves.TributeGold;
        m_PayLabel.text = m_Reward > 0 ? RegionalLabels[m_Reward - 1, 0] : $"Pay {m_Waves.TributeGold} gold";
        m_RefuseLabel.text = m_Reward > 0 ? RegionalLabels[m_Reward - 1, 1] : "Refuse";
        m_Notice.text = m_Reward > 0 ? "Region conquered\nChoose a permanent regional technology."
            : pending ? m_Waves.TributeNotice : m_Waves.RivalNotice;
        m_Portrait.sprite = m_Reward > 0 ? m_Waves.RegionalPortrait(m_Reward) : pending ? m_Waves.TributePortrait : m_Waves.RivalPortrait;
        m_Portrait.enabled = m_Portrait.sprite != null;
    }
}
