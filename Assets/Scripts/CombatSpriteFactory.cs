using System.Collections.Generic;
using UnityEngine;

public static class CombatSpriteFactory
{
    private const int TextureSize = 16;
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

    public static Sprite GetCircle(Color color)
    {
        return GetSprite(color, true);
    }

    public static Sprite GetSquare(Color color)
    {
        return GetSprite(color, false);
    }

    private static Sprite GetSprite(Color color, bool circle)
    {
        Color32 color32 = color;
        string key = $"{circle}_{color32.r}_{color32.g}_{color32.b}_{color32.a}";
        Sprite sprite;
        if (Sprites.TryGetValue(key, out sprite))
        {
            return sprite;
        }

        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        float center = (TextureSize - 1) * 0.5f;
        float radiusSquared = center * center;

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float dx = x - center;
                float dy = y - center;
                bool visible = !circle || dx * dx + dy * dy <= radiusSquared;
                texture.SetPixel(x, y, visible ? color32 : new Color32(0, 0, 0, 0));
            }
        }

        texture.Apply();
        sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f),
            TextureSize);
        Sprites.Add(key, sprite);
        return sprite;
    }
}
