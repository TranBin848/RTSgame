using UnityEngine;

public enum Lesson { Town, Select, Gather, Supplies, Build, Train, Research, Night, Wildfang, Ironmaw, Reedhaven, AshenCrown }

[CreateAssetMenu(menuName = "Game/Tutorial sequence")]
public sealed class TutorialSequence : ScriptableObject
{
    public Font Font;
    public Sprite Advisor;
    [Range(.2f, 2)] public float PanSeconds = .85f;
    [System.Serializable]
    public class Step
    {
        public Lesson Id;
        public string Title;
        [TextArea] public string Instructions;
        [Range(3, 15)] public float Zoom;
        public Step(Lesson id, string title, string instructions, float zoom)
        { Id = id; Title = title; Instructions = instructions; Zoom = zoom; }
    }

    internal Step[] ExtraPages(int camps, bool campaign) =>
        campaign ? RivalPages : camps > 0 ? ConquestPages : System.Array.Empty<Step>();

    public Step Page(int index, int camps, bool campaign)
    {
        if (index >= Steps.Length) return ExtraPages(camps, campaign)[index - Steps.Length];
        var step = Steps[index];
        if (campaign)
        {
            return step.Id switch
            {
                Lesson.Town => new Step(step.Id, "Defend and conquer",
                    "Protect your Town Hall and destroy the gates of all four rivals to win. Drag the map or use WASD to explore. Scroll to zoom.", step.Zoom),
                Lesson.Night => new Step(step.Id, "Watch for scouts",
                    "Hostile rivals can ambush your Town Hall after scouting it. Intercept scouts and keep defenders near home. Attacking a neutral rival brings it into the war.", step.Zoom),
                _ => step
            };
        }
        if (camps == 0) return Steps[index];
        return step.Id switch
        {
            Lesson.Town => new Step(step.Id, "Defend and conquer",
                $"Keep your Town Hall standing and destroy all {camps} red outposts to win. Drag the map or use WASD to explore. Scroll to zoom.", step.Zoom),
            Lesson.Night => new Step(step.Id, "Scout by day, defend by night",
                "Send troops into the fog to find gates with red banners. At dusk, recall villagers and guard your Town Hall. Each surviving outpost can send a raid.", step.Zoom),
            _ => step
        };
    }

    static readonly Step[] RivalPages =
    {
        new(Lesson.Wildfang, "Wildfang • Forest • Day 1",
            "+30% damage: Archers vs Spider and Snake, Warriors vs Lizard, Lancers vs Bear. Destroy the Heartwood Cache to cut off fresh supplies.", 8),
        new(Lesson.Ironmaw, "Ironmaw • Mine • Day 5",
            "+30% damage: Warriors vs Thief, Gnome and Gnoll, Lancers vs Troll. Offer peace to delay the scouts. Destroy the Ore Depot to stop resupply.", 8),
        new(Lesson.Reedhaven, "Reedhaven • Garrison • Day 10",
            "+30% damage: Archers vs Paddle Fish and Harpoon Fish, Lancers vs Panda, Monks vs Turtle. Turtle still takes less damage while in its shell.", 8),
        new(Lesson.AshenCrown, "Ashen Crown • Stronghold • Day 15",
            "+30% damage: Monks vs Skull, Spear Sentinel and Shaman, Lancers vs Minotaur. Defend your Town Hall. Reach Siege II (12 techs) and destroy the Relic Shrine.", 8)
    };

    public static readonly Step[] ConquestPages =
    {
        new(Lesson.Night, "Attack an outpost", "Select soldiers and click the gate with red banners to attack. Destroy it before nightfall to cancel its raid. Troops already on the march keep fighting.", 8),
        new(Lesson.Supplies, "Rich resources", "Wood and gold can run out. Click a tree or mine to check its stock. Scout for rich deposits near outposts and build a depot nearby to shorten supply trips.", 8),
        new(Lesson.Night, "Night raids", "Drums signal troops gathering at dusk. The horn signals a raid. At dawn survivors head home. Gate damage lasts until the next day.", 8),
        new(Lesson.Town, "Claim the frontier", "A fallen gate stops recruiting. Clear the remaining guards before moving villagers in. Destroy every gate to win.", 8)
    };

    public Step[] Steps =
    {
        new(Lesson.Town, "Your Town Hall", "This is the heart of your kingdom. Protect it through the night. Drag the map or use WASD to explore, and scroll to zoom.", 5),
        new(Lesson.Select, "Meet your villagers", "Click a villager to select them. A single villager can gather resources or start a building.", 4),
        new(Lesson.Gather, "Gather wood", "With a villager selected, click a tree. Wait for the first chop. If you lose your selection, pick a villager again.", 6),
        new(Lesson.Supplies, "Stock the village", "Trees give wood, mines give gold and sheep provide meat. Workers bring supplies back to storage. Watch the totals on your HUD.", 6),
        new(Lesson.Build, "Build a barracks", "Select one villager. Choose Build Barrack on the action bar and click clear ground near town. Gather more wood or gold if needed.", 8),
        new(Lesson.Train, "Train a defender", "Let your builder finish the barracks. Then choose a warrior on the action bar. Training starts when you can pay the cost.", 7),
        new(Lesson.Research, "Explore technologies", "Press T to open the Tech Tree and unlock three starting technologies for free. Press T or Esc to return.", 8),
        new(Lesson.Night, "Before sunset", "Watch the day clock. Recall villagers before night and position defenders near the Town Hall. Your first day begins when you finish.", 9)
    };
}
