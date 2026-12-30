using UnityEngine;
using UnityEngine.EventSystems;

public sealed class ResearchTreeViewport : MonoBehaviour, IBeginDragHandler, IDragHandler,
    IPointerClickHandler, IEndDragHandler, IScrollHandler, IInitializePotentialDragHandler
{
    public RectTransform Content;
    public RectTransform NavigationArea;
    public Vector2 FitPadding;
    public float Zoom => m_Zoom;
    public bool IsDragging { get; private set; }
    public const float MaxZoom = 1.6f;
    public float MinZoom { get; private set; } = 1;
    float m_Zoom = 1;
    Vector2 m_Position, m_LastPointer, m_LastSize;
    RectTransform View => (RectTransform)transform;

    Vector2 m_Velocity;
    float m_LastDrag;
    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left && e.clickCount == 2 && !e.dragging)
            ResetView();
    }

    public void Reveal(Vector2 point)
    {
        m_Velocity = Vector2.zero;
        Vector2 safe = Vector2.Max(Vector2.zero, View.rect.size*.5f - new Vector2(130,185));
        Vector2 at = m_Position + point*m_Zoom;
        m_Position += Vector2.Max(-safe,Vector2.Min(safe,at))-at;
        ClampPosition();
    }

    public void ResetView()
    {
        m_Velocity = Vector2.zero;
        Canvas.ForceUpdateCanvases();
        Vector2 size = Content.rect.size;
        m_LastSize = View.rect.size;
        Vector2 available = m_LastSize - FitPadding;
        MinZoom = Mathf.Clamp(Mathf.Min(available.x / size.x, available.y / size.y), .01f, 1);
        m_Zoom = MinZoom;
        m_Position = Vector2.zero;
        Content.anchoredPosition = m_Position;
        Content.localScale = Vector3.one * m_Zoom;
        IsDragging = false;
    }
    public void SetZoom(float value, Vector2 pivot)
    {
        float next = Mathf.Clamp(value, MinZoom, MaxZoom);
        if (!float.IsFinite(next) || !float.IsFinite(pivot.x) || !float.IsFinite(pivot.y)) return;
        m_Velocity = Vector2.zero;
        m_Position = pivot - (pivot - m_Position) * (next / m_Zoom);
        m_Zoom = next;
        ClampPosition();
    }
    public void OnScroll(PointerEventData e)
    {
        if (!RectTransformUtility.RectangleContainsScreenPoint(NavigationArea, e.position, e.pressEventCamera)) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(View, e.position, e.pressEventCamera, out var point);
        SetZoom(m_Zoom * Mathf.Exp(e.scrollDelta.y * .12f), point);
    }
    public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = true;
    public void OnBeginDrag(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left && e.button != PointerEventData.InputButton.Middle) return;
        if (!RectTransformUtility.RectangleContainsScreenPoint(NavigationArea, e.pressPosition, e.pressEventCamera)) return;
        IsDragging = true;
        m_Velocity = Vector2.zero;
        // The first drag event can already be far from the press (fast mouse motion).
        RectTransformUtility.ScreenPointToLocalPointInRectangle(View, e.pressPosition, e.pressEventCamera, out m_LastPointer);
        e.eligibleForClick = false;
    }
    public void OnDrag(PointerEventData e)
    {
        if (!IsDragging) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(View, e.position, e.pressEventCamera, out var point);
        m_LastDrag = Time.unscaledTime;
        m_Velocity = Vector2.ClampMagnitude((point-m_LastPointer)/Mathf.Max(.01f,Time.unscaledDeltaTime),1200);
        m_Position += point - m_LastPointer;
        m_LastPointer = point;
        ClampPosition();
        Content.anchoredPosition = m_Position;
        e.eligibleForClick = false;
    }
    public void OnEndDrag(PointerEventData e)
    {
        IsDragging = false;
        if (Time.unscaledTime-m_LastDrag > .08f) m_Velocity = Vector2.zero;
    }
    void OnDisable() => IsDragging = false;
    void Update()
    {
        if (Content == null) return;
        if (View.rect.size != m_LastSize) ResetView();
        if (!IsDragging && m_Velocity.sqrMagnitude > 1)
        {
            float decay = Mathf.Exp(-10*Time.unscaledDeltaTime);
            m_Position += m_Velocity*((1-decay)*.1f);
            m_Velocity *= decay;
            ClampPosition();
        }
        float blend = 1 - Mathf.Exp(-16 * Time.unscaledDeltaTime);
        Content.localScale = Vector3.Lerp(Content.localScale, Vector3.one * m_Zoom, blend);
        Content.anchoredPosition = Vector2.Lerp(Content.anchoredPosition, m_Position, blend);
    }
    void ClampPosition()
    {
        if (m_Zoom <= MinZoom) { m_Position = Vector2.zero; return; }
        var extraContent = (Content.rect.size * m_Zoom - NavigationArea.rect.size) * .5f;
        var limit = Vector2.Max(new Vector2(168, 108), extraContent);
        m_Position = Vector2.Max(-limit, Vector2.Min(limit, m_Position));
    }
}
