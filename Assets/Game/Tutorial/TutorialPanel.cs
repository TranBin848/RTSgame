using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Screen pixels for the spotlight, reference units for the card.
internal sealed class TutorialPanel
{
    readonly RectTransform root, card, pointer;
    readonly Image[] shades, edges;
    readonly Text title, body, count, forward, backLabel;
    readonly Button next, back;
    readonly Image portrait;
    readonly bool cinematic;
    readonly CanvasGroup group;
    readonly Color gold = new Color32(255, 208, 116, 255);
    float age;
    float speechSeconds;
    int spokenLength;
    string message;
    bool reading;

    public TutorialPanel(Transform owner, TutorialSequence sequence, UnityAction advance, UnityAction skip,
        bool review = false, bool cinematic = false)
    {
        this.cinematic = cinematic;
        var prefab = Resources.Load<TutorialPanelView>("UI/TutorialPanel");
        var view = Object.Instantiate(prefab);
        view.name = cinematic ? "Rival arrival" : "First day";
        root = (RectTransform)view.transform;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(view.gameObject, owner.gameObject.scene);
        view.Canvas.sortingOrder = cinematic ? 4200 : review ? 4100 : 3200;

        shades = view.Shades;
        edges = view.FocusEdges;
        pointer = view.Marker;
        card = view.Card;
        group = view.CardGroup;
        portrait = view.Portrait;
        title = view.Title;
        body = view.Body;
        count = view.Count;
        next = view.Next;
        back = view.Back;
        forward = view.NextLabel;
        backLabel = view.BackLabel;

        if (cinematic)
        {
            foreach (var edge in edges) edge.enabled = false;
            pointer.gameObject.SetActive(false);
            shades[0].color = shades[1].color = new Color(.02f, .03f, .04f, .94f);
            shades[2].raycastTarget = true;
            shades[3].gameObject.SetActive(false);
        }

        foreach (var label in view.GetComponentsInChildren<Text>(true)) label.font = sequence.Font;
        SetPortrait(sequence.Advisor);
        backLabel.text = review ? "Close" : "Skip tutorial";
        view.Face.onClick.AddListener(() => age = 10);
        next.onClick.AddListener(advance);
        back.onClick.AddListener(skip);
        Visible(false);
    }

    static void Place(RectTransform item, float x, float y, float w, float h)
    {
        item.anchoredPosition = new Vector2(x, y);
        item.sizeDelta = new Vector2(w, h);
    }

    public void Visible(bool show)
    {
        if (root && root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
    }

    internal void SetPortrait(Sprite sprite)
    {
        portrait.sprite = sprite;
        portrait.enabled = sprite != null;
    }

    internal void SetChoices(string primary, string secondary)
    {
        next.gameObject.SetActive(primary != null);
        back.gameObject.SetActive(secondary != null);
        forward.text = primary;
        backLabel.text = secondary;
    }

    public void Show(string heading, string text, string progress, bool modal, string action, float voiceSeconds = 0)
    {
        title.text = heading;
        count.text = progress;
        message = text;
        speechSeconds = voiceSeconds;
        int newline = text.IndexOf('\n');
        spokenLength = newline < 0 ? text.Length : newline;
        body.text = "";
        age = 0;
        reading = modal;
        next.gameObject.SetActive(action != null);
        forward.text = action;
        Visible(true);
    }

    public void Draw(Vector2? point, float radius, bool hint = false)
    {
        age += Time.unscaledDeltaTime;
        float w = Screen.width, h = Screen.height;
        float scale = Mathf.Min(Mathf.Min(w / 770, h / 640), 1.35f);
        group.alpha = Mathf.Clamp01(age * 5);
        card.localScale = Vector3.one * scale;
        float side = reading ? -1 : 1;
        card.anchoredPosition = Vector2.up * side * (h * .5f - (reading ? 116 : 142) * scale + 25 * (1 - group.alpha));
        // Only the first line is spoken. Reveal the tactical note when the leader finishes.
        int length = speechSeconds > 0
            ? (age >= speechSeconds ? message.Length : (int)(spokenLength * age / speechSeconds))
            : Mathf.Min(message.Length, (int)(age * 75));
        if (body.text.Length != length || length == message.Length && body.text != message)
            body.text = message.Substring(0, length);

        if (cinematic)
        {
            float strip = h * .09f;
            Place(shades[0].rectTransform, 0, (h - strip) / 2, w, strip);
            Place(shades[1].rectTransform, 0, (strip - h) / 2, w, strip);
            Place(shades[2].rectTransform, 0, 0, w, h);
            return;
        }

        Vector2 c = point.GetValueOrDefault() - new Vector2(w, h) * .5f;
        bool focus = point.HasValue && Mathf.Abs(c.x) < w / 2 && Mathf.Abs(c.y) < h / 2;
        float r = focus ? Mathf.Clamp(radius, 28 * scale, h * .22f) : 0;
        if (!focus) c = Vector2.zero;
        float l = Mathf.Max(-w / 2, c.x - r), right = Mathf.Min(w / 2, c.x + r);
        float top = Mathf.Min(h / 2, c.y + r), b = Mathf.Max(-h / 2, c.y - r);
        Place(shades[0].rectTransform, 0, (top + h / 2) / 2, w, h / 2 - top);
        Place(shades[1].rectTransform, 0, (b - h / 2) / 2, w, h / 2 + b);
        Place(shades[2].rectTransform, (l - w / 2) / 2, (top+b)/2, w / 2 + l, top-b);
        Place(shades[3].rectTransform, (right + w / 2) / 2, (top+b)/2, w / 2 - right, top-b);
        float pulse = Mathf.Sin(Time.unscaledTime * 5);
        for (int i = 0; i < 4; i++)
        {
            shades[i].color = new Color(0, .025f, .06f, reading ? .64f : hint || !focus ? 0 : .16f);
            shades[i].raycastTarget = reading;
            var edge = edges[i];
            edge.enabled = focus;
            edge.color = Color.Lerp(gold, Color.white, .35f + pulse * .3f);
            float d = i % 2 == 0 ? r : -r;
            Place(edge.rectTransform, c.x + (i < 2 ? d : 0), c.y + (i >= 2 ? d : 0),
                i < 2 ? 2 : 2*r, i < 2 ? 2*r : 2);
        }
        pointer.gameObject.SetActive(focus);
        Place(pointer, c.x, top + (17 + pulse * 5) * scale, 14 * scale, 14 * scale);
    }
}
