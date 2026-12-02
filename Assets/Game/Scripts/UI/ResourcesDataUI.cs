using TMPro;
using UnityEngine;

public class ResourcesDataUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI m_GoldText;
    [SerializeField] private TextMeshProUGUI m_WoodText;
    [SerializeField] private TextMeshProUGUI m_FoodText;
    [SerializeField] private bool m_AnimateDeposits;

    private const float FlightDuration = 0.55f;
    private const float CountDuration = 0.38f;
    private readonly Counter[] m_Counters = new Counter[3];
    private readonly Flight[] m_Flights = new Flight[24];

    private struct Counter
    {
        public int Total, InFlight, Shown, CountFrom;
        public float CountElapsed;
        public bool Counting, Rendered;
        public int VisibleTotal => Mathf.Max(0, Total - InFlight);
    }

    private struct Flight
    {
        public TextMeshProUGUI Label;
        public Vector2 Start;
        public ResourceType Type;
        public int Amount;
        public float Age;
    }

    public void UpdateResourcesData(int gold, int wood, int food, bool reset = false)
    {
        if (reset) ClearFlights();
        SetTotal(ResourceType.Gold, gold, reset);
        SetTotal(ResourceType.Wood, wood, reset);
        SetTotal(ResourceType.Meat, food, reset);
    }

    public bool PlayDeposit(ResourceType type, int amount, Vector3 worldPosition, Camera worldCamera)
    {
        if (!m_AnimateDeposits || !isActiveAndEnabled || amount <= 0 || worldCamera == null) return false;
        var target = Label(type);
        if (target == null) return false;
        var canvas = target.canvas.rootCanvas;
        var layer = (RectTransform)canvas.transform;
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var screen = worldCamera.WorldToScreenPoint(worldPosition);
        if (screen.z <= 0f) return false;
        var viewport = worldCamera.pixelRect;
        screen.x = Mathf.Clamp(screen.x, viewport.xMin, viewport.xMax);
        screen.y = Mathf.Clamp(screen.y, viewport.yMin, viewport.yMax);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, uiCamera, out var start)) return false;

        for (int i = 0; i < m_Flights.Length; i++)
        {
            ref var flight = ref m_Flights[i];
            if (flight.Amount != 0) continue;
            if (flight.Label == null)
            {
                flight.Label = Instantiate(target, layer);
                flight.Label.name = "Deposit Flight";
                flight.Label.raycastTarget = false;
                flight.Label.enableAutoSizing = false;
                flight.Label.fontSize = 31f;
            }
            flight.Label.transform.SetAsLastSibling();
            flight.Label.rectTransform.localPosition = start;
            flight.Label.rectTransform.localScale = Vector3.one;
            flight.Label.text = "+" + amount;
            flight.Label.color = target.color;
            flight.Label.gameObject.SetActive(true);
            flight.Start = start;
            flight.Type = type;
            flight.Amount = amount;
            flight.Age = 0f;
            m_Counters[(int)type].InFlight += amount;
            return true;
        }
        return false;
    }

    private void Update()
    {
        for (int i = 0; i < m_Flights.Length; i++)
        {
            ref var flight = ref m_Flights[i];
            if (flight.Amount == 0) continue;
            var target = Label(flight.Type).rectTransform;
            var parent = flight.Label.rectTransform.parent;
            var end = (Vector2)parent.InverseTransformPoint(target.TransformPoint(target.rect.center));
            flight.Age += Time.deltaTime;
            float t = Mathf.Clamp01(flight.Age / FlightDuration);
            float eased = t * t * (3f - 2f * t);
            flight.Label.rectTransform.localPosition = Vector2.LerpUnclamped(flight.Start, end, eased)
                + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 56f);
            flight.Label.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.65f, eased);
            if (t < 1f) continue;
            ref var counter = ref m_Counters[(int)flight.Type];
            counter.InFlight -= flight.Amount;
            counter.CountFrom = counter.Shown;
            counter.CountElapsed = 0f;
            counter.Counting = true;
            flight.Amount = 0;
            flight.Label.gameObject.SetActive(false);
        }

        for (int i = 0; i < m_Counters.Length; i++)
        {
            ref var counter = ref m_Counters[i];
            if (!counter.Counting) continue;
            counter.CountElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(counter.CountElapsed / CountDuration);
            float eased = 1f - (1f - t) * (1f - t);
            int value = t >= 1f ? counter.VisibleTotal
                : (int)(counter.CountFrom + ((double)counter.VisibleTotal - counter.CountFrom) * eased);
            Render((ResourceType)i, ref counter, value);
            counter.Counting = t < 1f;
        }
    }

    private void SetTotal(ResourceType type, int total, bool reset)
    {
        ref var counter = ref m_Counters[(int)type];
        int before = counter.VisibleTotal;
        counter.Total = total;
        if (!reset && counter.Rendered && counter.VisibleTotal == before) return;
        if (!reset && counter.InFlight > 0 && counter.VisibleTotal > counter.Shown) return;
        counter.Counting = false;
        Render(type, ref counter, counter.VisibleTotal, reset);
    }

    private void Render(ResourceType type, ref Counter counter, int value, bool force = false)
    {
        var label = Label(type);
        if (label != null && (force || !counter.Rendered || counter.Shown != value))
            label.text = value.ToString();
        counter.Shown = value;
        counter.Rendered = true;
    }

    private TextMeshProUGUI Label(ResourceType type) => type switch
    {
        ResourceType.Gold => m_GoldText,
        ResourceType.Wood => m_WoodText,
        ResourceType.Meat => m_FoodText,
        _ => null
    };

    private void ClearFlights()
    {
        for (int i = 0; i < m_Flights.Length; i++)
        {
            m_Flights[i].Amount = 0;
            if (m_Flights[i].Label != null) m_Flights[i].Label.gameObject.SetActive(false);
        }
        System.Array.Clear(m_Counters, 0, m_Counters.Length);
    }

    private void OnDisable()
    {
        for (int i = 0; i < m_Counters.Length; i++)
        {
            ref var counter = ref m_Counters[i];
            counter.InFlight = 0;
            counter.Counting = false;
            Render((ResourceType)i, ref counter, counter.Total);
        }
        for (int i = 0; i < m_Flights.Length; i++)
        {
            m_Flights[i].Amount = 0;
            if (m_Flights[i].Label != null) m_Flights[i].Label.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        foreach (var flight in m_Flights)
            if (flight.Label != null) Destroy(flight.Label.gameObject);
    }
}
