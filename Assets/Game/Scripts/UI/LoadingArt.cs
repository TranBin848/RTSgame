using UnityEngine;

public sealed class LoadingArt : ScriptableObject
{
    public enum Item { Tree, Sheep, Gold, Bush, Pawn, Mine, Chop, Warrior, Lancer, Monk, Bolt,
        Archer, Skull, Gnoll, Minotaur, Shaman, Castle, Tower, Rock }

    [System.Serializable]
    public class Sequence
    {
        public Texture2D[] Textures;
        public Rect[] Frames;
        public Rect Bounds;
    }

    public Font Font;
    public Shader Liquid;
    public Texture2D Tiles;
    public Sequence[] Clips;
    public ProceduralMapSettings Settings;
    public GameObject Tree, Sheep;
    public GameObject[] Gold;
}
