using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GameFlowMenu
{
    EnemyBestiary m_Bestiary;
    bool m_ReturnToPause;
    float m_BeforeBookTimeScale;

    internal void InitializeBestiary(EnemyWaveManager waves)
    {
        m_Bestiary = new EnemyBestiary((RectTransform)transform, m_PausePanel.transform, waves,
            Resources.Load<TutorialSequence>("FirstDay").Font, OpenBestiary, CloseBestiary);
    }

    void OpenBestiary()
    {
        if (m_Bestiary.Visible || m_Dialog || SaveOperationBlocksNavigation || m_Match?.IsMatchOver == true) return;
        m_ReturnToPause = m_PausePanel.activeSelf;
        m_BeforeBookTimeScale = Time.timeScale;
        Time.timeScale = 0;
        // MenuBloom draws active button rims on its own canvas above the menu.
        m_PausePanel.SetActive(false);
        if (m_PauseButton) m_PauseButton.SetActive(false);
        CrownAudio.Play("Paper", .16f);
        m_Bestiary.Show();
    }

    void CloseBestiary()
    {
        m_Bestiary.Hide();
        m_PausePanel.SetActive(m_ReturnToPause);
        Time.timeScale = m_BeforeBookTimeScale;
        RefreshPauseButton();
    }

    bool UpdateBestiary()
    {
        if (m_Bestiary == null) return false;
        bool shortcut = Input.GetKeyDown(KeyCode.B);
        bool live = !m_Dialog && !m_OptionsPanel.activeSelf && m_ReviewPage < 0 &&
            m_Match?.IsMatchOver == false && m_ResearchTree?.BlocksGameplayInput != true &&
            !SaveOperationBlocksNavigation && !ProceduralMapRuntime.IsCompositionBlocked;
        m_Bestiary.Tick(live && Time.timeScale > 0 && !m_PausePanel.activeSelf);
        if (m_Bestiary.Visible)
        {
            if (m_Match?.IsMatchOver == true) m_Bestiary.Hide();
            else if (live && (shortcut || Input.GetKeyDown(KeyCode.Escape))) CloseBestiary();
            return true;
        }
        if (!live || !shortcut || (Time.timeScale <= 0 && !m_PausePanel.activeSelf)) return false;
        OpenBestiary();
        return true;
    }

    sealed class EnemyBestiary
    {
        // Stable bit positions follow TacticalNightPlan.PrefabSlot, independent of display order.
        const string ProgressKey = "RTS.Bestiary.Seen.v1";
        static readonly int[] Order = { 0, 2, 1, 3, 4 };
        static readonly string[] Names = { "Skull", "Gnoll", "Spear Sentinel", "Shaman", "Minotaur" };
        static readonly string[] Roles = { "Melee", "Ranged", "Sweep", "Area damage", "Boss" };
        static readonly string[] Advice = {
            "Hold the front with Warriors. Let Archers fire from behind them.",
            "Close the gap with melee troops before it wears down your front line.",
            "Avoid grouping in front of its spear. Attack from the sides.",
            "Spread out to limit splash damage. Focus fire on the caster.",
            "Move away from the hammer wind-up. Its sweep knocks back troops in front."
        };
        readonly Color slate = new Color32(34, 54, 65, 255), muted = new Color32(151, 177, 182, 255);
        readonly EnemyWaveManager waves;
        readonly Font font;
        readonly RectTransform canvas, page, toast;
        readonly Image shade, portrait, toastPortrait;
        readonly Text count, heading, stats, advice, toastTitle, toastHint;
        readonly Image[] frames = new Image[5], icons = new Image[5];
        readonly Text[] captions = new Text[5];
        readonly Queue<int> pending = new();
        int seen, selected;
        float remaining;
        public bool Visible => shade.gameObject.activeSelf;

        public EnemyBestiary(RectTransform canvas, Transform pause, EnemyWaveManager waves,
            Font font, UnityEngine.Events.UnityAction open, UnityEngine.Events.UnityAction close)
        {
            this.canvas = canvas;
            this.font = font;
            this.waves = waves;
            seen = PlayerPrefs.GetInt(ProgressKey, 0);
            var entry = Box(pause, "Bestiary", Ink, 188, 16, 162, 48);
            entry.rectTransform.anchorMin = entry.rectTransform.anchorMax = entry.rectTransform.pivot = Vector2.zero;
            Label(entry.transform, "Bestiary  [B]", 24, Gold, 0, 0, 160, 44);
            Click(entry, open);

            toast = Box(canvas, "New enemy", Gold, 0, 0, 410, 148).rectTransform;
            toast.anchorMin = toast.anchorMax = toast.pivot = new Vector2(1, .5f);
            toast.anchoredPosition = new Vector2(-24, 0);
            Box(toast, "Face", Ink, 0, 0, 404, 142);
            toastPortrait = Box(toast, "Enemy", Color.white, -152, 0, 164, 164);
            Label(toast, "NEW ENEMY    /    B   Bestiary", 18, Gold, 48, 50, 298, 26, true);
            toastTitle = Label(toast, "", 28, Ivory, 48, 20, 298, 34, true);
            toastHint = Label(toast, "", 19, muted, 48, -30, 298, 66, true);
            toast.gameObject.SetActive(false);

            shade = Box(canvas, "Bestiary overlay", new Color(0, .025f, .05f, .82f), 0, 0, 0, 0);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.raycastTarget = true;
            page = Box(shade.transform, "Bestiary", Gold, 0, 0, 900, 548).rectTransform;
            Box(page, "Paper", Ink, 0, 0, 894, 542);
            Label(page, "BESTIARY", 40, Gold, -278, 222, 270, 58, true);
            count = Label(page, "", 23, muted, 60, 220, 320, 38);
            var exit = Box(page, "Close", slate, 343, 220, 144, 46);
            Label(exit.transform, "Close   Esc", 22, Ivory, 0, 0, 144, 42);
            Click(exit, close);
            for (int i = 0; i < Order.Length; i++)
            {
                int slot = Order[i];
                var frame = frames[slot] = Box(page, "Entry", slate, (i - 2) * 168, 90, 156, 170);
                Box(frame.transform, "Tile", new Color32(50, 73, 85, 255), 0, 0, 150, 164);
                icons[slot] = Box(frame.transform, "Portrait", Color.white, 0, 17, 200, 200);
                SetPortrait(icons[slot], slot, new Vector2(0, 17));
                captions[slot] = Label(frame.transform, "", 21, Ivory, 0, -56, 150, 40);
                Click(frame, () => Select(slot));
            }
            Box(page, "Detail", slate, 0, -129, 828, 220);
            portrait = Box(page, "Illustration", Color.white, -293, -128, 328, 328);
            heading = Label(page, "", 34, Gold, 110, -66, 534, 48, true);
            stats = Label(page, "", 23, muted, 110, -113, 534, 38, true);
            advice = Label(page, "", 24, Ivory, 110, -177, 534, 92, true);
            Hide();
            waves.Spawned += Discover;
        }

        public void Dispose()
        {
            waves.Spawned -= Discover;
        }
        void SetPortrait(Image image, int slot, Vector2 center)
        {
            image.sprite = waves.TacticalPlan.PrefabForSlot(slot).GetComponentInChildren<SpriteRenderer>(true).sprite;
            // The idle frames include transparent space for weapons and attack animations.
            var offset = slot switch
            {
                2 => new Vector2(.008f, -.059f),
                4 => new Vector2(.088f, -.033f),
                _ => Vector2.zero
            };
            image.rectTransform.anchoredPosition = center + offset * image.rectTransform.sizeDelta.x;
        }
        bool Known(int slot) => (seen & (1 << slot)) != 0;

        void Discover(EnemyWaveManager.WaveSpawnRecord spawn)
        {
            int slot = spawn.PrefabSlot;
            if (slot < 0 || slot >= Names.Length || Known(slot)) return;
            seen |= 1 << slot;
            PlayerPrefs.SetInt(ProgressKey, seen);
            pending.Enqueue(slot);
        }

        public void Show()
        {
            shade.gameObject.SetActive(true);
            shade.transform.SetAsLastSibling();
            int total = 0;
            foreach (int slot in Order)
            {
                bool known = Known(slot);
                if (known) total++;
                icons[slot].color = known ? Color.white : Color.black;
                captions[slot].text = known ? Names[slot] : "?";
            }
            count.text = $"{total} / {Order.Length} discovered";
            Select(selected);
        }

        public void Hide() => shade.gameObject.SetActive(false);

        void Select(int slot)
        {
            if (selected != slot) CrownAudio.Play("Scroll", .12f);
            selected = slot;
            foreach (int i in Order) frames[i].color = i == slot ? Gold : slate;
            SetPortrait(portrait, slot, new Vector2(-293, -128));
            portrait.color = icons[slot].color;
            heading.text = captions[slot].text;
            if (!Known(slot))
            {
                stats.text = "Undiscovered";
                advice.text = "Encounter this enemy during a night attack to reveal its entry.";
                return;
            }
            var unit = waves.TacticalPlan.PrefabForSlot(slot).GetComponent<EnemyUnit>();
            stats.text = $"{Roles[slot]}     /     {unit.MaxHealth} HP     /     {unit.AttackDamage} damage";
            advice.text = Advice[slot];
        }

        public void Tick(bool live)
        {
            if (Visible) page.localScale = Vector3.one * Mathf.Min(1, canvas.rect.width / 940, canvas.rect.height / 588);
            if (live && remaining <= 0 && pending.Count > 0)
            {
                selected = pending.Dequeue();
                CrownAudio.Play("Discovery", .16f);
                SetPortrait(toastPortrait, selected, new Vector2(-152, 0));
                toastTitle.text = Names[selected] + "  /  " + Roles[selected];
                toastHint.text = Advice[selected];
                toast.SetAsLastSibling();
                remaining = 6;
            }
            bool show = live && remaining > 0;
            if (toast.gameObject.activeSelf != show) toast.gameObject.SetActive(show);
            if (!show) return;
            toast.localScale = Vector3.one * Mathf.Min(1, canvas.rect.width / 1150);
            remaining -= Time.unscaledDeltaTime;
        }

        static Image Box(Transform parent, string name, Color color, float x, float y, float w, float h)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.rectTransform.anchoredPosition = new Vector2(x, y);
            image.rectTransform.sizeDelta = new Vector2(w, h);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        Text Label(Transform parent, string value, int size, Color color, float x, float y, float w, float h, bool left = false)
        {
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.rectTransform.anchoredPosition = new Vector2(x, y);
            label.rectTransform.sizeDelta = new Vector2(w, h);
            label.font = font;
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = size;
            label.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        static void Click(Image image, UnityEngine.Events.UnityAction action)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
        }
    }
}
