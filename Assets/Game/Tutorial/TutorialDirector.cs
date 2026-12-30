using UnityEngine;
using RTS.DOTS;

[DefaultExecutionOrder(300)]
public sealed class TutorialDirector : MonoBehaviour
{
    TutorialSequence sequence;
    TutorialSequence.Step[] rivalLessons;
    TutorialPanel panel;
    GameManager game;
    CameraController cameraControl;
    DayNightCycleManager day;
    EnemyWaveManager waves;
    SwarmGameBridge bridge;
    ResourceNodeBase[] resources;
    ResourceNodeBase resource;
    bool scouting;
    Vector3 scoutPoint;
    internal Vector3 SavePosition => started ? home : View.transform.position;
    internal float SaveZoom => started ? homeZoom : View.orthographicSize;
    FogOfWarManager fog;
    SharedCommandButton[] commands;
    Transform target;
    Vector3 home, from;
    float homeZoom, fromZoom, elapsed;
    bool started, success, reading, hints, researchSeen;
    int index = -1;
    float tipUntil;
    int seen;
    int LessonCount => sequence.Steps.Length + rivalLessons.Length;
    bool IsRivalLesson => index >= sequence.Steps.Length;
    Lesson Current => IsRivalLesson ? rivalLessons[index - sequence.Steps.Length].Id : sequence.Steps[index].Id;
    public string Progress => index >= 0 ? Current.ToString() : hints ? "Done" + seen : "";
    Camera View => cameraControl.ViewCamera;

    internal void Initialize(TutorialSequence data, string progress, GameManager manager, CameraController controller,
        DayNightCycleManager clock, EnemyWaveManager enemies, SwarmGameBridge swarm,
        Transform resourceRoot, FogOfWarManager visibility, Canvas hud)
    {
        sequence = data;
        game = manager;
        cameraControl = controller;
        day = clock;
        waves = enemies;
        bridge = swarm;

        fog = visibility;
        index = System.Array.FindIndex(data.Steps, s => s.Id.ToString() == progress);
        rivalLessons = sequence.ExtraPages(0, waves.Campaign);
        if (index < 0)
        {
            int rival = System.Array.FindIndex(rivalLessons, s => s.Id.ToString() == progress);
            if (rival >= 0) index = sequence.Steps.Length + rival;
        }
        hints = progress != null && progress.StartsWith("Done") && int.TryParse(progress.Substring(4), out seen);
        if (index < 0 && !hints) { enabled = false; return; }
        day.TutorialHold = waves.TutorialHold = index >= 0;
        if (index >= 0) resources = resourceRoot.GetComponentsInChildren<ResourceNodeBase>(true);
        panel = new TutorialPanel(transform, data, Next, Skip);
        commands = hud.GetComponentsInChildren<SharedCommandButton>(true);
        bridge.PresentationEvent += OnGameplay;
        bridge.ConstructionStarted += OnBuild;
        bridge.TrainingStarted += OnTrain;
    }

    void OnGameplay(GameplayEvent e)
    {
        if (index >= 0 && Current == Lesson.Gather && e.Kind == GameplayEventKind.Gather
            && e.ResourceType == (int)ResourceType.Wood && e.Amount > 0) success = true;
    }

    void OnBuild(StructureUnit s)
    {
        if (index >= 0 && Current == Lesson.Build && s is Barrack) success = true;
    }

    void OnTrain(ProductionBuilding producer)
    {
        if (index >= 0 && Current == Lesson.Train && producer is Barrack) success = true;
    }

    Transform Building(bool barrack)
    {
        foreach (var s in game.GetPlayerStructures())
            if (s && (barrack ? s is Barrack : s is TownHall)) return s.transform;
        return null;
    }

    Transform Worker()
    {
        if (game.ActiveUnit is WorkerUnit selected && selected.IsSelectable) return selected.transform;
        Transform fallback = null;
        foreach (var u in game.GetFriendlyUnits(true))
            if (u is WorkerUnit worker && worker.IsSelectable)
            {
                if (worker.IsIdleWorker) return worker.transform;
                fallback = worker.transform;
            }
        return fallback;
    }

    Transform Resolve()
    {
        resource = null;
        scouting = false;
        var hall = Building(false);
        if (Current == Lesson.Select) return Worker();
        if (Current == Lesson.Train) return Building(true) ?? hall;
        if (Current == Lesson.Gather || Current == Lesson.Supplies)
        {
            var origin = Worker() ?? hall;
            var type = Current == Lesson.Gather ? ResourceType.Wood : ResourceType.Gold;
            float best = float.MaxValue;
            bool foundExplored = false;
            foreach (var node in resources)
            {
                if (!origin || !node || !node.gameObject.activeInHierarchy || node.ResourceType != type || node.IsClaimed) continue;
                bool explored = fog.IsWorldPositionExplored(node.ClickCenter);
                if (!explored && (foundExplored || type != ResourceType.Wood)) continue;
                float distance = (origin.position - node.transform.position).sqrMagnitude;
                if (explored == foundExplored && distance >= best) continue;
                foundExplored = explored;
                best = distance;
                resource = node;
            }
            if (resource)
            {
                scouting = !foundExplored;
                scoutPoint = Vector3.MoveTowards(resource.transform.position, origin.position, 1.5f);
                return resource.transform;
            }
            return Current == Lesson.Gather ? null : hall;
        }
        return hall;
    }

    void BeginStep()
    {
        if (index >= LessonCount) { Finish(true); return; }
        success = false;
        if (game.ResearchTree)
            game.ResearchTree.TutorialUnlock = Current == Lesson.Research ? UnlockBranches : null;
        elapsed = 0;
        from = View.transform.position;
        fromZoom = View.orthographicSize;
        target = IsRivalLesson ? null : Resolve();
        reading = IsRivalLesson || Current == Lesson.Town || Current == Lesson.Supplies || Current == Lesson.Night;
        game.TutorialReading = reading;
        bridge.Simulation.Paused = reading;
        cameraControl.LockCamera = true;
        game.ResetSelectionGesture();
        ShowStep();
        CrownAudio.Play("Paper");
    }

    void ShowStep()
    {
        var step = sequence.Page(index, waves.Conquest ? waves.CampCount : 0, waves.Campaign);
        string action = reading ? (index == LessonCount - 1 ? "Finish" : "Next") : "Skip step";
        string message = scouting ? "Select a villager and click the marked ground to explore the fog. Once a tree is revealed, click it to gather wood." : step.Instructions;
        bool requireKey = Current == Lesson.Research && game.ResearchTree;
        panel.Show(step.Title, message, $"{index + 1} / {LessonCount}", reading, requireKey ? null : action);
        if (requireKey) panel.SetChoices(null, null);
        else panel.SetChoices(action, "Skip tutorial");
    }

    void UnlockBranches()
    {
        bridge.Gameplay.GrantTutorialRoots();
        success = true;
        game.ResearchTree.TutorialUnlock = null;
    }

    void Next()
    {
        if (index >= 0 && Current == Lesson.Research && game.ResearchTree && !success) return;
        if (index < 0) { tipUntil = 0; panel.Visible(false); return; }
        if (game.IsPlacingStructure) game.CancelBuildProcess();
        bool completed = reading || success || Current == Lesson.Select && game.ActiveUnit is WorkerUnit && game.SelectedUnits.Count == 1
            || Current == Lesson.Build && Building(true);
        if (completed) CrownAudio.Play("LessonDone", .16f);
        index++;
        BeginStep();
    }

    void Skip()
    {
        if (index >= 0 && Current == Lesson.Research && game.ResearchTree && !success) return;
        Finish(false);
    }

    void Finish(bool completed)
    {
        hints = completed;
        index = -1;
        panel.Visible(false);
        game.TutorialReading = day.TutorialHold = waves.TutorialHold = false;
        if (started)
        {
            bridge.Simulation.Paused = false;
            cameraControl.FocusWorldPosition(home);
            View.orthographicSize = homeZoom;
            cameraControl.LockCamera = false;
            started = false;
        }
        if (!completed) CrownAudio.Play("Scroll");
        if (!hints) enabled = false;
    }

    void LateUpdate()
    {
        if (KingdomLoading.Active || Time.timeScale <= 0 || game.SnapshotFenced || game.IsMatchOver)
        { panel.Visible(false); return; }
        if (game.ResearchTree && game.ResearchTree.IsOpen)
        {
            if (hints) researchSeen = true;
            panel.Visible(false);
            return;
        }
        if (index < 0) { ShowHints(); return; }
        if (!started)
        {
            started = true;
            home = View.transform.position;
            homeZoom = View.orthographicSize;
            BeginStep();
        }
        if (success || Current == Lesson.Select && game.ActiveUnit is WorkerUnit && game.SelectedUnits.Count == 1
            || Current == Lesson.Build && Building(true))
        { Next(); return; }

        if (Current == Lesson.Gather && scouting && resource && fog.IsWorldPositionExplored(resource.ClickCenter))
        {
            scouting = false;
            ShowStep();
        }
        if ((Current == Lesson.Select || Current == Lesson.Gather) && (!target || !target.gameObject.activeInHierarchy)
            && Time.frameCount % 30 == 0) target = Resolve();
        Vector3 focus = scouting ? scoutPoint : resource ? resource.ClickCenter : target ? target.position : from;
        panel.Visible(true);
        elapsed += Time.unscaledDeltaTime;
        float t = Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(.1f, sequence.PanSeconds));
        cameraControl.LockCamera = reading || t < 1;
        if (reading) bridge.Simulation.Paused = true;
        if (target && cameraControl.LockCamera)
        {
            cameraControl.FocusWorldPosition(Vector3.Lerp(from, focus, t));
            View.orthographicSize = Mathf.Lerp(fromZoom, cameraControl.ClampGuideZoom(sequence.Steps[index].Zoom), t);
        }

        Vector2? screen = null;
        float radius = 0;
        if (target && target.gameObject.activeInHierarchy && Current != Lesson.Research)
        {
            screen = View.WorldToScreenPoint(focus);
            radius = Screen.height * (scouting ? .48f : target.GetComponent<StructureUnit>() ? 2.2f : 1.1f) / (2 * View.orthographicSize);
        }
        if (Current == Lesson.Build || Current == Lesson.Train)
        {
            if (game.IsPlacingStructure) screen = null;
            else foreach (var button in commands)
            {
                if (!button || !button.isActiveAndEnabled) continue;
                if (Current == Lesson.Build ? button.Action is BuildActionSo build && build.StructureUnitPrefab is Barrack
                    : button.Action is SpawnWarriorActionSO)
                {
                    var rect = (RectTransform)button.transform;
                    var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
                    screen = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                        rect.TransformPoint(rect.rect.center));
                    radius = rect.rect.width * canvas.scaleFactor * .55f;
                    break;
                }
            }
        }
        panel.Draw(screen, radius);
    }

    void ShowHints()
    {
        if (Time.unscaledTime < tipUntil) { panel.Visible(true); panel.Draw(null, 0, true); return; }
        panel.Visible(false);
        if (waves.Conquest && ConquestHint()) return;
        if ((seen & 1) == 0 && day.CurrentPhase == DayNightPhase.Dusk)
            Tip(1, "Sunset", "Recall your villagers and move defenders to the approaches to town.");
        else if ((seen & 2) == 0 && day.CurrentPhase == DayNightPhase.Night)
            Tip(2, "Night watch", "Watch the minimap for attacks. Keep your troops close to the Town Hall.");
        else if ((seen & 4) == 0 && researchSeen)
            Tip(4, "Research", "Follow the connections in the tree. Check prerequisites and costs before choosing an upgrade.");
        else if ((seen & 8) == 0 && game.Meat < 10)
            Tip(8, "Low on meat", "Send a villager to a sheep to replenish your food supply.");
        else if ((seen & 16) == 0 && Time.frameCount % 30 == 0)
            foreach (var s in game.GetPlayerStructures())
                if (s && !s.isUnderConstruction && s.CurrentHealth < s.MaxHealth)
                { Tip(16, "Under attack", "A building has taken damage. Move defenders nearby to protect it."); break; }
    }

    bool ConquestHint()
    {
        if (waves.Campaign) return RivalHint();

        if ((seen & 1) == 0 && day.CurrentPhase == DayNightPhase.Dusk)
            Tip(1, "At dusk", "Recall villagers. Raiders are gathering at surviving gates. Destroy a gate before nightfall to stop its raid.");
        else if ((seen & 2) == 0 && day.CurrentPhase == DayNightPhase.Night)
            Tip(2, "Defend the Town Hall", "Watch the minimap for raiders. Keep defenders near home. At dawn, surviving raiders return to their outposts.");
        else if ((seen & 32) == 0 && waves.RemainingCamps < waves.CampCount)
            GuideTip(32, 3);
        else if ((seen & 64) == 0 && waves.OutpostSpotted)
            GuideTip(64, 0);
        else if ((seen & 128) == 0 && waves.RichNodeSpotted)
            GuideTip(128, 1);
        else if ((seen & 256) == 0 && day.CurrentPhase == DayNightPhase.Day && day.CurrentDay > 1)
            Tip(256, "Counterattack", "Send soldiers back to a damaged gate. Its health stays low, but it recruits fresh guards during the day.");
        else return false;
        return true;
    }

    bool RivalHint()
    {
        if ((seen & 32) == 0 && waves.RemainingCamps < waves.CampCount)
            Tip(32, "Province captured", "Choose one permanent regional bonus when prompted. Destroy the remaining gates to win.");
        else if ((seen & 64) == 0 && waves.OutpostSpotted)
            Tip(64, "Rival outpost", "Attack the supply point to cut off fresh supplies. At the Stronghold, destroy the Relic Shrine and reach Siege II to drop the gate's shield.");
        else if ((seen & 128) == 0 && waves.RichNodeSpotted)
            GuideTip(128, 1);
        else return false;
        return true;
    }

    void GuideTip(int flag, int page)
    {
        var entry = TutorialSequence.ConquestPages[page];
        Tip(flag, entry.Title, entry.Instructions);
    }

    void Tip(int flag, string heading, string message)
    {
        seen |= flag;
        tipUntil = Time.unscaledTime + 8;
        panel.Show(heading, message, "TIP", false, "Got it");
        panel.Draw(null, 0, true);
    }

    void OnDisable()
    {
        if (bridge != null)
        {
            bridge.PresentationEvent -= OnGameplay;
            bridge.ConstructionStarted -= OnBuild;
            bridge.TrainingStarted -= OnTrain;
        }
        if (game && game.ResearchTree) game.ResearchTree.TutorialUnlock = null;
        panel?.Visible(false);
    }
}
