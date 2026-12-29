using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IdleWorkerPanelUI : MonoBehaviour
{
    [SerializeField] private GameObject m_ContentRoot;
    [SerializeField] private Button m_Button;
    [SerializeField] private Image m_IconImage;
    [SerializeField] private TextMeshProUGUI m_CountText;
    [SerializeField] private float m_RefreshInterval = 0.25f;
    [SerializeField] private RectTransform m_WorkerButton;
    [SerializeField] private RectTransform[] m_SleepLetters;
    Vector3[] m_LetterPositions;
    float m_PressTime = 1;

    private GameManager m_GameManager;
    private CameraController m_CameraController;
    private readonly List<WorkerUnit> m_CachedIdleWorkers = new();
    private float m_NextRefreshTime;
    private int m_FocusIndex;

    void Awake()
    {
        if (m_ContentRoot == null)
        {
            m_ContentRoot = m_Button != null ? m_Button.gameObject : gameObject;
        }

        if (m_Button != null)
        {
            m_Button.onClick.RemoveListener(FocusNextIdleWorker);
            m_Button.onClick.AddListener(FocusNextIdleWorker);
        }
    }

    bool m_IsInitialized;
    public void Initialize(GameManager game, CameraController camera)
    {
        if (game == null || camera == null) throw new System.ArgumentException("Presentation dependencies are required.");
        if (m_WorkerButton == null)
        {
            gameObject.SetActive(false);
            return;
        }
        if (m_IsInitialized)
        {
            if (m_GameManager != game || m_CameraController != camera) throw new System.InvalidOperationException("Presentation already initialized with different dependencies.");
            return;
        }
        m_GameManager = game; m_CameraController = camera;

        m_IsInitialized = true;
    }

    void Start() { if (m_IsInitialized) RefreshIdleWorkers(true); }

    void OnDestroy()
    {
        if (m_Button != null)
        {
            m_Button.onClick.RemoveAllListeners();
        }
    }

    void Update()
    {
        if (m_WorkerButton != null)
        {
            var rect = (RectTransform)transform;
            var position = rect.parent.InverseTransformPoint(m_WorkerButton.position);
            rect.anchoredPosition = new Vector2(position.x - m_WorkerButton.rect.width * .5f - 42, position.y);
            m_PressTime = Mathf.Min(1, m_PressTime + Time.unscaledDeltaTime / .28f);
            float press = Mathf.Sin(m_PressTime * Mathf.PI);
            m_ContentRoot.transform.localScale = Vector3.one * (1 - press * .12f);
            AnimateSleepLetters();
        }
        if (m_IsInitialized && Time.time >= m_NextRefreshTime)
        {
            RefreshIdleWorkers();
        }
    }

    void AnimateSleepLetters()
    {
        if (m_SleepLetters == null) return;
        if (m_LetterPositions == null)
        {
            m_LetterPositions = new Vector3[m_SleepLetters.Length];
            for (int i = 0; i < m_SleepLetters.Length; i++) m_LetterPositions[i] = m_SleepLetters[i].localPosition;
        }
        for (int i = 0; i < m_SleepLetters.Length; i++)
        {
            float phase = Time.unscaledTime * 2 + i * 1.7f;
            var letter = m_SleepLetters[i];
            letter.localPosition = m_LetterPositions[i] + new Vector3(Mathf.Sin(phase * .6f) * 2, Mathf.Sin(phase) * 3, 0);
            letter.localScale = Vector3.one * (.9f + Mathf.Sin(phase + .5f) * .15f);
        }
    }

    void RefreshIdleWorkers(bool forceResetIndex = false)
    {
        m_NextRefreshTime = Time.time + Mathf.Max(0.05f, m_RefreshInterval);
        m_CachedIdleWorkers.Clear();

        if (m_GameManager != null)
        {
            m_CachedIdleWorkers.AddRange(m_GameManager.GetIdleWorkers());
        }

        if (forceResetIndex || m_FocusIndex >= m_CachedIdleWorkers.Count)
        {
            m_FocusIndex = 0;
        }

        UpdateVisuals();
    }

    void UpdateVisuals()
    {
        bool hasIdleWorkers = m_CachedIdleWorkers.Count > 0;
        if (m_ContentRoot != null)
        {
            m_ContentRoot.SetActive(hasIdleWorkers);
        }

        if (!hasIdleWorkers)
        {
            return;
        }

        WorkerUnit firstWorker = m_CachedIdleWorkers[0];
        if (m_IconImage != null)
        {
            m_IconImage.sprite = firstWorker != null ? firstWorker.UnitIcon : null;
            m_IconImage.enabled = m_IconImage.sprite != null;
        }

        if (m_CountText != null)
        {
            m_CountText.text = m_CachedIdleWorkers.Count.ToString();
        }
    }

    void FocusNextIdleWorker()
    {
        if (m_GameManager == null || !m_GameManager.CanUseSharedBar) return;
        m_PressTime = 0;
        RefreshIdleWorkers();
        if (m_CachedIdleWorkers.Count == 0)
        {
            return;
        }

        if (m_FocusIndex >= m_CachedIdleWorkers.Count)
        {
            m_FocusIndex = 0;
        }

        WorkerUnit worker = m_CachedIdleWorkers[m_FocusIndex];
        m_FocusIndex = (m_FocusIndex + 1) % m_CachedIdleWorkers.Count;

        if (worker == null || worker.CurrentState == UnitState.Dead)
        {
            RefreshIdleWorkers(true);
            return;
        }

        m_GameManager.SelectNewUnit(worker);
        m_CameraController?.FocusWorldPosition(worker.transform.position);
    }
}
