using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Item = LoadingArt.Item;

public static class LoadingArtBuilder
{
    const string Images = "Assets/Game/Images/Tiny Swords/";
    const string Path = "Assets/Game/Resources/LoadingArt.asset";

    [MenuItem("Tools/Game/Rebuild Loading Art")]
    public static void Build()
    {
        var a = ScriptableObject.CreateInstance<LoadingArt>();
        a.Font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Game/Fonts/Ticketing.ttf");
        a.Liquid = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/Resources/ResearchLiquid.shader");
        a.Tiles = Texture("Terrain/Tileset/Tilemap_color1");
        a.Clips = new LoadingArt.Sequence[Enum.GetValues(typeof(Item)).Length];
        void Clip(Item item, string path)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Game/Animations/" + path + ".anim");
            var binding = AnimationUtility.GetObjectReferenceCurveBindings(c).First(b => b.propertyName == "m_Sprite");
            a.Clips[(int)item] = Sequence(AnimationUtility.GetObjectReferenceCurve(c, binding)
                .Select(k => k.value).OfType<Sprite>().ToArray());
        }
        Clip(Item.Tree,"TerrainObjects/Tree1Idle");
        Clip(Item.Sheep,"TerrainObjects/Sheep/SheepGrass");
        Clip(Item.Gold,"TerrainObjects/Gold/GoldStone3");
        Clip(Item.Bush,"Decorations/Bush2Idle");
        Clip(Item.Pawn,"Pawn/PawnIdle");
        Clip(Item.Mine,"Pawn/PawnInteractMine");
        Clip(Item.Chop,"Pawn/PawnInteractChop");
        Clip(Item.Warrior,"Warrior/WarriorAttack1");
        Clip(Item.Lancer,"Lancer/LancerRightAttack");
        Clip(Item.Monk,"Monk/MonkCastSpell");
        Clip(Item.Bolt,"Monk/MonkBoltFlight");
        Clip(Item.Archer,"Archer/ArcherAttack");
        Clip(Item.Skull,"Enemy/Skull/SkullIdle");
        Clip(Item.Gnoll,"Enemy/Gnoll/GnollIdle");
        Clip(Item.Minotaur,"Enemy/MinotaurAttack");
        a.Clips[(int)Item.Shaman] = Sequence(AssetDatabase.LoadAllAssetsAtPath(Images+"Enemy/Shaman/Shaman_Attack.png")
            .OfType<Sprite>().OrderBy(s => s.rect.x).ToArray());
        void Still(Item item,string path)
        {
            var t = Texture(path);
            a.Clips[(int)item] = Measure(new[]{t},new[]{new Rect(0,0,t.width,t.height)});
        }
        Still(Item.Castle,"Buildings/Blue Buildings/Castle");
        Still(Item.Tower,"Buildings/Blue Buildings/Tower/Tower");
        Still(Item.Rock,"Terrain/Decorations/Rocks/Rock2");

        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/ProceduralGame.unity");
        try
        {
            var map = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ProceduralMapAuthoring>(true)).Single();
            using var so = new SerializedObject(map);
            a.Settings = (ProceduralMapSettings)so.FindProperty("m_Settings").objectReferenceValue;
            a.Tree = (GameObject)so.FindProperty("m_TreePrefab").objectReferenceValue;
            a.Sheep = (GameObject)so.FindProperty("m_SheepPrefab").objectReferenceValue;
            var gold = so.FindProperty("m_GoldPrefabs");
            a.Gold = Enumerable.Range(0,gold.arraySize).Select(i => (GameObject)gold.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        var existing = AssetDatabase.LoadAssetAtPath<LoadingArt>(Path);
        if (existing == null) AssetDatabase.CreateAsset(a,Path);
        else
        {
            EditorUtility.CopySerialized(a,existing);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            UnityEngine.Object.DestroyImmediate(a);
        }
    }

    static Texture2D Texture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Images+name+".png");
    static LoadingArt.Sequence Sequence(Sprite[] sprites) =>
        Measure(sprites.Select(s=>s.texture).ToArray(), sprites.Select(s=>s.rect).ToArray());

    // Use a single visible extent for the whole cycle, so swings never move the feet.
    static LoadingArt.Sequence Measure(Texture2D[] textures, Rect[] frames)
    {
        if (frames.Length == 0) throw new InvalidOperationException("Missing loading animation frames");
        int left=int.MaxValue, bottom=int.MaxValue, right=0, top=0;
        foreach (var texture in textures.Distinct())
        {
            var copy = new Texture2D(2,2);
            try
            {
                copy.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(texture)));
                var pixels = copy.GetPixels32();
                for (int i=0;i<frames.Length;i++)
                {
                    if (textures[i]!=texture) continue;
                    var r = frames[i];
                    for(int y=0;y<r.height;y++)
                    for(int x=0;x<r.width;x++)
                    {
                        if(pixels[(int)((r.y+y)*copy.width+r.x+x)].a<32) continue;
                        left=Math.Min(left,x); right=Math.Max(right,x+1);
                        bottom=Math.Min(bottom,y); top=Math.Max(top,y+1);
                    }
                    frames[i]=new Rect(r.x/texture.width,r.y/texture.height,r.width/texture.width,r.height/texture.height);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }
        return new LoadingArt.Sequence { Textures=textures, Frames=frames, Bounds=Rect.MinMaxRect(left,bottom,right,top) };
    }
}
