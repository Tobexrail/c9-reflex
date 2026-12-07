using System.Collections.Generic;
using Godot;

/// <summary>
/// Synthesized sound effects — every blip is generated in code as a 16-bit PCM
/// AudioStreamWav. No audio files, no licensed audio.
/// </summary>
public partial class Sfx : Node
{
    private const int MixRate = 22050;

    private readonly List<AudioStreamPlayer> _players = new();
    private readonly Dictionary<string, AudioStreamWav> _cache = new();
    private int _nextPlayer;

    public override void _Ready()
    {
        for (int i = 0; i < 8; i++)
        {
            var p = new AudioStreamPlayer();
            p.VolumeDb = -8.0f;
            AddChild(p);
            _players.Add(p);
        }
    }

    public void PlayHit(bool bonus = false)
    {
        Play(bonus ? Tone("hit-bonus", 1320f, 880f, 0.09f) : Tone("hit", 880f, 660f, 0.08f));
    }

    public void PlayComboUp() => Play(Tone("combo", 660f, 1320f, 0.14f));

    public void PlayDecoy() => Play(Tone("decoy", 220f, 110f, 0.22f, square: true));

    public void PlayMiss() => Play(Tone("miss", 300f, 200f, 0.05f, vol: 0.15f));

    public void PlayCount() => Play(Tone("count", 440f, 440f, 0.10f));

    public void PlayGo() => Play(Tone("go", 880f, 880f, 0.22f));

    public void PlayEnd() => Play(Melody("end", new float[] { 523f, 659f, 784f }, 0.14f));

    private void Play(AudioStreamWav stream)
    {
        if (stream == null)
        {
            return;
        }

        AudioStreamPlayer p = null;
        for (int i = 0; i < _players.Count; i++)
        {
            int idx = (_nextPlayer + i) % _players.Count;
            if (!_players[idx].Playing)
            {
                p = _players[idx];
                _nextPlayer = (idx + 1) % _players.Count;
                break;
            }
        }

        p ??= _players[_nextPlayer];
        _nextPlayer = (_nextPlayer + 1) % _players.Count;
        p.Stream = stream;
        p.Play();
    }

    private AudioStreamWav Tone(string key, float f0, float f1, float dur, float vol = 0.4f, bool square = false)
    {
        if (_cache.TryGetValue(key, out AudioStreamWav cached))
        {
            return cached;
        }

        int frames = (int)(MixRate * dur);
        byte[] data = new byte[frames * 2];
        float phase = 0f;
        for (int i = 0; i < frames; i++)
        {
            float frac = (float)i / frames;
            float freq = Mathf.Lerp(f0, f1, frac);
            phase += Mathf.Tau * freq / MixRate;
            float env = 1.0f - frac;
            float s = square ? Mathf.Sign(Mathf.Sin(phase)) : Mathf.Sin(phase);
            short v = (short)(s * env * vol * short.MaxValue);
            data[i * 2] = (byte)(v & 0xFF);
            data[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
        }

        var wav = new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = MixRate,
            Stereo = false,
            Data = data
        };
        _cache[key] = wav;
        return wav;
    }

    private AudioStreamWav Melody(string key, float[] freqs, float noteDur, float vol = 0.4f)
    {
        if (_cache.TryGetValue(key, out AudioStreamWav cached))
        {
            return cached;
        }

        int perNote = (int)(MixRate * noteDur);
        int frames = perNote * freqs.Length;
        byte[] data = new byte[frames * 2];
        float phase = 0f;
        for (int n = 0; n < freqs.Length; n++)
        {
            for (int i = 0; i < perNote; i++)
            {
                float frac = (float)i / perNote;
                phase += Mathf.Tau * freqs[n] / MixRate;
                float env = 1.0f - frac * 0.7f;
                short v = (short)(Mathf.Sin(phase) * env * vol * short.MaxValue);
                int idx = (n * perNote + i) * 2;
                data[idx] = (byte)(v & 0xFF);
                data[idx + 1] = (byte)((v >> 8) & 0xFF);
            }
        }

        var wav = new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = MixRate,
            Stereo = false,
            Data = data
        };
        _cache[key] = wav;
        return wav;
    }
}
