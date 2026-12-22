using UnityEngine;

public enum Lesson { Town, Select, Gather, Supplies, Build, Train, Research, Night }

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

    public Step[] Steps =
    {
        new(Lesson.Town, "Your Town Hall", "This is the heart of your kingdom. Protect it through the night. Drag the map or use WASD to explore, and scroll to zoom.", 5),
        new(Lesson.Select, "Meet your villagers", "Click a villager to select them. A single villager can gather resources or start a building.", 4),
        new(Lesson.Gather, "Gather wood", "With a villager selected, click a tree. Wait for the first chop. If you lose your selection, pick a villager again.", 6),
        new(Lesson.Supplies, "Stock the village", "Trees give wood, mines give gold and sheep provide meat. Workers bring supplies back to storage. Watch the totals on your HUD.", 6),
        new(Lesson.Build, "Build a barracks", "Select one villager. Choose Build Barrack on the action bar and click clear ground near town. Gather more wood or gold if needed.", 8),
        new(Lesson.Train, "Train a defender", "Let your builder finish the barracks. Then choose a warrior on the action bar. Training starts when you can pay the cost.", 7),
        new(Lesson.Research, "Explore technologies", "Press T to open the technology tree. Inspect a branch, then close it with Esc or T to return.", 8),
        new(Lesson.Night, "Before sunset", "Watch the day clock. Recall villagers before night and position defenders near the Town Hall. Your first day begins when you finish.", 9)
    };
}
