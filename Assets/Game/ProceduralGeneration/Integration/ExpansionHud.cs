using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ExpansionHud : MonoBehaviour
{
    ExpansionCommandService m_Service;
    GameManager m_Game;
    Camera m_Camera;
    GameObject m_Root;
    TextMeshProUGUI m_Preview, m_Result;
    Button m_ResumeWorkers, m_Recall;
    TextMeshProUGUI m_RecallStatus;
    float m_StatusUntil;
    float m_NextRefresh;
    public string PreviewText => m_Preview != null ? m_Preview.text : "";
    public string ResultText => m_Result != null ? m_Result.text : "";
    public void Initialize(ExpansionCommandService service, GameManager game, Camera camera, Canvas canvas, bool showHud = true)
    {
        if (service == null || game == null || camera == null || canvas == null) throw new ArgumentException("Expansion HUD requires its scene context.");
        if (m_Service != null) { if (m_Service != service) throw new InvalidOperationException("Expansion HUD already bound."); return; }
        m_Service = service; m_Game = game; m_Camera = camera;
        var root = Rect("Expansion HUD", canvas.transform, new Vector2(490, 48), new Vector2(270, -176));
        root.anchorMin = root.anchorMax = new Vector2(0, 1); m_Root = root.gameObject;
        AddButton("GỌI DÂN VỀ", new Vector2(-120, 0), Recall);
        AddButton("TẬP KẾT QUÂN", new Vector2(120, 0), Rally);
        m_ResumeWorkers = AddButton("CHO DÂN ĐI LÀM", new Vector2(-120, -48), ResumeWorkers);
        m_Result = Text("Group result", new Vector2(490, 60), new Vector2(0, -102), 18);
        m_Result.text = "Dân: trú đến bình minh hoặc cho đi làm ban ngày.\nQuân: tập kết quanh tâm màn hình.";
        m_Preview = Text("Logistics preview", new Vector2(490, 260), new Vector2(0, -263), 19);
        var panel = Rect("Preview background", root, new Vector2(510, 270), new Vector2(0, -263)); panel.SetAsFirstSibling();
        panel.gameObject.AddComponent<Image>().color = new Color(.02f, .04f, .06f, .94f);
        m_Preview.rectTransform.SetParent(panel, false); m_Preview.rectTransform.anchoredPosition = Vector2.zero;
        panel.gameObject.SetActive(false);
        Refresh();
        m_Root.SetActive(showHud);
        if (!showHud) BuildRecall(canvas);
    }

    void BuildRecall(Canvas canvas)
    {
        var bar = canvas.GetComponentInChildren<SharedActionBar>(true);
        m_Recall = UnityEngine.Object.Instantiate(Resources.Load<Button>("UI/RecallButton"), canvas.transform);
        m_Recall.onClick.AddListener(Recall);
        var label = m_Recall.transform.Find("Recall").GetComponent<TextMeshProUGUI>();
        label.color = MenuPlate.Ink;
        m_RecallStatus = m_Recall.transform.Find("Recall status").GetComponent<TextMeshProUGUI>();
        if (bar != null) label.font = m_RecallStatus.font = bar.LabelFont;
    }
    RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.sizeDelta = size; r.anchoredPosition = pos; return r;
    }
    TextMeshProUGUI Text(string name, Vector2 size, Vector2 pos, float font)
    {
        var t = Rect(name, m_Root.transform, size, pos).gameObject.AddComponent<TextMeshProUGUI>(); t.font = TMP_Settings.defaultFontAsset; t.fontSize = font;
        t.color = new Color(.9f, .95f, 1); t.alignment = TextAlignmentOptions.TopLeft; t.raycastTarget = false; t.text = ""; return t;
    }
    Button AddButton(string title, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        var r = Rect(title, m_Root.transform, new Vector2(228, 40), pos); r.gameObject.AddComponent<Image>().color = new Color(.1f, .2f, .23f, .95f);
        var button = r.gameObject.AddComponent<Button>(); button.onClick.AddListener(action);
        var label = Text(title, r.sizeDelta, Vector2.zero, 19); label.rectTransform.SetParent(r, false); label.alignment = TextAlignmentOptions.Center; label.text = title;
        return button;
    }
    public void Recall()
    {
        var summary = m_Service.RecallWorkers();
        m_Result.text = $"Returning {summary.Accepted}   Safe or returning {summary.AlreadyReturning}   Unable {summary.Rejected}";
        if (m_RecallStatus == null) return;
        m_RecallStatus.text = m_Result.text;
        m_StatusUntil = Time.time + 4;
    }
    public void ResumeWorkers()
    {
        var result = m_Service.ResumeWorkers();
        m_Result.text = m_Service.CanResumeWorkers
            ? $"Cho dân đi làm · Nhận {result.Accepted} · Từ chối {result.Rejected}"
            : "Chỉ cho dân đi làm vào ban ngày khi trận đang chạy.";
    }
    public void Rally() => m_Result.text = "Quanh tâm ±2 ô · " + m_Service.RallyArmy(m_Camera.transform.position);
    void Update()
    {
        if (m_Recall != null)
        {
            m_Recall.interactable = Time.timeScale > 0 && !m_Game.IsMatchOver && m_Game.CurrentPlacement == null;
            if (Time.time >= m_StatusUntil && m_RecallStatus.text.Length > 0) m_RecallStatus.text = "";
        }
        if (m_Root != null && m_Root.activeInHierarchy && Time.unscaledTime >= m_NextRefresh)
        {
            m_NextRefresh = Time.unscaledTime + .35f;
            Refresh();
        }
    }
    public void Refresh()
    {
        if (m_Service == null) return;
        m_ResumeWorkers.interactable = m_Service.CanResumeWorkers;
        m_Preview.transform.parent.gameObject.SetActive(m_Game.CurrentPlacement != null);
        if (m_Game.CurrentPlacement != null) m_Preview.text = m_Service.Preview(m_Game.CurrentPlacement);
    }
    void OnDestroy()
    {
        if (m_Root != null) Destroy(m_Root);
        if (m_Recall != null) Destroy(m_Recall.gameObject);
    }
}
