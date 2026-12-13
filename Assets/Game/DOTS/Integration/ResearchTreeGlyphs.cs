#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Small pixel-art silhouettes on a 24-pixel grid. All coordinates are local to the icon.
public sealed partial class ResearchTreePanel
{
    // Update existing textures in place to preserve prefab references and custom icons.
    [MenuItem("RTS/Progression/Refresh Default Skill Icons")]
    static void RefreshDefaultIcons()
    {
        const string path = "Assets/Game/Prefabs/UI/SkillIcons.asset";
        var tree = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/UI/ResearchTree.prefab");
        foreach (var view in tree.GetComponentsInChildren<SkillNodeView>(true))
        {
            var sprite = view.Icon.sprite;
            if (!sprite || AssetDatabase.GetAssetPath(sprite) != path || sprite.name != view.TechnologyId) continue;
            DrawGlyph(view.TechnologyId, view.BranchColor, sprite.texture);
            EditorUtility.SetDirty(sprite.texture);
        }
        AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(path));
    }

    static void DrawGlyph(string id, Color tint, Texture2D texture)
    {
        if (RTS.DOTS.EvolutionTree.Find(id) == 0) return;
        const int size = 24;
        var pixels = new Color32[size * size];
        Color32 white = Color.Lerp(tint, Color.white, .83f);
        Color32 accent = Color.Lerp(tint, Color.white, .14f);
        Color32 gold = new Color32(255, 204, 87, 255);
        void Dot(int x, int y, Color32 color)
        {
            if (x >= 0 && x < size && y >= 0 && y < size) pixels[y * size + x] = color;
        }
        void Line(int x, int y, int u, int v, Color32 color)
        {
            int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(u-x), Mathf.Abs(v-y)));
            for (int k = 0; k <= steps; k++)
            {
                int a = Mathf.RoundToInt(Mathf.Lerp(x,u,(float)k/steps));
                int b = Mathf.RoundToInt(Mathf.Lerp(y,v,(float)k/steps));
                Dot(a,b,color); Dot(a+1,b,color); Dot(a,b+1,color);
            }
        }
        void Ring(int x, int y, int radius, Color32 color)
        {
            for (int i = -radius; i <= radius; i++)
            for (int j = -radius; j <= radius; j++)
                if (Mathf.Abs(Mathf.Sqrt(i*i+j*j)-radius) < .88f) Dot(x+i,y+j,color);
        }
        void Arrow(int x, int y, int u, int v)
        {
            Line(x,y,u,v,white);
            var dir = new Vector2(u-x,v-y).normalized;
            foreach (int side in new[] { -1, 1 })
                Line(u,v,u-Mathf.RoundToInt(4*dir.x+3*side*dir.y),v-Mathf.RoundToInt(4*dir.y-3*side*dir.x),accent);
        }
        void Rays(int count, float radius)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2 * Mathf.PI / count;
                int X(float r) => 11 + Mathf.RoundToInt(r*Mathf.Cos(angle));
                int Y(float r) => 11 + Mathf.RoundToInt(r*Mathf.Sin(angle));
                Line(X(radius),Y(radius),X(10),Y(10),i % 2 == 0 ? white : accent);
            }
        }
        void Sword()
        {
            Line(3,3,19,19,white); Line(7,8,17,19,accent); Line(4,10,10,4,gold);
        }
        void Crown()
        {
            Line(4,6,18,6,white);
            Line(4,9,2,17,gold); Line(2,17,7,12,gold);
            Line(7,12,11,20,gold); Line(11,20,15,12,gold);
            Line(15,12,20,17,gold); Line(20,17,18,9,gold);
        }
        switch (id)
        {
            case "triple_shot": Arrow(11,2,2,16); Arrow(11,2,11,21); Arrow(11,2,20,16); break;
            case "piercing_arrow": Ring(11,11,6,accent); Arrow(2,2,20,20); break;
            case "ricochet": Line(2,4,7,18,white); Arrow(7,18,20,7); break;
            case "explosive_arrow": Rays(8,7); Ring(11,11,4,gold); Arrow(1,1,12,12); break;
            case "arrow_rain": for (int i=0;i<3;i++) Arrow(7+i*7,20,2+i*7,3); break;
            case "arcane_split": for (int i=0;i<3;i++) { Line(11,2,3+i*8,15,accent); Ring(3+i*8,17,3,white); } break;
            case "chain_magic": Ring(5,6,4,white); Ring(11,11,5,accent); Ring(18,17,4,white); break;
            case "arcane_giant": Ring(11,11,9,accent); Ring(11,11,6,white); Line(8,13,12,16,gold); break;
            case "gravity_orb": Ring(11,11,5,white); Arrow(1,21,7,15); Arrow(21,1,15,7); break;
            case "magic_nova": Rays(8,5); Ring(11,11,3,gold); break;
            case "titan_blood": Ring(11,8,6,accent); Line(5,10,11,21,white); Line(17,10,11,21,white); Line(9,6,9,9,gold); break;
            case "wide_slash": Sword(); Line(2,18,9,21,accent); Line(9,21,17,21,accent); break;
            case "blade_wave": for (int i=0;i<3;i++) { Line(2+i*6,4,8+i*6,11,white); Line(8+i*6,11,2+i*6,18,accent); } break;
            case "earth_splitter": Line(11,7,11,21,white); Line(6,16,16,16,gold); Line(2,8,8,4,accent); Line(14,4,20,8,accent); break;
            case "berserker": Sword(); Line(2,20,20,2,white); Line(13,4,20,11,gold); break;
            case "giant_spear": Arrow(1,1,21,21); Line(11,16,16,11,gold); break;
            case "skewer": Arrow(1,11,21,11); Line(6,6,6,16,gold); Line(11,6,11,16,gold); break;
            case "phantom_spear": for (int i=0;i<3;i++) Arrow(1,5+i*6,20,5+i*6); break;
            case "impaling_charge": Arrow(1,11,21,11); Line(4,6,12,6,accent); Line(4,16,12,16,accent); break;
            case "shockwave": Ring(11,11,9,accent); Ring(11,11,4,white); Arrow(11,11,21,11); break;
            case "twin_turret": Arrow(6,3,6,20); Arrow(16,3,16,20); Line(3,3,19,3,gold); break;
            case "giant_ballista": Line(3,7,11,16,gold); Line(11,16,19,7,gold); Arrow(11,2,11,21); break;
            case "frost_tower": Rays(6,0); Ring(11,11,6,white); break;
            case "thunder_tower": Line(15,21,6,10,white); Line(6,10,16,12,gold); Line(16,12,7,1,white); break;
            case "overdrive": Ring(11,11,9,accent); Arrow(11,11,18,17); Ring(11,11,2,gold); break;
            case "giant_axe": Line(3,2,17,20,gold); Line(5,16,17,20,accent); Line(5,16,12,10,white); Line(12,10,17,20,accent); break;
            case "golden_fever": Ring(8,8,6,gold); Ring(15,15,6,white); Line(8,5,8,11,gold); break;
            case "treasure_hunter": Line(3,5,19,5,gold); Line(3,5,3,17,accent); Line(19,5,19,17,accent); Line(3,17,19,17,gold); Line(3,12,19,12,white); Line(11,9,11,13,gold); break;
            case "adrenaline_rush": Arrow(1,7,18,7); Arrow(5,15,21,15); break;
            case "battle_workers": Sword(); Ring(7,15,5,gold); break;
            case "army_of_giants": Crown(); Line(5,2,17,2,accent); break;
            case "arcane_cataclysm": Ring(11,11,9,gold); Rays(5,1); break;
            case "endless_barrage": for (int i=0;i<5;i++) Arrow(11,1,1+i*5,20-Mathf.Abs(2-i)*3); break;
            case "crimson_legion": Crown(); Line(4,3,18,3,new Color32(255,76,62,255)); Sword(); break;
            case "natures_wrath": Line(11,2,11,13,white); Ring(11,16,5,gold); Ring(6,11,4,accent); Ring(16,11,4,accent); break;
        }
        var pixelsAsset = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = texture.name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        try
        {
            pixelsAsset.SetPixels32(pixels);
            pixelsAsset.Apply(false, true);
            EditorUtility.CopySerialized(pixelsAsset, texture);
        }
        finally { DestroyImmediate(pixelsAsset); }
    }
}
#endif
