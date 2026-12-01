using Godot;
using System.Collections.Generic;

/// <summary>
/// Sound effects + music. All audio is synthesized WAV (see tools/gen_audio.py)
/// — no licensed or third-party audio. Missing files degrade to silence.
/// </summary>
public partial class Sfx : Node
{
    private readonly Dictionary<string, AudioStreamPlayer> _players = new();
    private AudioStreamPlayer _music;
    private readonly RandomNumberGenerator _rng = new();

    public override void _Ready()
    {
        _rng.Randomize();
        Load("pickup", "res://assets/audio/pickup.wav", -8f);
        Load("dash", "res://assets/audio/dash.wav", -10f);
        Load("hit", "res://assets/audio/hit.wav", -6f);
        Load("nearmiss", "res://assets/audio/nearmiss.wav", -12f);
        Load("count", "res://assets/audio/count.wav", -10f);
        Load("go", "res://assets/audio/go.wav", -8f);
        Load("gameover", "res://assets/audio/gameover.wav", -8f);
        Load("click", "res://assets/audio/click.wav", -12f);

        _music = new AudioStreamPlayer { VolumeDb = -20f };
        if (ResourceLoader.Exists("res://assets/audio/music.wav"))
        {
            var wav = GD.Load<AudioStreamWav>("res://assets/audio/music.wav");
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            wav.LoopBegin = 0;
            wav.LoopEnd = wav.Data.Length / 2; // 16-bit mono: bytes / 2 = frames
            _music.Stream = wav;
        }
        AddChild(_music);
    }

    private void Load(string name, string path, float volumeDb)
    {
        if (!ResourceLoader.Exists(path))
        {
            GD.PushWarning($"Sfx: missing audio file {path}, sound '{name}' disabled.");
            return;
        }
        var player = new AudioStreamPlayer
        {
            Stream = GD.Load<AudioStream>(path),
            VolumeDb = volumeDb,
        };
        AddChild(player);
        _players[name] = player;
    }

    public void Play(string name, float pitch = 1f)
    {
        if (!_players.TryGetValue(name, out var player)) return;
        player.PitchScale = pitch * _rng.RandfRange(0.97f, 1.03f);
        player.Play();
    }

    public void StartMusic()
    {
        if (_music.Stream != null && !_music.Playing) _music.Play();
    }

    public void StopMusic()
    {
        if (_music.Playing) _music.Stop();
    }

    public void SetMusicPaused(bool paused)
    {
        _music.StreamPaused = paused;
    }
}
