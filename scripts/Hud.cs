using Godot;
using System.Collections.Generic;

/// <summary>Small heart icon drawn procedurally (no font-glyph dependency).</summary>
public partial class HeartIcon : Control
{
    public bool Filled { get; set; } = true;

    public override void _Draw()
    {
        var pts = new Vector2[]
        {
            new Vector2(15, 27), new Vector2(3, 16), new Vector2(2, 9), new Vector2(7, 3),
            new Vector2(13, 5), new Vector2(15, 8), new Vector2(17, 5), new Vector2(23, 3),
            new Vector2(28, 9), new Vector2(27, 16),
        };
        DrawColoredPolygon(pts, Filled ? new Color(1f, 0.18f, 0.4f) : new Color(0.25f, 0.28f, 0.45f, 0.6f));
    }
}

/// <summary>
/// All UI: HUD (score / time bar / combo / hearts / dash), title, countdown,
/// pause and game-over panels, hit flash, floating score popups and touch controls.
/// </summary>
public partial class Hud : CanvasLayer
{
    public Vector2 TouchDir { get; private set; } = Vector2.Zero;
    public bool DashQueued { get; set; }

    private Label _scoreLabel;
    private Label _bestLabel;
    private ProgressBar _timeBar;
    private Label _timeLabel;
    private Label _comboLabel;
    private readonly List<HeartIcon> _hearts = new();
    private Label _dashLabel;
    private Label _centerLabel;
    private Label _startHintLabel;
    private PanelContainer _titlePanel;
    private PanelContainer _overPanel;
    private PanelContainer _pausePanel;
    private Label _overTitle;
    private Label _overScore;
    private Label _overBoard;
    private Label _titleBoard;
    private ColorRect _flashRect;
    private Control _popupLayer;

    private readonly List<(Label Label, float Life)> _popups = new();
    private readonly RandomNumberGenerator _rngPopup = new();
    private float _animT;
    private bool _upHeld, _downHeld, _leftHeld, _rightHeld;

    public override void _Ready()
    {
        Layer = 10;
        _rngPopup.Randomize();
        BuildHud();
        BuildPanels();
        BuildTouch();
        _flashRect = new ColorRect
        {
            Color = new Color(1, 0.1f, 0.2f, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _flashRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_flashRect);
        _popupLayer = new Control
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _popupLayer.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_popupLayer);
    }

    private static StyleBoxFlat PanelStyle() => new()
    {
        BgColor = GameConfig.PanelDark,
        CornerRadiusTopLeft = 16, CornerRadiusTopRight = 16,
        CornerRadiusBottomLeft = 16, CornerRadiusBottomRight = 16,
        ContentMarginLeft = 28, ContentMarginRight = 28,
        ContentMarginTop = 20, ContentMarginBottom = 20,
    };

    private static Label MakeLabel(string text, int size, Color color, Vector2 pos)
    {
        var l = new Label { Text = text, Position = pos };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.MouseFilter = Control.MouseFilterEnum.Ignore;
        return l;
    }

    private void BuildHud()
    {
        _scoreLabel = MakeLabel("SCORE 0", 42, Colors.White, new Vector2(24, 12));
        AddChild(_scoreLabel);
        _bestLabel = MakeLabel("BEST 0", 18, new Color(1, 1, 1, 0.65f), new Vector2(26, 62));
        AddChild(_bestLabel);

        _timeBar = new ProgressBar
        {
            MinValue = 0, MaxValue = GameConfig.RunDuration, Value = GameConfig.RunDuration,
            Position = new Vector2(430, 22), Size = new Vector2(420, 20),
            ShowPercentage = false, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        var bg = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.55f), CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10, CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10 };
        var fill = new StyleBoxFlat { BgColor = GameConfig.C9Cyan, CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10, CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10 };
        _timeBar.AddThemeStyleboxOverride("background", bg);
        _timeBar.AddThemeStyleboxOverride("fill", fill);
        AddChild(_timeBar);
        _timeLabel = MakeLabel("60", 26, Colors.White, new Vector2(862, 16));
        AddChild(_timeLabel);

        _comboLabel = MakeLabel("", 30, GameConfig.NeonGold, new Vector2(990, 14));
        _comboLabel.Size = new Vector2(266, 40);
        _comboLabel.HorizontalAlignment = HorizontalAlignment.Right;
        AddChild(_comboLabel);

        var heartsBox = new HBoxContainer
        {
            Position = new Vector2(1050, 56), MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        heartsBox.AddThemeConstantOverride("separation", 8);
        for (int i = 0; i < GameConfig.MaxHearts; i++)
        {
            var heart = new HeartIcon { CustomMinimumSize = new Vector2(30, 30) };
            _hearts.Add(heart);
            heartsBox.AddChild(heart);
        }
        AddChild(heartsBox);

        _dashLabel = MakeLabel("DASH READY  [SPACE]", 18, GameConfig.C9Cyan, new Vector2(980, 690));
        AddChild(_dashLabel);

        _centerLabel = MakeLabel("", 84, Colors.White, new Vector2(0, 250));
        _centerLabel.Size = new Vector2(GameConfig.ViewW, 120);
        _centerLabel.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_centerLabel);

        _startHintLabel = MakeLabel("ENTER / TAP TO START", 26, new Color(1, 1, 1, 0.9f), new Vector2(0, 620));
        _startHintLabel.Size = new Vector2(GameConfig.ViewW, 40);
        _startHintLabel.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_startHintLabel);
    }

    private void BuildPanels()
    {
        // Title panel.
        _titlePanel = new PanelContainer();
        _titlePanel.AddThemeStyleboxOverride("panel", PanelStyle());
        var tv = new VBoxContainer();
        tv.AddThemeConstantOverride("separation", 10);
        var title = MakeLabel("SKYLINE DASH", 64, GameConfig.C9Cyan, Vector2.Zero);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        tv.AddChild(title);
        var sub = MakeLabel("CLOUD9 BOOTH MINI-GAME  •  60 SECONDS  •  GRAB ORBS, DODGE THE CITY", 20, Colors.White, Vector2.Zero);
        sub.HorizontalAlignment = HorizontalAlignment.Center;
        tv.AddChild(sub);
        var controls = MakeLabel("MOVE  —  ARROWS / WASD  •  DASH  —  SPACE  •  TOUCH BUTTONS ON SCREEN\nPAUSE  —  ESC  •  RESTART  —  R", 18, new Color(1, 1, 1, 0.75f), Vector2.Zero);
        controls.HorizontalAlignment = HorizontalAlignment.Center;
        tv.AddChild(controls);
        _titleBoard = MakeLabel("", 20, GameConfig.NeonGold, Vector2.Zero);
        _titleBoard.HorizontalAlignment = HorizontalAlignment.Center;
        tv.AddChild(_titleBoard);
        _titlePanel.AddChild(tv);
        var titleCenter = new CenterContainer();
        titleCenter.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        titleCenter.MouseFilter = Control.MouseFilterEnum.Ignore;
        titleCenter.AddChild(_titlePanel);
        AddChild(titleCenter);

        // Game-over panel.
        _overPanel = new PanelContainer();
        _overPanel.AddThemeStyleboxOverride("panel", PanelStyle());
        var ov = new VBoxContainer();
        ov.AddThemeConstantOverride("separation", 10);
        _overTitle = MakeLabel("TIME UP!", 56, GameConfig.C9Cyan, Vector2.Zero);
        _overTitle.HorizontalAlignment = HorizontalAlignment.Center;
        ov.AddChild(_overTitle);
        _overScore = MakeLabel("", 30, Colors.White, Vector2.Zero);
        _overScore.HorizontalAlignment = HorizontalAlignment.Center;
        ov.AddChild(_overScore);
        _overBoard = MakeLabel("", 20, GameConfig.NeonGold, Vector2.Zero);
        _overBoard.HorizontalAlignment = HorizontalAlignment.Center;
        ov.AddChild(_overBoard);
        var again = MakeLabel("PRESS  R  /  ENTER  TO FLY AGAIN", 20, new Color(1, 1, 1, 0.85f), Vector2.Zero);
        again.HorizontalAlignment = HorizontalAlignment.Center;
        ov.AddChild(again);
        _overPanel.AddChild(ov);
        var overCenter = new CenterContainer();
        overCenter.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        overCenter.MouseFilter = Control.MouseFilterEnum.Ignore;
        overCenter.AddChild(_overPanel);
        AddChild(overCenter);

        // Pause panel.
        _pausePanel = new PanelContainer();
        _pausePanel.AddThemeStyleboxOverride("panel", PanelStyle());
        var pauseLabel = MakeLabel("PAUSED — ESC TO RESUME", 34, Colors.White, Vector2.Zero);
        pauseLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _pausePanel.AddChild(pauseLabel);
        var pauseCenter = new CenterContainer();
        pauseCenter.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        pauseCenter.MouseFilter = Control.MouseFilterEnum.Ignore;
        pauseCenter.AddChild(_pausePanel);
        AddChild(pauseCenter);

        _overPanel.Visible = false;
        _pausePanel.Visible = false;
        _titlePanel.Visible = false;
    }

    private Button TouchButton(string text, Vector2 pos)
    {
        var b = new Button
        {
            Text = text,
            Position = pos,
            CustomMinimumSize = new Vector2(64, 64),
            FocusMode = Control.FocusModeEnum.None,
            Modulate = new Color(1, 1, 1, 0.6f),
        };
        b.AddThemeFontSizeOverride("font_size", 26);
        return b;
    }

    private void BuildTouch()
    {
        var up = TouchButton("▲", new Vector2(96, 512));
        var left = TouchButton("◀", new Vector2(24, 584));
        var right = TouchButton("▶", new Vector2(168, 584));
        var down = TouchButton("▼", new Vector2(96, 584));
        up.ButtonDown += () => _upHeld = true;
        up.ButtonUp += () => _upHeld = false;
        down.ButtonDown += () => _downHeld = true;
        down.ButtonUp += () => _downHeld = false;
        left.ButtonDown += () => _leftHeld = true;
        left.ButtonUp += () => _leftHeld = false;
        right.ButtonDown += () => _rightHeld = true;
        right.ButtonUp += () => _rightHeld = false;
        AddChild(up); AddChild(down); AddChild(left); AddChild(right);

        var dash = new Button
        {
            Text = "DASH",
            Position = new Vector2(1150, 580),
            CustomMinimumSize = new Vector2(106, 106),
            FocusMode = Control.FocusModeEnum.None,
            Modulate = new Color(1, 1, 1, 0.75f),
        };
        dash.AddThemeFontSizeOverride("font_size", 24);
        dash.ButtonDown += () => DashQueued = true;
        AddChild(dash);
    }

    public override void _Process(double delta)
    {
        _animT += (float)delta;
        // Touch direction.
        var dir = Vector2.Zero;
        if (_upHeld) dir.Y -= 1;
        if (_downHeld) dir.Y += 1;
        if (_leftHeld) dir.X -= 1;
        if (_rightHeld) dir.X += 1;
        TouchDir = dir.Length() > 0 ? dir.Normalized() : Vector2.Zero;

        // Blinking start hint.
        if (_startHintLabel.Visible)
        {
            float a = 0.55f + 0.45f * Mathf.Sin(_animT * 4f);
            _startHintLabel.Modulate = new Color(1, 1, 1, a);
        }

        // Popups rise and fade.
        for (int i = _popups.Count - 1; i >= 0; i--)
        {
            var (label, life) = _popups[i];
            life -= (float)delta;
            if (life <= 0f)
            {
                label.QueueFree();
                _popups.RemoveAt(i);
                continue;
            }
            label.Position = new Vector2(label.Position.X, label.Position.Y - 55f * (float)delta);
            var c = label.Modulate;
            label.Modulate = new Color(c.R, c.G, c.B, Mathf.Clamp(life / 0.5f, 0f, 1f));
            _popups[i] = (label, life);
        }

        // Hit flash decay.
        if (_flashRect != null && _flashRect.Color.A > 0f)
        {
            var c = _flashRect.Color;
            c.A = Mathf.Max(0f, c.A - (float)delta * 1.8f);
            _flashRect.Color = c;
        }
    }

    // ---- API used by Main ----

    public void SetScore(int score, int best)
    {
        _scoreLabel.Text = $"SCORE {score}";
        _bestLabel.Text = $"BEST {best}";
    }

    public void SetTime(float timeLeft)
    {
        _timeBar.Value = Mathf.Max(0f, timeLeft);
        _timeLabel.Text = $"{Mathf.CeilToInt(Mathf.Max(0f, timeLeft))}";
        var fill = (StyleBoxFlat)_timeBar.GetThemeStylebox("fill");
        fill.BgColor = timeLeft <= 10f ? new Color(1f, 0.25f, 0.3f) : GameConfig.C9Cyan;
    }

    public void SetCombo(int combo, int mult)
    {
        if (combo >= 2)
        {
            _comboLabel.Text = $"COMBO x{combo}  (x{mult})";
            _comboLabel.Modulate = new Color(1, 1, 1, 1);
        }
        else
        {
            _comboLabel.Text = "";
        }
    }

    public void SetHearts(int hearts)
    {
        for (int i = 0; i < _hearts.Count; i++)
        {
            _hearts[i].Filled = i < hearts;
            _hearts[i].QueueRedraw();
        }
    }

    public void SetDash(bool ready, float cooldownFrac)
    {
        if (ready)
        {
            _dashLabel.Text = "DASH READY  [SPACE]";
            _dashLabel.AddThemeColorOverride("font_color", GameConfig.C9Cyan);
        }
        else
        {
            _dashLabel.Text = "DASH ...";
            _dashLabel.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.45f));
        }
    }

    public void ShowTitle(List<int> top)
    {
        _titlePanel.Visible = true;
        _overPanel.Visible = false;
        _pausePanel.Visible = false;
        _startHintLabel.Visible = true;
        _titleBoard.Text = TopBoardText(top);
    }

    public void ShowGameOver(int score, int best, List<int> top, int rank, bool timeUp)
    {
        _titlePanel.Visible = false;
        _overPanel.Visible = true;
        _pausePanel.Visible = false;
        _startHintLabel.Visible = false;
        _overTitle.Text = timeUp ? "TIME UP!" : "DRONE DOWN!";
        string rankText = rank >= 0 ? $"\nNEW #{rank + 1} ON THE BOARD!" : "";
        _overScore.Text = $"SCORE  {score}    BEST  {best}{rankText}";
        _overBoard.Text = TopBoardText(top);
    }

    public void ShowPause(bool paused)
    {
        _pausePanel.Visible = paused;
    }

    public void HidePanels()
    {
        _titlePanel.Visible = false;
        _overPanel.Visible = false;
        _pausePanel.Visible = false;
        _startHintLabel.Visible = false;
    }

    public void ShowCenter(string text, Color color, float size = 84)
    {
        _centerLabel.Text = text;
        _centerLabel.AddThemeColorOverride("font_color", color);
        _centerLabel.AddThemeFontSizeOverride("font_size", (int)size);
        _centerLabel.Visible = true;
    }

    public void HideCenter() => _centerLabel.Visible = false;

    public void Flash()
    {
        _flashRect.Color = new Color(1, 0.1f, 0.2f, 0.45f);
    }

    public void Popup(Vector2 worldPos, string text, Color color)
    {
        // Small random offset so simultaneous popups don't print on top of each other.
        var jitter = new Vector2(_rngPopup.RandfRange(-30, 30), _rngPopup.RandfRange(-16, 16));
        var l = new Label { Text = text, Position = worldPos + new Vector2(-30, -24) + jitter };
        l.AddThemeFontSizeOverride("font_size", 24);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 6);
        l.MouseFilter = Control.MouseFilterEnum.Ignore;
        _popupLayer.AddChild(l);
        _popups.Add((l, 0.9f));
    }

    private static string TopBoardText(List<int> top)
    {
        if (top == null || top.Count == 0) return "TOP SCORES — NO FLIGHTS YET. BE THE FIRST!";
        var lines = new List<string> { "TOP SCORES" };
        for (int i = 0; i < top.Count; i++)
            lines.Add($"  {i + 1}.  {top[i]}");
        return string.Join("\n", lines);
    }
}
