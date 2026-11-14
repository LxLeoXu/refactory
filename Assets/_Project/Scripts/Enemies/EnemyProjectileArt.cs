using UnityEngine;

// Shared pixel sprites keep projectile spawning free of texture allocations.
public static class EnemyProjectileArt
{
    static Sprite ember, crystal;
    public static Sprite Ember => ember != null ? ember : (ember = Build(false));
    public static Sprite Crystal => crystal != null ? crystal : (crystal = Build(true));

    static readonly Sprite[] mines = new Sprite[4];

    // Dormant / armed / red warning / bright warning. Only the lamp changes.
    public static Sprite Mine(int state)
    {
        state = Mathf.Clamp(state, 0, 3);
        if (mines[state] != null) return mines[state];
        var pixels = new Color32[16 * 16];
        Color32 lamp = state == 0 ? new Color32(80, 103, 115, 255)
            : state == 1 ? new Color32(255, 184, 44, 255)
            : state == 2 ? new Color32(255, 53, 40, 255)
            : new Color32(255, 244, 206, 255);
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
        {
            float dx = Mathf.Abs(x - 7.5f), dy = Mathf.Abs(y - 7.5f);
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            bool foot = (dx >= 5.5f && dy >= 3.5f && dy <= 5.5f)
                || (dy >= 5.5f && dx >= 3.5f && dx <= 5.5f);
            if (distance > 6.7f && !foot) continue;
            Color32 c = new Color32(26, 36, 46, 255);
            if (distance < 5.7f)
                c = y > 7 ? new Color32(116, 139, 148, 255) : new Color32(62, 80, 93, 255);
            if (distance >= 4f && distance < 5.7f && (x + y) % 5 < 2)
                c = new Color32(222, 162, 48, 255);
            if (dx <= 2.5f && dy <= 2.5f) c = new Color32(29, 39, 50, 255);
            if (dx <= 1.5f && dy <= 1.5f) c = lamp;
            if ((x == 4 || x == 11) && (y == 4 || y == 11))
                c = new Color32(190, 210, 213, 255);
            pixels[y * 16 + x] = c;
        }
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        texture.name = "SpiderMine_" + state;
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), Vector2.one * 0.5f, 16, 0, SpriteMeshType.FullRect);
        sprite.name = texture.name;
        return mines[state] = sprite;
    }

    static Sprite Build(bool isCrystal)
    {
        var pixels = new Color32[16 * 16];
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
        {
            float dx = x - 7.5f, dy = y - 7.5f;
            float edge = isCrystal ? Mathf.Abs(dx) + Mathf.Abs(dy) : Mathf.Sqrt(dx * dx + dy * dy);
            if (edge > 7.5f) continue;
            Color32 c;
            if (isCrystal)
                c = edge > 6f ? new Color32(24, 58, 100, 255)
                    : dx < -1f ? new Color32(169, 255, 255, 255)
                    : dy > dx ? new Color32(61, 213, 239, 255)
                    : new Color32(40, 116, 192, 255);
            else
                c = edge > 6f ? new Color32(100, 32, 26, 255)
                    : edge > 4.5f ? new Color32(229, 77, 29, 255)
                    : dx + dy > 1f ? new Color32(255, 152, 47, 255)
                    : new Color32(255, 231, 144, 255);
            pixels[y * 16 + x] = c;
        }
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        texture.name = isCrystal ? "EnemyShot_Crystal" : "EnemyShot_Ember";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, 16, 16), Vector2.one * 0.5f, 16, 0, SpriteMeshType.FullRect);
        sprite.name = texture.name;
        return sprite;
    }
}
