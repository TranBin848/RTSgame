using System.Collections.Generic;
using RTS.DOTS;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Owned by the menu or gameplay scene. No audio state is written into the simulation.
public sealed class CrownAudio : MonoBehaviour
{
    static CrownAudio current;
    readonly Dictionary<string, AudioClip> clips = new();
    readonly Dictionary<string, float> next = new();
    readonly Dictionary<string, AudioClip> alternate = new();
    readonly HashSet<string> secondTake = new();
    readonly AudioSource[] effects = new AudioSource[12];
    AudioSource music, study, ambience, accent, alert, raidAlert;
    readonly Vector3?[] worldPositions = new Vector3?[12];
    AudioSource phaseSignal;
    Transform treeRoot;
    Camera view;
    DayNightCycleManager clock;
    string track;
    bool finished;
    int variation;
    float nextStep;
    Selectable hover;

    public static void Attach(GameObject owner,
        DayNightCycleManager cycle = null, Camera camera = null)
    {
        if (owner.scene.name != "MainMenu" && owner.scene.name != "ProceduralGame") return;
        if (current != null && current.gameObject.scene == owner.scene) return;
        current = owner.AddComponent<CrownAudio>();
        current.clock = cycle;
        current.view = camera;
    }

    AudioSource Source(bool loop = false)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0;
        source.volume = 0;
        return source;
    }

    void Awake()
    {
        foreach (var clip in Resources.LoadAll<AudioClip>("CrownAudio")) clips[clip.name] = clip;
        foreach (var pair in clips)
            if (clips.TryGetValue(pair.Key + "B", out var other)) alternate[pair.Key] = other;
        music = Source(true);
        study = Source(true);
        ambience = Source(true);
        accent = Source();
        alert = Source();
        raidAlert = Source();
        for (int i = 0; i < effects.Length; i++) effects[i] = Source();
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    void StartTrack(AudioSource source, string cue)
    {
        source.Stop();
        source.volume = 0;
        if (cue == null || !clips.TryGetValue(cue, out var clip)) return;
        source.clip = clip;
        source.Play();
    }

    void Update()
    {
        UpdateInterface();
        UpdateWorldSources();
        if (finished) return;
        string wanted = clock == null ? "Menu" : clock.CurrentPhase switch
        {
            DayNightPhase.Day => "Day",
            DayNightPhase.Dusk => "Dusk",
            _ => "Night"
        };
        bool studying = treeRoot != null;
        bool duck = KingdomLoading.Active || Time.timeScale == 0;
        float delta = Time.unscaledDeltaTime;
        // Keep the phase track running silently so closing the tree resumes in place.
        if (studying && !study.isPlaying) StartTrack(study, "SkillTree");
        // SkillTree RMS is 0.032 versus 0.157 for Day. Match their playback levels.
        const float studyGain = .78f;
        study.volume = Mathf.MoveTowards(study.volume, studying ? studyGain : 0, delta * studyGain * 2);
        if (!studying && study.isPlaying && study.volume <= .001f) study.Stop();
        if (track != wanted && music.volume <= .001f)
        {
            if (track == "Night" && wanted == "Day")
            {
                Play("Retreat", .12f);
                Play("Relief", .19f);
            }
            track = wanted;
            StartTrack(music, track);
            StartTrack(ambience, track == "Menu" ? null : track == "Day" ? "Forest" : "Dark");
            accent.Stop();
        }
        float gain = wanted != track || studying ? 0 : duck ? .28f : 1;
        music.volume = Mathf.MoveTowards(music.volume, gain * (accent.isPlaying ? .045f : .16f), delta * .32f);
        ambience.volume = Mathf.MoveTowards(ambience.volume, gain * .09f, delta * .22f);
        accent.volume = gain * .16f;
    }

    public static void OpenTree(Transform overlay)
    {
        if (current == null || current.finished) return;
        current.treeRoot = overlay;
        // Stop existing one-shots too. Muted cues must not resume when the panel closes.
        foreach (var source in current.effects) source.Stop();
        current.alert.Stop();
        current.raidAlert.Stop();
        current.accent.Stop();
        if (current.phaseSignal != null) current.phaseSignal.Stop();
        current.music.volume = current.ambience.volume = 0;
        TreeButton("Scroll", .14f);
        TreeButton("Magic", .12f);
    }

    public static void CloseTree(Transform overlay)
    {
        if (current != null && current.treeRoot == overlay) current.treeRoot = null;
    }

    public static void TreeButton(string cue, float volume = .22f)
    {
        if (current != null && current.treeRoot != null) current.Emit(cue, volume, .12f, 1, 0);
    }

    public static void PlayPhaseSignal(AudioSource source)
    {
        if (current != null)
        {
            if (current.treeRoot != null) return;
            current.phaseSignal = source;
        }
        source.PlayOneShot(source.clip, GameFlowMenu.AlertVolume);
    }

    void UpdateInterface()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Play("Cancel");
        var system = EventSystem.current;
        if (system == null || !system.IsPointerOverGameObject()) { hover = null; return; }
        if (Input.GetAxisRaw("Mouse X") == 0 && Input.GetAxisRaw("Mouse Y") == 0 && !Input.GetMouseButtonDown(0)) return;
        pointer ??= new PointerEventData(system);
        pointer.position = Input.mousePosition;
        system.RaycastAll(pointer, hits);
        var item = hits.Count == 0 ? null : hits[0].gameObject.GetComponentInParent<Selectable>();
        hits.Clear();
        if (treeRoot != null && item != null && !item.transform.IsChildOf(treeRoot)) item = null;
        if (treeRoot != null && item is ResearchTreeNodeButton)
        {
            if (Input.GetMouseButtonDown(0) && !item.IsInteractable()) Emit("Deny", .18f, .12f, 1, 0);
            else if (item != hover && item.IsInteractable()) Emit("Click", .055f, .10f, 1.18f, 0);
            hover = item;
            return;
        }
        if (item != null && Input.GetMouseButtonDown(0))
        {
            string id = item.name.ToLowerInvariant();
            string cue = !item.IsInteractable() ? "Deny" :
                id.Contains("cancel") || id.Contains("back") || id.Contains("close") ? "Cancel" :
                id.Contains("random") || id.Contains("dice") ? "Dice" :
                id.Contains("save") || id.Contains("load") ? "Quill" :
                item is Toggle ? "Splash" : "Click";
            Emit(cue, .24f, .12f, 1, 0);
        }
        else if (item != null && item != hover && item.IsInteractable()) Emit("Click", .075f, .1f, 1.22f, 0);
        else if (item is Slider && Input.GetMouseButton(0)) Emit("Click", .06f, .11f, 1, 0);
        hover = item;
    }

    PointerEventData pointer;
    readonly List<RaycastResult> hits = new();

    public static void EndMatch(bool victory, bool conquest = false)
    {
        if (current == null || current.finished) return;
        current.finished = true;
        current.treeRoot = null;
        current.music.Stop();
        current.study.Stop();
        current.ambience.Stop();
        current.accent.Stop();
        current.raidAlert.Stop();
        if (victory && conquest)
        {
            Play("LastKeep", .28f);
            current.Emit("Victory", .33f, .12f, 1, 0, .75f);
        }
        else Play(victory ? "Victory" : "Defeat", .33f);
    }

    public static void Play(string cue, float volume = .22f, float interval = .12f, float pitch = 1)
    {
        if (current != null && (current.treeRoot == null || cue == "RaidHorn")) current.Emit(cue, volume, interval, pitch, 0);
    }

    public static void World(string cue, Vector3 position, float volume = .17f, float interval = .18f, float pitch = 1)
    {
        if (current == null || current.treeRoot != null || !InView(position, out float pan)) return;
        current.Emit(cue, volume, interval, pitch, pan, position: position);
    }

    void UpdateWorldSources()
    {
        for (int i = 0; i < effects.Length; i++)
        {
            if (worldPositions[i] is not Vector3 position) continue;
            if (!effects[i].isPlaying || !InView(position, out float pan))
            {
                effects[i].Stop();
                worldPositions[i] = null;
                continue;
            }
            effects[i].panStereo = pan;
        }
    }

    internal static bool InView(Vector3 position, out float pan)
    {
        pan = 0;
        if (current == null || current.view == null || current.finished || Time.timeScale <= 0 || KingdomLoading.Active) return false;
        var point = current.view.WorldToViewportPoint(position);
        pan = point.x - .5f;
        return point.z > 0 && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1;
    }

    void Emit(string cue, float volume, float interval, float pitch, float pan, float delay = 0, bool actionImpact = false, Vector3? position = null)
    {
        if (!clips.TryGetValue(cue, out var clip)) return;
        float now = Time.unscaledTime;
        if (next.TryGetValue(cue, out var until) && now < until) return;
        AudioSource source = null;
        if (cue == "RaidHorn") source = raidAlert;
        else if (cue is "Alarm" or "Victory" or "Defeat") source = alert;
        else
        {
            const int reserved = 4;
            int first = actionImpact ? effects.Length - reserved : 0;
            int count = actionImpact ? effects.Length : effects.Length - reserved;
            for (int slot = 0; slot < count; slot++)
            {
                int index = (first + slot) % effects.Length;
                var candidate = effects[index];
                if (candidate.isPlaying) continue;
                worldPositions[index] = position;
                source = candidate;
                break;
            }
        }
        if (source == null) return;
        next[cue] = now + interval;
        if (alternate.TryGetValue(cue, out var other) && !secondTake.Add(cue))
        {
            clip = other;
            secondTake.Remove(cue);
        }
        source.clip = clip;
        source.volume = volume * .8f;
        source.panStereo = pan;
        source.pitch = clip.length < 2 ? pitch * (.96f + .04f * (variation++ % 3)) : pitch;
        if (delay > 0) source.PlayDelayed(delay);
        else source.Play();
        if (cue == "Minotaur" && track == "Night" && !accent.isPlaying) StartTrack(accent, "Boss");
    }

    internal static void AttackImpact(GameplayAttackCue cue, Vector3 position)
    {
        string clip = cue switch
        {
            GameplayAttackCue.SwordFollowup => "SwordB",
            GameplayAttackCue.Spear => "Spear",
            GameplayAttackCue.Bow => "Bow",
            GameplayAttackCue.Magic => "Magic",
            _ => "Sword"
        };
        ActionImpact(clip, position, .25f);
    }

    internal static void GatherImpact(ResourceType type, Vector3 position)
    {
        string clip = type switch
        {
            ResourceType.Wood => "Chop",
            ResourceType.Gold => "Mine",
            _ => "Knife"
        };
        ActionImpact(clip, position, type == ResourceType.Meat ? .34f : .32f);
    }

    static void ActionImpact(string clip, Vector3 position, float volume)
    {
        if (current == null || current.treeRoot != null || !InView(position, out float pan)) return;
        current.Emit(clip, volume, .08f, 1, pan, actionImpact: true, position: position);
    }

    public static void Actor(Unit unit, in GameplayActor actor, bool hit, bool dead, bool attackStarted)
    {
        if (current == null || current.treeRoot != null) return;
        bool structure = actor.Kind is GameplayKind.Building or GameplayKind.Tower or GameplayKind.TownHall;
        if (hit && unit is TownHall) Play("Alarm", .4f, 6);
        if (hit)
        {
            string cue = structure ? (dead ? "Collapse" : "Damage") : (dead ? "Death" : "Hurt");
            World(actor.Kind == GameplayKind.Sheep ? "Sheep" : cue, unit.transform.position);
            if (structure && dead) World("Rubble", unit.transform.position);
        }
        if (dead) return;
        if (attackStarted && (actor.HasPhantoms || actor.Rushing || actor.Enraged != 0))
            World("Wind", unit.transform.position);
        if (Time.time < current.nextStep || actor.State is not (GameplayState.Moving or GameplayState.Building)) return;
        if (actor.State == GameplayState.Moving && actor.WalkSpeed < .1f) return;
        World(actor.State == GameplayState.Building ? "Build" : "Step", unit.transform.position, .09f, .34f);
        current.nextStep = Time.time + .08f;
    }
}
