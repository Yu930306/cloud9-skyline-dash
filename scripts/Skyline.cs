using Godot;
using System.Collections.Generic;

/// <summary>
/// Procedural neon-city parallax background: gradient sky, twinkling stars,
/// moon and three skyline layers with lit windows. Everything is drawn in
/// code — no image assets, no third-party art.
/// </summary>
public partial class Skyline : Node2D
{
    public float ScrollX { get; set; }

    private float _animT;
    private readonly List<Vector3> _stars = new(); // x, y, phase
    private readonly List<Layer> _layers = new();

    private class Layer
    {
        public float Factor;
        public Color Color;
        public float MinH;
        public float MaxH;
        public bool Windows;
        public List<Building> Buildings = new();
    }

    private struct Building
    {
        public float X;
        public float W;
        public float H;
        public int Seed;
    }

    public override void _Ready()
    {
        var rng = new RandomNumberGenerator();
        rng.Seed = 20261130;

        for (int i = 0; i < 150; i++)
            _stars.Add(new Vector3(rng.RandfRange(0, GameConfig.ViewW), rng.RandfRange(0, 380), rng.RandfRange(0, 6.28f)));

        AddLayer(0.15f, GameConfig.BuildingFar, 120, 250, false, rng, 1);
        AddLayer(0.35f, GameConfig.BuildingMid, 170, 350, true, rng, 2);
        AddLayer(0.60f, GameConfig.BuildingNear, 230, 470, true, rng, 3);
    }

    private void AddLayer(float factor, Color color, float minH, float maxH, bool windows, RandomNumberGenerator rng, int seedBase)
    {
        var layer = new Layer { Factor = factor, Color = color, MinH = minH, MaxH = maxH, Windows = windows };
        float x = -40;
        int i = 0;
        while (x < 2700)
        {
            float w = rng.RandfRange(90, 210);
            float h = rng.RandfRange(minH, maxH);
            layer.Buildings.Add(new Building { X = x, W = w, H = h, Seed = seedBase * 1000 + i });
            x += w + rng.RandfRange(8, 42);
            i++;
        }
        _layers.Add(layer);
    }

    public override void _Process(double delta)
    {
        _animT += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float w = GameConfig.ViewW;
        float h = GameConfig.ViewH;

        // Sky gradient (24 bands).
        const int bands = 24;
        for (int i = 0; i < bands; i++)
        {
            float t = i / (float)(bands - 1);
            Color c = GameConfig.SkyTop.Lerp(GameConfig.SkyHorizon, t);
            DrawRect(new Rect2(0, i * h / bands, w, h / bands + 1), c);
        }

        // Stars.
        foreach (var s in _stars)
        {
            float a = 0.35f + 0.55f * Mathf.Abs(Mathf.Sin(_animT * 1.6f + s.Z));
            float r = s.Z % 1.0f < 0.12f ? 2.2f : 1.3f;
            DrawCircle(new Vector2(s.X, s.Y), r, new Color(1, 1, 1, a));
        }

        // Moon + glow.
        var moonPos = new Vector2(1150, 150);
        DrawTextureRect(Tex.Glow(), new Rect2(moonPos - new Vector2(110, 110), new Vector2(220, 220)), false,
            new Color(0.85f, 0.9f, 1f, 0.20f));
        DrawCircle(moonPos, 46, new Color(0.93f, 0.95f, 1f));
        DrawCircle(moonPos + new Vector2(-14, -8), 9, new Color(0.82f, 0.85f, 0.95f));
        DrawCircle(moonPos + new Vector2(12, 12), 6, new Color(0.82f, 0.85f, 0.95f));

        // Skyline layers (wrap-around strips).
        foreach (var layer in _layers)
        {
            float stripW = 2600f;
            float off = -Mathf.PosMod(ScrollX * layer.Factor, stripW);
            DrawStrip(layer, off);
            DrawStrip(layer, off + stripW);
        }

        // Street glow at the bottom.
        DrawRect(new Rect2(0, 692, w, 28), new Color(0.05f, 0.08f, 0.22f));
        DrawRect(new Rect2(0, 692, w, 2), new Color(0f, 0.66f, 0.9f, 0.55f));
    }

    private void DrawStrip(Layer layer, float offsetX)
    {
        foreach (var b in layer.Buildings)
        {
            float x = b.X + offsetX;
            if (x + b.W < -20 || x > GameConfig.ViewW + 20) continue;
            var rect = new Rect2(x, GameConfig.GroundY - b.H, b.W, b.H);
            DrawRect(rect, layer.Color);
            // Rooftop neon edge.
            Color edge = Tex.Hash(b.Seed, 1, 1) < 0.5f ? GameConfig.C9Cyan : GameConfig.NeonPink;
            DrawLine(new Vector2(x, GameConfig.GroundY - b.H), new Vector2(x + b.W, GameConfig.GroundY - b.H),
                new Color(edge, 0.75f), 2f);
            // Antenna on some buildings.
            if (Tex.Hash(b.Seed, 2, 2) < 0.3f)
            {
                float ax = x + b.W * 0.5f;
                DrawLine(new Vector2(ax, GameConfig.GroundY - b.H), new Vector2(ax, GameConfig.GroundY - b.H - 26),
                    new Color(0.6f, 0.65f, 0.9f), 2f);
                float blink = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(_animT * 2.5f + b.Seed));
                DrawCircle(new Vector2(ax, GameConfig.GroundY - b.H - 28), 3.5f, new Color(1f, 0.2f, 0.3f, blink));
            }
            // Lit windows.
            if (layer.Windows)
            {
                int cols = (int)(b.W / 24);
                int rows = (int)(b.H / 30);
                for (int cx = 0; cx < cols; cx++)
                {
                    for (int cy = 0; cy < rows; cy++)
                    {
                        float hv = Tex.Hash(b.Seed, cx, cy);
                        if (hv < 0.62f) continue;
                        Color wc = hv < 0.82f ? new Color(1f, 0.82f, 0.25f, 0.85f) : new Color(0f, 0.9f, 1f, 0.85f);
                        DrawRect(new Rect2(x + 8 + cx * 24, GameConfig.GroundY - b.H + 12 + cy * 30, 9, 13), wc);
                    }
                }
            }
        }
    }
}
