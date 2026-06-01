using ProDAW.Core.Models;
using ProDAW.Core.Plugins;

namespace ProDAW.Plugins.Instruments;

public sealed class AnalogSynth : IPlugin
{
    private readonly Dictionary<string, float> _params = new()
    {
        ["osc1_wave"] = 0,
        ["osc2_wave"] = 1,
        ["filter_type"] = 0,
        ["filter_cutoff"] = 0.7f,
        ["filter_resonance"] = 0.3f,
        ["attack"] = 0.01f,
        ["decay"] = 0.2f,
        ["sustain"] = 0.6f,
        ["release"] = 0.4f,
        ["lfo_rate"] = 4f,
        ["lfo_depth"] = 0.1f
    };

    private readonly List<Voice> _voices = [];
    private double _phase;
    private double _lfoPhase;

    public Guid Id { get; } = Guid.NewGuid();
    public string Name => "Analog Synth";
    public string Category => "Instrument";
    public bool IsInstrument => true;
    public PluginFormat Format => PluginFormat.BuiltIn;

    public void ProcessMidi(byte[] midiData, int offset, int count) { }

    public void Process(float[] left, float[] right, int sampleCount, int sampleRate)
    {
        _voices.RemoveAll(v => v.IsReleased);
        var lfoRate = _params["lfo_rate"];
        for (var i = 0; i < sampleCount; i++)
        {
            _lfoPhase += lfoRate / sampleRate;
            var lfo = (float)Math.Sin(_lfoPhase * Math.PI * 2) * _params["lfo_depth"];
            float sample = 0;
            foreach (var voice in _voices)
                sample += voice.Process(sampleRate, _params, lfo);
            left[i] += sample * 0.3f;
            right[i] += sample * 0.3f;
        }
    }

    public void NoteOn(int note, int velocity) =>
        _voices.Add(new Voice(note, velocity / 127f, _params));

    public void SetParameter(string name, float value) => _params[name] = value;
    public float GetParameter(string name) => _params.GetValueOrDefault(name);
    public IReadOnlyDictionary<string, float> GetPreset() => _params;
    public void LoadPreset(IReadOnlyDictionary<string, float> preset)
    {
        foreach (var kv in preset) _params[kv.Key] = kv.Value;
    }

    public void Dispose() => _voices.Clear();

    private sealed class Voice
    {
        private readonly int _note;
        private readonly float _velocity;
        private double _phase;
        private float _env;
        private readonly float _attack, _decay, _sustain, _release;
        private bool _released;
        private float _releaseProgress;

        public Voice(int note, float velocity, Dictionary<string, float> p)
        {
            _note = note;
            _velocity = velocity;
            _attack = p["attack"];
            _decay = p["decay"];
            _sustain = p["sustain"];
            _release = p["release"];
            _env = 0;
        }

        public bool IsReleased => _released && _releaseProgress >= 1f;

        public float Process(int sampleRate, Dictionary<string, float> p, float lfo)
        {
            var freq = 440 * Math.Pow(2, (_note - 69) / 12.0);
            _phase += freq / sampleRate;
            var wave = (WaveformType)(int)p["osc1_wave"];
            var raw = Oscillator(wave, _phase) * _velocity;
            var cutoff = p["filter_cutoff"] + lfo;
            raw *= LowPass(raw, cutoff, p["filter_resonance"]);
            UpdateEnvelope(sampleRate);
            return raw * _env;
        }

        private void UpdateEnvelope(int sampleRate)
        {
            var step = 1f / sampleRate;
            if (!_released)
            {
                if (_env < 1f) _env = Math.Min(1f, _env + step / Math.Max(0.001f, _attack));
                else if (_env > _sustain) _env = Math.Max(_sustain, _env - step / Math.Max(0.001f, _decay));
            }
            else
            {
                _releaseProgress += step / Math.Max(0.001f, _release);
                _env = Math.Max(0, _env - step / Math.Max(0.001f, _release));
            }
        }

        private static float Oscillator(WaveformType type, double phase) => type switch
        {
            WaveformType.Sine => (float)Math.Sin(phase * Math.PI * 2),
            WaveformType.Saw => (float)(2 * (phase % 1) - 1),
            WaveformType.Square => phase % 1 < 0.5 ? 1f : -1f,
            WaveformType.Triangle => (float)(4 * Math.Abs(phase % 1 - 0.5) - 1),
            _ => (float)(Random.Shared.NextDouble() * 2 - 1)
        };

        private static float LowPass(float input, float cutoff, float res) =>
            input * cutoff + res * 0.1f * (1 - cutoff);
    }
}
