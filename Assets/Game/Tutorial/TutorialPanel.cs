using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Screen pixels for the spotlight, reference units for the card.
internal sealed class TutorialPanel
{
    readonly TutorialSequence data;
    readonly RectTransform root, card, pointer;
    readonly Image[] shades = new Image[4];
    readonly Image[] edges = new Image[4];
    readonly Text title, body, count, forward;
    readonly Button next;
    readonly CanvasGroup group;
    readonly Color gold = new Color32(255, 208, 116, 255);
    readonly Color ink = new Color32(14, 28, 39, 255);
    readonly Color paper = new Color32(255, 241, 212, 255);
    float age;
    string message;
    bool reading;

    public TutorialPanel(Transform owner, TutorialSequence sequence, UnityAction advance, UnityAction skip, bool review = false)
    {
        data = sequence;
        root = new GameObject("First day", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<RectTransform>();
        // Keep a separate root canvas even when the menu lives below another Canvas.
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject, owner.gameObject.scene);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = review ? 4100 : 3200;
        for (int i = 0; i < 4; i++) shades[i] = Box(root, "Shade", Color.clear);
        for (int i = 0; i < 4; i++) edges[i] = Box(root, "Focus", gold);
        pointer = Box(root, "Marker", gold).rectTransform;
        pointer.localRotation = Quaternion.Euler(0, 0, 45);
        card = Box(root, "Advisor", gold).rectTransform;
        card.sizeDelta = new Vector2(716, 166);
        group = card.gameObject.AddComponent<CanvasGroup>();
        var face = Box(card, "Face", ink);
        face.rectTransform.sizeDelta = new Vector2(710, 160);
        face.raycastTarget = true;
        face.gameObject.AddComponent<Button>().onClick.AddListener(() => age = 10);
        var portrait = Box(card, "Portrait", Color.white);
        portrait.sprite = data.Advisor;
        portrait.preserveAspect = true;
        portrait.enabled = data.Advisor;
        Place(portrait.rectTransform, -295, 20, 86, 86);
        title = Label(card, 28, gold, -35, 54, 416, 34);
        count = Label(card, 21, paper, 274, 54, 110, 30);
        count.alignment = TextAnchor.MiddleRight;
        body = Label(card, 22, paper, 49, 3, 584, 72);
        body.resizeTextForBestFit = true;
        body.resizeTextMinSize = 16;
        body.resizeTextMaxSize = 22;
        ButtonAt(review ? "Close" : "Skip tutorial", -270, skip, false);
        next = ButtonAt("Next", 265, advance, true);
        forward = next.GetComponentInChildren<Text>();
        Visible(false);
    }

    static Image Box(RectTransform parent, string name, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static void Place(RectTransform item, float x, float y, float w, float h)
    {
        item.anchoredPosition = new Vector2(x, y);
        item.sizeDelta = new Vector2(w, h);
    }

    Text Label(RectTransform parent, int size, Color color, float x, float y, float width, float height)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(parent, false);
        label.font = data.Font;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleLeft;
        label.color = color;
        label.raycastTarget = false;
        Place(label.rectTransform, x, y, width, height);
        return label;
    }

    Button ButtonAt(string caption, float x, UnityAction action, bool primary)
    {
        var bg = Box(card, caption, primary ? gold : new Color32(39, 58, 71, 255));
        Place(bg.rectTransform, x, -54, 150, 38);
        bg.raycastTarget = true;
        var button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(action);
        var label = Label(bg.rectTransform, 21, primary ? ink : paper, 0, 0, 148, 36);
        label.text = caption;
        label.alignment = TextAnchor.MiddleCenter;
        return button;
    }

    public void Visible(bool show)
    {
        if (root && root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
    }

    public void Show(string heading, string text, string progress, bool modal, string action)
    {
        title.text = heading;
        count.text = progress;
        message = text;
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
        int length = Mathf.Min(message.Length, (int)(age * 75));
        if (body.text.Length != length || length == message.Length && body.text != message)
            body.text = message.Substring(0, length);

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
