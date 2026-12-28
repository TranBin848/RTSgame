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

    internal void Bind(EnemyWaveManager waves, GameManager game)
    {
        m_Waves = waves;
        m_Game = game;
        m_Pay.onClick.AddListener(() => m_Waves.ResolveTribute(true));
        m_Refuse.onClick.AddListener(() => m_Waves.ResolveTribute(false));
        m_PayLabel.text = $"Pay {waves.TributeGold} gold";
    }

    void LateUpdate()
    {
        if (!m_Waves) return;
        bool pending = m_Waves.TributePending;
        bool show = m_Waves.RivalMatchActive && (pending || m_Waves.HasRivalNotice);
        m_Card.SetActive(show);
        if (!show) return;
        m_Choices.SetActive(pending);
        m_Pay.interactable = m_Game.Gold >= m_Waves.TributeGold;
        m_Notice.text = pending ? m_Waves.TributeNotice : m_Waves.RivalNotice;
        m_Portrait.sprite = pending ? m_Waves.TributePortrait : m_Waves.RivalPortrait;
        m_Portrait.enabled = m_Portrait.sprite != null;
    }
}
