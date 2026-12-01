using Godot;

/// <summary>
/// The Cloud9 drone. Free 2D steering with acceleration smoothing, a dash
/// (burst + brief invulnerability) and a fully procedural drawn look:
/// glowing body, canopy, spinning rotors, thruster flame.
/// </summary>
public partial class Player : Node2D
{
    /// <summary>Desired move direction, set by Main every physics frame (keyboard / touch / autopilot).</summary>
    public Vector2 MoveInput { get; set; } = Vector2.Zero;

    /// <summary>Set true for one frame by Main when dash is pressed.</summary>
    public bool DashRequested { get; set; }

    public Vector2 Velocity { get; private set; } = Vector2.Zero;
    public float DashCooldownTimer { get; private set; }
    public float InvulnTimer { get; private set; }
    public bool Dashing => _dashTimer > 0f;
    public bool JustDashed { get; private set; }

    private float _dashTimer;
    private float _dashCooldownTimer;
    private Vector2 _dashDir = Vector2.Right;
    private float _rotorPhase;
    private float _animT;
    private float _flameFlicker;

    public override void _Ready()
    {
        Position = new Vector2(280, 360);
    }

    public void Reset(Vector2 startPos)
    {
        Position = startPos;
        Velocity = Vector2.Zero;
        _dashTimer = 0f;
        _dashCooldownTimer = 0f;
        DashCooldownTimer = 0f;
        InvulnTimer = 0f;
        Rotation = 0f;
    }

    public void GrantInvuln(float seconds)
    {
        InvulnTimer = Mathf.Max(InvulnTimer, seconds);
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        _animT += d;
        JustDashed = false;
        _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - d);
        DashCooldownTimer = _dashCooldownTimer;
        InvulnTimer = Mathf.Max(0f, InvulnTimer - d);

        if (DashRequested && _dashCooldownTimer <= 0f)
        {
            _dashDir = MoveInput.Length() > 0.1f ? MoveInput.Normalized() : Vector2.Right;
            _dashTimer = GameConfig.DashTime;
            _dashCooldownTimer = GameConfig.DashCooldown;
            InvulnTimer = Mathf.Max(InvulnTimer, 0.45f);
            JustDashed = true;
        }
        DashRequested = false;

        Vector2 target;
        if (_dashTimer > 0f)
        {
            _dashTimer -= d;
            target = _dashDir * GameConfig.DashSpeed;
        }
        else
        {
            target = MoveInput * GameConfig.PlayerSpeed;
        }

        float accel = MoveInput.Length() > 0.1f || _dashTimer > 0f ? 4200f : 3000f;
        Velocity = Velocity.MoveToward(target, accel * d);
        Position += Velocity * d;

        // Keep the drone inside the playfield.
        var p = Position;
        if (p.X < 70) { p.X = 70; Velocity = new Vector2(0, Velocity.Y); }
        if (p.X > 620) { p.X = 620; Velocity = new Vector2(0, Velocity.Y); }
        if (p.Y < 70) { p.Y = 70; Velocity = new Vector2(Velocity.X, 0); }
        if (p.Y > 655) { p.Y = 655; Velocity = new Vector2(Velocity.X, 0); }
        Position = p;

        // Banking tilt follows vertical velocity.
        float targetRot = Mathf.Clamp(Velocity.Y * 0.00045f, -0.32f, 0.32f);
        Rotation = Mathf.Lerp(Rotation, targetRot, Mathf.Min(1f, d * 12f));

        _rotorPhase += d * (Dashing ? 95f : 55f);
        _flameFlicker = 0.75f + 0.25f * Mathf.Sin(_animT * 43f);

        // Invulnerability blink.
        if (InvulnTimer > 0f && (int)(_animT * 18f) % 2 == 0)
            Modulate = new Color(1, 1, 1, 0.4f);
        else
            Modulate = new Color(1, 1, 1, 1);
    }

    public override void _Process(double delta)
    {
        QueueRedraw();
    }

    public override void _Draw()
    {
        // Glow.
        DrawTextureRect(Tex.Glow(), new Rect2(-72, -72, 144, 144), false, new Color(0f, 0.9f, 1f, 0.30f));

        // Thruster flame (rear, flickers with speed).
        float flameLen = (18f + Velocity.Length() * 0.014f) * _flameFlicker;
        if (Velocity.Length() > 60f || Dashing)
        {
            var flame = new Vector2[]
            {
                new Vector2(-24, -6),
                new Vector2(-24 - flameLen, 0),
                new Vector2(-24, 6),
            };
            DrawColoredPolygon(flame, new Color(1f, 0.62f, 0.15f, 0.9f));
            var flameCore = new Vector2[]
            {
                new Vector2(-24, -3),
                new Vector2(-24 - flameLen * 0.55f, 0),
                new Vector2(-24, 3),
            };
            DrawColoredPolygon(flameCore, new Color(1f, 0.9f, 0.4f, 0.95f));
        }

        // Rotor blur lines (two top rotors, spinning).
        float wobble = Mathf.Sin(_rotorPhase) * 2f;
        DrawLine(new Vector2(-26, -22 + wobble), new Vector2(10, -22 - wobble), new Color(0.75f, 0.95f, 1f, 0.55f), 3f);
        DrawLine(new Vector2(-2, -24 - wobble), new Vector2(30, -24 + wobble), new Color(0.75f, 0.95f, 1f, 0.55f), 3f);
        DrawCircle(new Vector2(-8, -20), 3.5f, GameConfig.C9Blue);
        DrawCircle(new Vector2(14, -22), 3.5f, GameConfig.C9Blue);

        // Sleek dart body.
        var body = new Vector2[]
        {
            new Vector2(36, 0),
            new Vector2(8, -13),
            new Vector2(-26, -9),
            new Vector2(-18, 0),
            new Vector2(-26, 9),
            new Vector2(8, 13),
        };
        DrawColoredPolygon(body, GameConfig.C9Blue);
        var belly = new Vector2[]
        {
            new Vector2(30, 2),
            new Vector2(4, 10),
            new Vector2(-20, 7),
            new Vector2(6, 4),
        };
        DrawColoredPolygon(belly, Color.FromHtml("#0077B6"));

        // Canopy + highlight.
        DrawCircle(new Vector2(10, -5), 7f, new Color(0.75f, 0.96f, 1f));
        DrawCircle(new Vector2(12, -7), 2.6f, Colors.White);

        // Belly light (blinks).
        float blink = 0.5f + 0.5f * Mathf.Sin(_animT * 6f);
        DrawCircle(new Vector2(0, 12), 2.6f, new Color(1f, 0.18f, 0.53f, 0.4f + 0.6f * blink));
    }
}
