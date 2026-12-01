using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// SKYLINE DASH — game manager: state machine, spawning, collisions, scoring,
/// screen shake, demo autopilot (booth attract mode) and headless self-test.
/// </summary>
public partial class Main : Node2D
{
    private enum State { Title, Countdown, Playing, Paused, GameOver }

    private State _state = State.Title;
    private State _prePauseState = State.Playing;

    private Skyline _sky;
    private Node2D _world;
    private Node2D _entities;
    private Player _player;
    private FxLayer _fx;
    private Hud _hud;
    private Sfx _sfx;
    private readonly List<Orb> _orbs = new();
    private readonly List<Obstacle> _obstacles = new();
    private readonly RandomNumberGenerator _rng = new();

    private float _elapsed;
    private float _scoreFloat;
    private int _score;
    private int _best;
    private int _combo;
    private float _comboTimer;
    private int _hearts;
    private float _scrollX;
    private float _speed;
    private float _spawnTimer;
    private float _countdownT;
    private int _countdownShown = -1;
    private float _shake;
    private float _gameOverT;
    private float _titleT;
    private float _animT;
    private float _trailTimer;
    private float _speedLineTimer;
    private bool _dashPrev;
    private bool _mousePrev;
    private bool _rPrev;
    private float _restartGuard;

    private bool _demo;
    private bool _selftest;
    private bool _shots;
    private float _shotTimer;
    private int _shotIndex;
    private int _selftestFrames;
    private int _orbsCollected;
    private int _hitsTaken;
    private int _nearMisses;

    public override void _Ready()
    {
        _rng.Randomize();
        // Pause action (Esc / P) — defined at runtime so project.godot needs no [input] section.
        if (!InputMap.HasAction("pause_game"))
        {
            InputMap.AddAction("pause_game");
            InputMap.ActionAddEvent("pause_game", new InputEventKey { PhysicalKeycode = Key.Escape });
            InputMap.ActionAddEvent("pause_game", new InputEventKey { PhysicalKeycode = Key.P });
        }
        var args = OS.GetCmdlineArgs();
        var userArgs = OS.GetCmdlineUserArgs();
        _demo = args.Contains("--demo") || userArgs.Contains("--demo") || args.Contains("--autoplay") || userArgs.Contains("--autoplay");
        _selftest = args.Contains("--selftest") || userArgs.Contains("--selftest");
        _shots = args.Contains("--shots") || userArgs.Contains("--shots");
        if (_selftest) _demo = true;

        _sky = new Skyline();
        AddChild(_sky);

        _world = new Node2D();
        AddChild(_world);
        _entities = new Node2D();
        _world.AddChild(_entities);
        _fx = new FxLayer();
        _world.AddChild(_fx);
        _player = new Player();
        _world.AddChild(_player);

        _hud = new Hud();
        AddChild(_hud);
        _sfx = new Sfx();
        AddChild(_sfx);

        ShowTitle();
        GD.Print($"SKYLINE DASH ready. demo={_demo} selftest={_selftest} shots={_shots}");
    }

    private void ShowTitle()
    {
        _state = State.Title;
        _titleT = 0f;
        _speed = 60f;
        _player.Reset(new Vector2(280, 360));
        _player.Visible = true;
        _best = Scores.Best();
        _hud.ShowTitle(Scores.Load());
        _hud.SetScore(0, _best);
        _hud.SetHearts(GameConfig.MaxHearts);
        _hud.SetTime(GameConfig.RunDuration);
        _hud.SetCombo(0, 1);
        _hud.SetDash(true, 0f);
    }

    private void StartRun()
    {
        foreach (var c in _entities.GetChildren()) c.QueueFree();
        _orbs.Clear();
        _obstacles.Clear();
        _elapsed = 0f;
        _scoreFloat = 0f;
        _score = 0;
        _combo = 0;
        _comboTimer = 0f;
        _hearts = GameConfig.MaxHearts;
        _speed = GameConfig.BaseSpeed;
        _spawnTimer = 0.9f;
        _shake = 0f;
        _world.Position = Vector2.Zero;
        _orbsCollected = 0;
        _hitsTaken = 0;
        _nearMisses = 0;
        _player.Reset(new Vector2(280, 360));
        _player.Visible = true;
        _hud.HidePanels();
        _hud.SetScore(0, _best);
        _hud.SetHearts(_hearts);
        _hud.SetTime(GameConfig.RunDuration);
        _hud.SetCombo(0, 1);
        _state = State.Countdown;
        _countdownT = 3.6f;
        _countdownShown = -1;
        SpawnOrbLine(1000, 360);
        _sfx.Play("click");
        GD.Print("SKYLINE DASH run started.");
    }

    private void GameOver(bool timeUp)
    {
        _state = State.GameOver;
        _gameOverT = 0f;
        _restartGuard = 0f;
        _sfx.StopMusic();
        _sfx.Play("gameover");
        int rank = Scores.Add(_score);
        _best = Scores.Best();
        _hud.ShowGameOver(_score, _best, Scores.Load(), rank, timeUp);
        if (!timeUp)
        {
            _fx.Burst(_player.Position, new Color(1f, 0.4f, 0.2f), 40, 520, 6f, 0.8f);
            _fx.Burst(_player.Position, GameConfig.C9Cyan, 24, 380, 5f, 0.7f);
            _shake = 18f;
            _player.Visible = false;
        }
        GD.Print($"SKYLINE DASH game over. timeUp={timeUp} score={_score} orbs={_orbsCollected} hits={_hitsTaken} nearMiss={_nearMisses}");
    }

    private bool Clicked()
    {
        bool pressed = Input.IsMouseButtonPressed(MouseButton.Left);
        bool clicked = pressed && !_mousePrev;
        _mousePrev = pressed;
        return clicked;
    }

    private bool RPressed()
    {
        bool held = Input.IsKeyPressed(Key.R);
        bool pressed = held && !_rPrev;
        _rPrev = held;
        return pressed;
    }

    private bool DashPressed()
    {
        bool held = Input.IsKeyPressed(Key.Space) || Input.IsKeyPressed(Key.Shift);
        bool pressed = held && !_dashPrev;
        _dashPrev = held;
        if (_hud.DashQueued)
        {
            _hud.DashQueued = false;
            pressed = true;
        }
        return pressed;
    }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        _animT += d;
        bool clicked = Clicked();

        // Hide the mouse cursor while flying (keyboard/touch game); show it on menus.
        Input.MouseMode = (_state == State.Playing || _state == State.Countdown)
            ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;

        // Pause toggle — single place, so resume cannot instantly re-pause.
        if (Input.IsActionJustPressed("pause_game"))
        {
            if (_state == State.Playing || _state == State.Countdown) PauseGame();
            else if (_state == State.Paused) ResumeGame();
        }

        switch (_state)
        {
            case State.Title:
            {
                _titleT += d;
                _scrollX += 60f * d;
                _player.Position = new Vector2(280, 360 + Mathf.Sin(_animT * 2f) * 14f);
                if (_demo && _titleT > 4.0f) StartRun();
                else if (Input.IsActionJustPressed("ui_accept") || clicked) StartRun();
                break;
            }
            case State.Countdown:
            {
                _countdownT -= d;
                int n = (int)Math.Ceiling(_countdownT - 0.6f);
                if (n != _countdownShown)
                {
                    _countdownShown = n;
                    if (n >= 1)
                    {
                        _hud.ShowCenter(n.ToString(), Colors.White);
                        _sfx.Play("count");
                    }
                    else
                    {
                        _hud.ShowCenter("GO!", GameConfig.C9Cyan);
                        _sfx.Play("go");
                        _sfx.StartMusic();
                    }
                }
                _scrollX += 120f * d;
                if (_countdownT <= 0f)
                {
                    _state = State.Playing;
                    _hud.HideCenter();
                }
                break;
            }
            case State.Playing:
            {
                if (RPressed()) { StartRun(); break; }
                UpdatePlaying(d);
                break;
            }
            case State.Paused:
            {
                if (Input.IsActionJustPressed("ui_accept")) ResumeGame();
                break;
            }
            case State.GameOver:
            {
                _gameOverT += d;
                _restartGuard += d;
                _scrollX += 30f * d;
                if (_selftest)
                {
                    if (_gameOverT > 1.0f) FinishSelfTest();
                }
                else if (_demo && _gameOverT > 3f) StartRun();
                else if (_restartGuard > 0.8f && (Input.IsActionJustPressed("ui_accept") || RPressed() || clicked)) StartRun();
                break;
            }
        }

        _sky.ScrollX = _scrollX;

        // Screen shake decay.
        if (_shake > 0f)
        {
            _shake = Mathf.Max(0f, _shake - d * 34f);
            _world.Position = new Vector2(_rng.RandfRange(-_shake, _shake), _rng.RandfRange(-_shake, _shake));
            if (_shake <= 0f) _world.Position = Vector2.Zero;
        }

        // Screenshots for the demo video / store art.
        if (_shots && _state == State.Playing)
        {
            _shotTimer += d;
            if (_shotTimer >= 5f)
            {
                _shotTimer = 0f;
                SaveShot();
            }
        }

        if (_selftest)
        {
            _selftestFrames++;
            if (_selftestFrames > 60 * 240) FinishSelfTest(); // safety: ~4 min wall cap
        }
    }

    private void PauseGame()
    {
        if (_state != State.Playing && _state != State.Countdown) return;
        _prePauseState = _state;
        _state = State.Paused;
        _hud.ShowPause(true);
        _sfx.SetMusicPaused(true);
    }

    private void ResumeGame()
    {
        _state = _prePauseState;
        _hud.ShowPause(false);
        _sfx.SetMusicPaused(false);
    }

    private void FinishSelfTest()
    {
        GD.Print($"SELFTEST RESULT frames={_selftestFrames} elapsed={_elapsed:F1} score={_score} orbs={_orbsCollected} hits={_hitsTaken} nearMiss={_nearMisses} state={_state} orbsAlive={_orbs.Count} obstaclesAlive={_obstacles.Count}");
        GetTree().Quit();
    }

    private void SaveShot()
    {
        var tex = GetViewport().GetTexture();
        if (tex == null) return;
        var img = tex.GetImage();
        if (img == null) return;
        DirAccess.MakeDirRecursiveAbsolute("/tmp/skyline-shots");
        string path = $"/tmp/skyline-shots/shot_{_shotIndex:D2}.png";
        img.SavePng(path);
        GD.Print($"SHOT saved {path}");
        _shotIndex++;
    }

    private Vector2 ReadMoveInput()
    {
        var input = Vector2.Zero;
        if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) input.Y -= 1;
        if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) input.Y += 1;
        if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) input.X -= 1;
        if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) input.X += 1;
        if (_hud.TouchDir.Length() > 0.1f) input += _hud.TouchDir;
        if (input.Length() > 1f) input = input.Normalized();
        return input;
    }

    private void UpdatePlaying(float d)
    {
        _elapsed += d;
        _speed = Mathf.Min(GameConfig.MaxSpeed, GameConfig.BaseSpeed + _elapsed * 5.5f);
        _scrollX += _speed * d;

        // Survival trickle: +2 points per second alive.
        _scoreFloat += d * 2f;

        // Combo timeout.
        if (_combo > 0)
        {
            _comboTimer -= d;
            if (_comboTimer <= 0f) { _combo = 0; _hud.SetCombo(0, 1); }
        }

        // Player input: manual first, autopilot (demo/attract) when idle.
        Vector2 input = ReadMoveInput();
        bool dash = DashPressed();
        if (_demo && input.Length() < 0.1f)
        {
            input = Autopilot();
            if (AutopilotDash()) dash = true;
        }
        _player.MoveInput = input;
        _player.DashRequested = dash;
        if (_player.JustDashed)
        {
            _sfx.Play("dash");
            _fx.Burst(_player.Position + new Vector2(-20, 0), GameConfig.C9Cyan, 12, 260, 4f, 0.4f);
        }

        // Trail + speed lines.
        _trailTimer -= d;
        if (_player.Velocity.Length() > 320f && _trailTimer <= 0f)
        {
            _trailTimer = 0.022f;
            _fx.TrailDot(_player.Position + new Vector2(-26, 0), new Color(0f, 0.85f, 1f, 0.7f), 4.5f);
        }
        _speedLineTimer -= d;
        if (_speed > 460f && _speedLineTimer <= 0f)
        {
            _speedLineTimer = 0.14f;
            _fx.SpeedLine(new Vector2(1300, _rng.RandfRange(40, 680)), 60f);
        }

        // Spawning.
        _spawnTimer -= d;
        if (_spawnTimer <= 0f)
        {
            SpawnPattern();
            _spawnTimer = Mathf.Max(0.55f, 0.95f - _elapsed * 0.005f);
        }

        // Move + cull entities.
        for (int i = _orbs.Count - 1; i >= 0; i--)
        {
            var o = _orbs[i];
            o.Position = new Vector2(o.Position.X - _speed * d, o.Position.Y);
            if (o.Position.X < -160) { o.QueueFree(); _orbs.RemoveAt(i); }
        }
        for (int i = _obstacles.Count - 1; i >= 0; i--)
        {
            var ob = _obstacles[i];
            ob.Position = new Vector2(ob.Position.X - _speed * d, ob.Position.Y);
            if (ob.Position.X < -220) { ob.QueueFree(); _obstacles.RemoveAt(i); }
        }

        // Orb collection.
        for (int i = _orbs.Count - 1; i >= 0; i--)
        {
            var o = _orbs[i];
            if (_player.Position.DistanceTo(o.Position) < GameConfig.PlayerRadius + 15f)
            {
                _orbsCollected++;
                _combo++;
                _comboTimer = GameConfig.ComboWindow;
                int mult = GameConfig.ComboMultiplier(_combo);
                int pts = 10 * mult;
                _scoreFloat += pts;
                _hud.Popup(o.Position, $"+{pts}" + (mult > 1 ? $"  x{mult}" : ""), mult > 1 ? GameConfig.NeonGold : GameConfig.C9Cyan);
                _sfx.Play("pickup", 1f + Mathf.Min(_combo, 20) * 0.03f);
                _fx.Burst(o.Position, GameConfig.C9Cyan, 10, 240, 4f, 0.45f);
                o.QueueFree();
                _orbs.RemoveAt(i);
            }
        }

        // Obstacle hits + near-miss.
        for (int i = _obstacles.Count - 1; i >= 0; i--)
        {
            var ob = _obstacles[i];
            float rightEdge = ob.ObstacleKind == Obstacle.Kind.Mine
                ? ob.Position.X + 27f : ob.HitRect().End.X;
            if (!ob.Counted && rightEdge < _player.Position.X - 30f)
            {
                ob.Counted = true;
                float dist = ob.DistanceTo(_player.Position);
                if (dist < 130f && _hearts > 0)
                {
                    _nearMisses++;
                    _scoreFloat += 15;
                    _hud.Popup(_player.Position + new Vector2(30, -40), "CLOSE! +15", GameConfig.NeonGold);
                    _sfx.Play("nearmiss");
                }
            }
            if (_player.InvulnTimer <= 0f && ob.HitsPlayer(_player.Position, GameConfig.PlayerRadius))
            {
                _hitsTaken++;
                _hearts--;
                _combo = 0;
                _comboTimer = 0f;
                _player.GrantInvuln(1.5f);
                _shake = 16f;
                _hud.Flash();
                _sfx.Play("hit");
                _fx.Burst(_player.Position, new Color(1f, 0.3f, 0.25f), 26, 420, 5f, 0.6f);
                _hud.SetHearts(_hearts);
                if (_hearts <= 0)
                {
                    GameOver(timeUp: false);
                    return;
                }
            }
        }

        // HUD.
        _score = (int)_scoreFloat;
        _hud.SetScore(_score, _best);
        _hud.SetTime(GameConfig.RunDuration - _elapsed);
        _hud.SetCombo(_combo, GameConfig.ComboMultiplier(_combo));
        _hud.SetDash(_player.DashCooldownTimer <= 0f, _player.DashCooldownTimer / GameConfig.DashCooldown);

        // Time up.
        if (_elapsed >= GameConfig.RunDuration)
        {
            _score = (int)_scoreFloat;
            GameOver(timeUp: true);
        }
    }

    // ---- Spawning ----

    private void SpawnPattern()
    {
        float t = _elapsed;
        int roll = _rng.RandiRange(0, 99);
        if (t < 8)
        {
            if (roll < 55) SpawnOrbLine(1360, _rng.RandfRange(140, 600));
            else SpawnBuildingPair();
        }
        else if (t < 25)
        {
            if (roll < 40) SpawnOrbLine(1360, _rng.RandfRange(140, 600));
            else if (roll < 65) SpawnOrbArc();
            else if (roll < 85) SpawnBuildingPair();
            else SpawnMineField();
        }
        else
        {
            if (roll < 30) SpawnOrbLine(1360, _rng.RandfRange(140, 600));
            else if (roll < 50) SpawnOrbArc();
            else if (roll < 72) SpawnBuildingPair();
            else if (roll < 88) SpawnMineField();
            else SpawnBillboardRun();
        }
    }

    private void AddOrb(float x, float y)
    {
        var o = new Orb { Position = new Vector2(x, y), BaseY = y, BobPhase = _rng.RandfRange(0, 6.28f) };
        _entities.AddChild(o);
        _orbs.Add(o);
    }

    private void AddObstacle(Obstacle.Kind kind, float x, float y, float w, float h)
    {
        var ob = new Obstacle
        {
            ObstacleKind = kind,
            Position = new Vector2(x, y),
            W = w,
            H = h,
            BobPhase = _rng.RandfRange(0, 6.28f),
        };
        _entities.AddChild(ob);
        _obstacles.Add(ob);
    }

    private void SpawnOrbLine(float x0, float y)
    {
        int n = _rng.RandiRange(4, 6);
        for (int i = 0; i < n; i++) AddOrb(x0 + i * 72, y);
    }

    private void SpawnOrbArc()
    {
        float cy = _rng.RandfRange(220, 500);
        float amp = 95f * (_rng.RandfRange(0, 1) < 0.5f ? 1 : -1);
        for (int i = 0; i < 5; i++)
            AddOrb(1360 + i * 70, cy + Mathf.Sin(i / 4f * Mathf.Pi) * amp);
    }

    /// <summary>Building from the ground + holo panel from the top, with a guaranteed 200px corridor and an orb trail through it.</summary>
    private void SpawnBuildingPair()
    {
        float gy = _rng.RandfRange(250, 510); // corridor centre
        float buildingH = GameConfig.GroundY - (gy + 100f);
        float holoH = gy - 100f;
        float bx = 1360 + _rng.RandfRange(-10, 30);
        AddObstacle(Obstacle.Kind.Building, bx, GameConfig.GroundY, _rng.RandfRange(95, 150), buildingH);
        AddObstacle(Obstacle.Kind.Holo, bx + _rng.RandfRange(-20, 20), 0, _rng.RandfRange(100, 170), holoH);
        for (int i = 0; i < 3; i++) AddOrb(1400 + i * 70, gy);
    }

    private void SpawnMineField()
    {
        int n = _rng.RandiRange(2, 3);
        float safeY = _rng.RandfRange(0, 1) < 0.5f ? 170f : 550f;
        float prevY = -999f;
        for (int i = 0; i < n; i++)
        {
            float y = _rng.RandfRange(150, 590);
            if (Mathf.Abs(y - prevY) < 150) y = Mathf.Clamp(y + 180, 150, 590);
            prevY = y;
            AddObstacle(Obstacle.Kind.Mine, 1380 + i * 135, y, 54, 54);
        }
        for (int i = 0; i < 3; i++) AddOrb(1420 + i * 70, safeY);
    }

    private void SpawnBillboardRun()
    {
        float y = _rng.RandfRange(200, 520);
        AddObstacle(Obstacle.Kind.Billboard, 1400, y, 150, 92);
        float orbY = y > 360 ? y - 170 : y + 170;
        orbY = Mathf.Clamp(orbY, 120, 620);
        for (int i = 0; i < 4; i++) AddOrb(1400 + i * 70, orbY);
    }

    // ---- Autopilot (booth attract mode + self-test driver) ----

    private Vector2 Autopilot()
    {
        Vector2 target = _player.Position;
        Orb best = null;
        foreach (var o in _orbs)
        {
            if (o.Position.X < _player.Position.X - 10) continue;
            if (best == null || o.Position.X < best.Position.X) best = o;
        }
        if (best != null) target = new Vector2(best.Position.X, best.BaseY);

        foreach (var ob in _obstacles)
        {
            float dx = ob.Position.X - _player.Position.X;
            if (dx < -40 || dx > 320) continue;
            if (ob.ObstacleKind == Obstacle.Kind.Building)
            {
                float top = GameConfig.GroundY - ob.H;
                if (_player.Position.Y > top - 100) target.Y = top - 120;
            }
            else if (ob.ObstacleKind == Obstacle.Kind.Holo)
            {
                float bottom = ob.H;
                if (_player.Position.Y < bottom + 100) target.Y = bottom + 120;
            }
            else
            {
                float dy = ob.Position.Y - _player.Position.Y;
                if (Mathf.Abs(dy) < 120)
                    target.Y = ob.Position.Y + (dy >= 0 ? -140 : 140);
            }
        }
        target.Y = Mathf.Clamp(target.Y, 80, 650);
        Vector2 dir = target - _player.Position;
        if (dir.Length() < 14) return Vector2.Zero;
        return dir.Normalized();
    }

    private bool AutopilotDash()
    {
        if (_player.DashCooldownTimer > 0f) return false;
        foreach (var ob in _obstacles)
        {
            float dx = ob.Position.X - _player.Position.X;
            if (dx > 0 && dx < 170 && ob.ObstacleKind == Obstacle.Kind.Mine &&
                Mathf.Abs(ob.Position.Y - _player.Position.Y) < 90)
                return true;
        }
        return false;
    }
}
