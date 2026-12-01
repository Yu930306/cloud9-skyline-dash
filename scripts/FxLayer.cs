using Godot;
using System.Collections.Generic;

/// <summary>Lightweight custom particle layer (pickup bursts, trails, explosions, speed lines).</summary>
public partial class FxLayer : Node2D
{
    private struct Particle
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float Life;
        public float MaxLife;
        public float Size;
        public Color Color;
        public float Gravity;
    }

    private readonly List<Particle> _parts = new();

    public void Burst(Vector2 pos, Color color, int count, float speed, float size = 5f, float life = 0.55f)
    {
        var rng = new RandomNumberGenerator();
        rng.Randomize();
        for (int i = 0; i < count; i++)
        {
            float a = rng.RandfRange(0, Mathf.Tau);
            float s = rng.RandfRange(speed * 0.3f, speed);
            _parts.Add(new Particle
            {
                Pos = pos,
                Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s,
                Life = life * rng.RandfRange(0.7f, 1.2f),
                MaxLife = life,
                Size = size * rng.RandfRange(0.6f, 1.3f),
                Color = color,
                Gravity = 60f,
            });
        }
    }

    public void TrailDot(Vector2 pos, Color color, float size = 4f)
    {
        _parts.Add(new Particle
        {
            Pos = pos,
            Vel = new Vector2(-120, 0),
            Life = 0.35f,
            MaxLife = 0.35f,
            Size = size,
            Color = color,
            Gravity = 0f,
        });
    }

    public void SpeedLine(Vector2 pos, float length)
    {
        _parts.Add(new Particle
        {
            Pos = pos,
            Vel = new Vector2(-900, 0),
            Life = 0.28f,
            MaxLife = 0.28f,
            Size = length,
            Color = new Color(1, 1, 1, 0.5f),
            Gravity = 0f,
        });
    }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        for (int i = _parts.Count - 1; i >= 0; i--)
        {
            var p = _parts[i];
            p.Life -= d;
            if (p.Life <= 0f) { _parts.RemoveAt(i); continue; }
            p.Vel.Y += p.Gravity * d;
            p.Pos += p.Vel * d;
            _parts[i] = p;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var p in _parts)
        {
            float t = p.Life / p.MaxLife;
            var c = p.Color;
            c.A *= t;
            if (p.Vel.X < -500f)
            {
                // Speed line: horizontal streak.
                DrawLine(p.Pos, p.Pos + new Vector2(p.Size * 2.4f, 0), c, 2f);
            }
            else
            {
                DrawCircle(p.Pos, p.Size * t + 1f, c);
            }
        }
    }
}
