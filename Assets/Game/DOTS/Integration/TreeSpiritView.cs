using UnityEngine;

public sealed partial class SwarmGameBridge
{
    readonly SpriteRenderer[] m_TreeSpirits = new SpriteRenderer[3];
    Sprite m_GuardianSprite;

    void ShowTreeSpirit(int index, Vector3 position)
    {
        var spirit = m_TreeSpirits[index];
        if (spirit == null)
        {
            if (m_GuardianSprite == null) m_GuardianSprite = CreateSpirit();
            spirit = new GameObject("Grove guardian").AddComponent<SpriteRenderer>();
            m_TreeSpirits[index] = spirit;
            spirit.transform.SetParent(transform, false);
            spirit.sprite = m_GuardianSprite;
            spirit.sortingOrder = 60;
        }
        spirit.enabled = Fog == null || Fog.IsWorldPositionVisible(position);
        spirit.transform.position = position + Vector3.up * (.86f + .07f * Mathf.Sin(Time.time * 3 + index));
    }

    static Sprite CreateSpirit()
    {
        string[] rows =
        {
            "   gg     gg   ",
            "   ggg   ggg   ",
            " g  glg glg  g ",
            " gg ggggggg gg ",
            "  gggbbbbbggg  ",
            "  gbbwwwwwbbg  ",
            " ggbwbbbbbwbgg ",
            "  gbbyybyybbg  ",
            "   bwyybyywb   ",
            "   bbwbbbwbb   ",
            "  ggobwwwbogg  ",
            " gglgbooo bglg ",
            " lg  gbbbg  gl ",
            "     gglgg     ",
            "       g       "
        };
        var texture = new Texture2D(15,15,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 15; y++)
        for (int x = 0; x < 15; x++)
            texture.SetPixel(x,14-y,rows[y][x] switch
            {
                'l' => new Color(.65f,1,.48f), 'g' => new Color(.12f,.62f,.37f),
                'b' => new Color(.15f,.1f,.18f), 'w' => new Color(.69f,.39f,.15f),
                'o' => new Color(.94f,.65f,.22f), 'y' => new Color(1,1,.58f), _ => Color.clear
            });
        texture.Apply(false,true);
        return Sprite.Create(texture,new Rect(0,0,15,15),Vector2.one*.5f,16,0,SpriteMeshType.FullRect);
    }
}
