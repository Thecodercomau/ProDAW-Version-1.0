using ProDAW.Core.Plugins;

namespace ProDAW.Plugins.Instruments;

public sealed class FmSynth : IPlugin
{
    private readonly Operator[] _operators = Enumerable.Range(0, 6).Select(_ => new Operator()).ToArray();
    private int _algorithm = 0;
    private readonly Dictionary<string, float> _params = new() { ["algorithm"] = 0 };

    public Guid Id { get; } = Guid.NewGuid();
    public string Name => "FM Synth";
    public string Category => "Instrument";
    public bool IsInstrument => true;
    public PluginFormat Format => PluginFormat.BuiltIn;

    public void Process(float[] left, float[] right, int sampleCount, int sampleRate)
    {
        _algorithm = (int)_params["algorithm"];
        for (var i = 0; i < sampleCount; i++)
        {
            var mod = _operators[1].Next(sampleRate) * _operators[1].Envelope;
            var carrier = _operators[0].Next(sampleRate, mod);
            left[i] += carrier * 0.25f;
            right[i] += carrier * 0.25f;
        }
    }

    public void ProcessMidi(byte[] midiData, int offset, int count) { }
    public void SetParameter(string name, float value) => _params[name] = value;
    public float GetParameter(string name) => _params.GetValueOrDefault(name);
    public IReadOnlyDictionary<string, float> GetPreset() => _params;
    public void LoadPreset(IReadOnlyDictionary<string, float> preset) { foreach (var kv in preset) _params[kv.Key] = kv.Value; }
    public void Dispose() { }

    private sealed class Operator
    {
        public float Envelope = 1f;
        private double _phase;
        public float Next(int sampleRate, float mod = 0)
        {
            _phase += (440 + mod * 200) / sampleRate;
            return (float)Math.Sin(_phase * Math.PI * 2);
        }
    }
}
