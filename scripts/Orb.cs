using Godot;

/// <summary>Collectible energy orb: glowing neon sphere, bobs and pulses.</summary>
public partial class Orb : Node2D
{
    public float BaseY { get; set; }
    public float BobPhase { get; set; }

    private float _animT;

    public override void _Process(double delta)
    {
        _animT += (float)delta;
        Position = new Vector2(Position.X, BaseY + Mathf.Sin(_animT * 3f + BobPhase) * 6f);
        float s = 1f + 0.12f * Mathf.Sin(_animT * 5f + BobPhase);
        Scale = new Vector2(s, s);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawTextureRect(Tex.Glow(), new Rect2(-34, -34, 68, 68), false, new Color(0f, 0.9f, 1f, 0.55f));
        DrawCircle(Vector2.Zero, 12f, new Color(0.65f, 0.97f, 1f));
        DrawCircle(Vector2.Zero, 7f, Colors.White);
        DrawArc(Vector2.Zero, 17f, 0f, Mathf.Tau, 28, new Color(0f, 0.9f, 1f, 0.8f), 2f);
    }
}
