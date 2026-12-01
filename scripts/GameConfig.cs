using Godot;

/// <summary>Shared constants, palette and procedural textures for SKYLINE DASH.</summary>
public static class GameConfig
{
    public const int ViewW = 1280;
    public const int ViewH = 720;
    public const float RunDuration = 60f;
    public const int MaxHearts = 3;
    public const float PlayerRadius = 24f;
    public const float PlayerSpeed = 540f;
    public const float DashCooldown = 1.2f;
    public const float DashTime = 0.22f;
    public const float DashSpeed = 1500f;
    public const float ComboWindow = 3f;
    public const float BaseSpeed = 300f;
    public const float MaxSpeed = 640f;
    public const float GroundY = 720f;

    // Cloud9 blue + neon night palette (all original, no third-party art).
    public static readonly Color C9Blue = Color.FromHtml("#00A8E6");
    public static readonly Color C9Cyan = Color.FromHtml("#00E5FF");
    public static readonly Color NeonPink = Color.FromHtml("#FF2E88");
    public static readonly Color NeonGold = Color.FromHtml("#FFD23F");
    public static readonly Color NeonOrange = Color.FromHtml("#FF7A1A");
    public static readonly Color SkyTop = Color.FromHtml("#070B24");
    public static readonly Color SkyHorizon = Color.FromHtml("#3B1F5E");
    public static readonly Color BuildingFar = Color.FromHtml("#161D49");
    public static readonly Color BuildingMid = Color.FromHtml("#1B2560");
    public static readonly Color BuildingNear = Color.FromHtml("#0E1533");
    public static readonly Color PanelDark = new Color(0.04f, 0.06f, 0.16f, 0.82f);

    public static int ComboMultiplier(int combo)
    {
        if (combo >= 32) return 5;
        if (combo >= 24) return 4;
        if (combo >= 16) return 3;
        if (combo >= 8) return 2;
        return 1;
    }
}

/// <summary>Procedural textures generated in code — no external image assets.</summary>
public static class Tex
{
    private static Texture2D _glow;

    /// <summary>White radial-gradient texture; tint it with DrawTextureRect modulate.</summary>
    public static Texture2D Glow()
    {
        if (_glow != null) return _glow;
        const int s = 128;
        var img = Image.CreateEmpty(s, s, false, Image.Format.Rgba8);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = (x - s / 2f) / (s / 2f);
                float dy = (y - s / 2f) / (s / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp(1f - d, 0f, 1f);
                img.SetPixel(x, y, new Color(1, 1, 1, a * a));
            }
        }
        _glow = ImageTexture.CreateFromImage(img);
        return _glow;
    }

    /// <summary>Deterministic pseudo-random 0..1 from integer inputs (stable window lights).</summary>
    public static float Hash(int a, int b, int c)
    {
        int h = (a * 73856093) ^ (b * 19349663) ^ (c * 83492791);
        h = (h ^ (h >> 13)) * 1274126177;
        h ^= h >> 16;
        return ((h & 0x7fffffff) % 1000) / 1000f;
    }
}
