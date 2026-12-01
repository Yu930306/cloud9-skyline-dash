using Godot;

/// <summary>
/// Obstacle kinds. Buildings rise from the ground, holos hang from the top,
/// mines float and bob, billboards drift mid-air. All drawn procedurally.
/// Position semantics: Building = ground anchor (y = 720); Holo = top edge
/// anchor (y = 0); Mine/Billboard = centre.
/// </summary>
public partial class Obstacle : Node2D
{
    public enum Kind { Building, Holo, Mine, Billboard }

    public Kind ObstacleKind { get; set; }
    public float W { get; set; } = 100f;
    public float H { get; set; } = 200f;
    public float BobPhase { get; set; }
    public bool Counted { get; set; } // near-miss already evaluated

    private float _animT;
    private float _baseY;

    public override void _Ready()
    {
        _baseY = Position.Y;
    }

    public override void _Process(double delta)
    {
        _animT += (float)delta;
        if (ObstacleKind == Kind.Mine || ObstacleKind == Kind.Billboard)
            Position = new Vector2(Position.X, _baseY + Mathf.Sin(_animT * 2.2f + BobPhase) * 10f);
        QueueRedraw();
    }

    /// <summary>Collision rect for Building/Holo/Billboard (mine uses a circle).</summary>
    public Rect2 HitRect()
    {
        return ObstacleKind switch
        {
            Kind.Building => new Rect2(Position.X - W / 2f, GameConfig.GroundY - H, W, H),
            Kind.Holo => new Rect2(Position.X - W / 2f, 0, W, H),
            Kind.Billboard => new Rect2(Position.X - W / 2f, Position.Y - H / 2f, W, H),
            _ => new Rect2(Position.X - 26, Position.Y - 26, 52, 52),
        };
    }

    public float HitRadius() => ObstacleKind == Kind.Mine ? 27f : 0f;

    /// <summary>Circle-vs-rect / circle-vs-circle test against the player.</summary>
    public bool HitsPlayer(Vector2 playerPos, float playerRadius)
    {
        if (ObstacleKind == Kind.Mine)
            return playerPos.DistanceTo(Position) < playerRadius + HitRadius() - 4f;
        var r = HitRect();
        Vector2 closest = new Vector2(
            Mathf.Clamp(playerPos.X, r.Position.X, r.End.X),
            Mathf.Clamp(playerPos.Y, r.Position.Y, r.End.Y));
        return playerPos.DistanceTo(closest) < playerRadius - 2f;
    }

    /// <summary>Shortest distance from a point to this obstacle (for near-miss).</summary>
    public float DistanceTo(Vector2 p)
    {
        if (ObstacleKind == Kind.Mine)
            return Mathf.Max(0f, p.DistanceTo(Position) - HitRadius());
        var r = HitRect();
        Vector2 closest = new Vector2(
            Mathf.Clamp(p.X, r.Position.X, r.End.X),
            Mathf.Clamp(p.Y, r.Position.Y, r.End.Y));
        return p.DistanceTo(closest);
    }

    public override void _Draw()
    {
        switch (ObstacleKind)
        {
            case Kind.Building: DrawBuilding(); break;
            case Kind.Holo: DrawHolo(); break;
            case Kind.Mine: DrawMine(); break;
            case Kind.Billboard: DrawBillboard(); break;
        }
    }

    private void DrawBuilding()
    {
        var rect = new Rect2(-W / 2f, -H, W, H);
        DrawRect(rect, GameConfig.BuildingNear);
        DrawLine(new Vector2(-W / 2f, -H), new Vector2(W / 2f, -H), GameConfig.NeonPink, 3f);
        DrawLine(new Vector2(-W / 2f, -H), new Vector2(-W / 2f, 0), new Color(1f, 0.18f, 0.53f, 0.35f), 1.5f);
        // Windows.
        int cols = (int)(W / 24);
        int rows = (int)(H / 30);
        for (int cx = 0; cx < cols; cx++)
        {
            for (int cy = 0; cy < rows; cy++)
            {
                float hv = Tex.Hash((int)Position.X, cx, cy);
                if (hv < 0.66f) continue;
                Color wc = hv < 0.85f ? new Color(1f, 0.82f, 0.25f, 0.9f) : new Color(0f, 0.9f, 1f, 0.9f);
                DrawRect(new Rect2(-W / 2f + 8 + cx * 24, -H + 12 + cy * 30, 9, 13), wc);
            }
        }
        // Blinking beacon on the roof.
        float blink = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(_animT * 3f + Position.X));
        DrawCircle(new Vector2(0, -H - 6), 4f, new Color(1f, 0.2f, 0.3f, blink));
    }

    private void DrawHolo()
    {
        var rect = new Rect2(-W / 2f, 0, W, H);
        DrawRect(rect, new Color(0.10f, 0.13f, 0.32f, 0.96f));
        DrawLine(new Vector2(-W / 2f, H), new Vector2(W / 2f, H), GameConfig.NeonPink, 3f);
        DrawLine(new Vector2(-W / 2f, 0), new Vector2(-W / 2f, H), new Color(1f, 0.18f, 0.53f, 0.35f), 1.5f);
        // Warning chevrons.
        for (int i = 0; i < 3; i++)
        {
            float y = H - 26 - i * 20;
            DrawLine(new Vector2(-W / 2f + 14, y), new Vector2(0, y + 10), new Color(1f, 0.82f, 0.25f, 0.8f), 3f);
            DrawLine(new Vector2(0, y + 10), new Vector2(W / 2f - 14, y), new Color(1f, 0.82f, 0.25f, 0.8f), 3f);
        }
    }

    private void DrawMine()
    {
        // Spikes.
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8f + _animT * 0.7f;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            DrawLine(dir * 18f, dir * 32f, new Color(1f, 0.35f, 0.2f), 3f);
        }
        DrawCircle(Vector2.Zero, 21f, Color.FromHtml("#3A0E1E"));
        DrawArc(Vector2.Zero, 21f, 0f, Mathf.Tau, 28, new Color(1f, 0.25f, 0.2f), 3f);
        float pulse = 6f + 2.5f * Mathf.Sin(_animT * 6f);
        DrawCircle(Vector2.Zero, pulse, new Color(1f, 0.3f, 0.25f));
        DrawCircle(new Vector2(-6, -6), 3f, new Color(1f, 0.8f, 0.7f, 0.8f));
    }

    private void DrawBillboard()
    {
        var rect = new Rect2(-W / 2f, -H / 2f, W, H);
        DrawRect(rect, new Color(0.06f, 0.09f, 0.22f, 0.97f));
        DrawRect(rect, GameConfig.NeonGold, false, 3f);
        var font = ThemeDB.FallbackFont;
        DrawString(font, new Vector2(-W / 2f + 18, 6), "C9", HorizontalAlignment.Left, -1, 40, GameConfig.C9Cyan);
        DrawString(font, new Vector2(-W / 2f + 18, 30), "CLOUD9", HorizontalAlignment.Left, -1, 15, new Color(1, 1, 1, 0.85f));
        DrawLine(new Vector2(-W / 2f, -H / 2f), new Vector2(-W / 2f, H / 2f), GameConfig.NeonGold, 2f);
    }
}
