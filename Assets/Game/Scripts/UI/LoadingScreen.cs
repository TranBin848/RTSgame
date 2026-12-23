using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public sealed class LoadingScreen : MonoBehaviour
{
    public LoadingArt Art;
    public RawImage LiquidBackground;
    public RectTransform Particles, StoryDeck, Fill, Spark;
    public Text Status, Percentage;
    public CanvasGroup Island, ProgressBar;
    [Min(1)] public int MinimumStories = 3, MaximumStories = 4;
    [Tooltip("Approximate time from Play to gameplay for the minimum and maximum story counts.")]
    public Vector2 TargetSeconds = new Vector2(15.2f, 17.8f);
    [Min(.1f)] public float EntranceSeconds = .85f, ExitSeconds = 1.1f;
    [Min(.1f)] public float StorySeconds = 4.5f;
    [Min(.01f)] public float FadeSeconds = .85f;
    public int StoryCount { get; private set; }
    float interval;
    public float Duration => StoryCount * interval;

    public void StartStories(float setupSeconds, float holdSeconds)
    {
        if (!GameFlowMenu.LoadingStories)
        {
            interval = 1f / StoryCount;
            return;
        }
        float fraction = Mathf.InverseLerp(MinimumStories, MaximumStories, StoryCount);
        float remaining = Mathf.Lerp(TargetSeconds.x, TargetSeconds.y, fraction) - setupSeconds - holdSeconds - ExitSeconds;
        // Preserve reading time even when activation takes longer on a slow machine.
        interval = Mathf.Clamp(remaining / StoryCount, Mathf.Min(2.75f, StorySeconds), StorySeconds);
    }

    CanvasGroup group;
    Material liquid;
    LoadingStory[] stories;
    RectTransform[] motes;
    Vector2[] origins;
    float width;
    int first, last = -1;

    public void Initialize()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0;
        group.blocksRaycasts = false;
        liquid = new Material(Art.Liquid);
        LiquidBackground.material = liquid;
        // The backdrop still renders via _Flow while the root group is transparent.
        LiquidBackground.canvasRenderer.cullTransparentMesh = false;
        LiquidBackground.color = Color.white;
        width = Fill.sizeDelta.x;
        stories = StoryDeck.GetComponentsInChildren<LoadingStory>(true);
        if (stories.Length == 0) throw new System.InvalidOperationException("Loading screen needs at least one story.");
        interval = StorySeconds;
        var random = new System.Random();
        first = random.Next(stories.Length);
        int minimum = Mathf.Clamp(MinimumStories, 1, stories.Length);
        StoryCount = random.Next(minimum, Mathf.Clamp(MaximumStories, minimum, stories.Length) + 1);
        foreach (var story in stories) story.Bind(Art);

#if !UNITY_EDITOR
        // Editor Mono can crash during async menu warmup. Let UI.Text populate its atlas there.
        foreach (var label in GetComponentsInChildren<Text>(true))
            if (label.font && label.font.dynamic)
                label.font.RequestCharactersInTexture(label == Status || label == Percentage
                    ? "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,% " : label.text,
                    label.fontSize, label.fontStyle);
#endif

        motes = new RectTransform[Particles.childCount];
        origins = new Vector2[motes.Length];
        for (int i = 0; i < motes.Length; i++)
        {
            motes[i] = (RectTransform)Particles.GetChild(i);
            origins[i] = motes[i].anchoredPosition;
        }
    }

    public void Begin() => group.blocksRaycasts = true;

    int lastAudioPage;
    public void Draw(float age, float elapsed, float alpha, float amount, string message, float exit = 0)
    {
        // ResearchLiquid reads _Flow.y directly, independent of CanvasGroup alpha.
        // Keep it opaque until every illustration and label has disappeared.
        group.alpha = alpha * (1 - Mathf.SmoothStep(0, 1, exit / .4f));
        float backdrop = alpha * (1 - Mathf.SmoothStep(0, 1, (exit - .5f) / .5f));
        float reveal = Mathf.SmoothStep(0, 1, elapsed / .7f);
        Island.alpha = GameFlowMenu.LoadingStories ? reveal : 0;
        ProgressBar.alpha = reveal;
        liquid.SetVector("_Flow", new Vector4(age, backdrop * .4f, 0, 0));
        liquid.SetVector("_Focus", new Vector4(-3, -3, 10, (float)Screen.width / Screen.height));
        // Hold the final illustration through the 100% pause.
        int page = Mathf.Min(Mathf.FloorToInt(elapsed / interval), StoryCount - 1);
        if (page > lastAudioPage && GameFlowMenu.LoadingStories) CrownAudio.Play("Paper", .15f);
        lastAudioPage = page;
        int current = (first + page) % stories.Length;
        int next = (current + 1) % stories.Length;
        float fade = Mathf.Min(FadeSeconds, interval);
        float blend = page == StoryCount - 1 ? 0 :
            Mathf.SmoothStep(0, 1, 1 - (interval - elapsed % interval) / fade);
        for (int i = 0; i < stories.Length; i++)
            stories[i].Draw(age, (i == current ? 1 - blend : 0) + (i == next ? blend : 0));

        for (int i = 0; i < motes.Length; i++)
        {
            Vector2 p = origins[i];
            p.x += 14 * Mathf.Sin(i + age);
            p.y = Mathf.Repeat(p.y + 560 + age * (12 + i % 23), 1120) - 560;
            motes[i].anchoredPosition = p;
        }
        Status.text = message;
        int value = Mathf.FloorToInt(amount * 100);
        if (last != value) { last = value; Percentage.text = value + "%"; }
        Fill.sizeDelta = new Vector2(width * amount, Fill.sizeDelta.y);
        Spark.anchoredPosition = new Vector2(Fill.anchoredPosition.x + width * amount, Spark.anchoredPosition.y);
    }

    void OnDestroy()
    {
        if (liquid) Destroy(liquid);
    }
}
