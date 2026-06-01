using ProDAW.Core.Plugins;

namespace ProDAW.Plugins.Instruments;

public sealed class WavetableSynth : IPlugin
{
    private readonly float[][] _tables;
    private float _morph;
    private readonly Dictionary<string, float> _params = new() { ["morph"] = 0, ["cutoff"] = 0.8f };

    public Guid Id { get; } = Guid.NewGuid();
    public string Name => "Wavetable Synth";
    public string Category => "Instrument";
    public bool IsInstrument => true;
    public PluginFormat Format => PluginFormat.BuiltIn;

    public WavetableSynth()
    {
        _tables = [GenerateTable(0), GenerateTable(1), GenerateTable(2)];
    }

    public void Process(float[] left, float[] right, int sampleCount, int sampleRate)
    {
        _morph = _params["morph"];
        for (var i = 0; i < sampleCount; i++)
        {
            var t = (_morph * (_tables.Length - 1)) % 1f;
            var idx = (int)(_morph * (_tables.Length - 1));
            var s = _tables[idx][i % 256] * (1 - t) + _tables[Math.Min(idx + 1, _tables.Length - 1)][i % 256] * t;
            left[i] += s * 0.2f;
            right[i] += s * 0.2f;
        }
    }

    public void ProcessMidi(byte[] midiData, int offset, int count) { }
    public void SetParameter(string name, float value) => _params[name] = value;
    public float GetParameter(string name) => _params.GetValueOrDefault(name);
    public IReadOnlyDictionary<string, float> GetPreset() => _params;
    public void LoadPreset(IReadOnlyDictionary<string, float> preset) { foreach (var kv in preset) _params[kv.Key] = kv.Value; }
    public void Dispose() { }

    private static float[] GenerateTable(int seed)
    {
        var table = new float[256];
        for (var i = 0; i < 256; i++)
            table[i] = (float)Math.Sin((i + seed * 40) / 256.0 * Math.PI * 4);
        return table;
    }
}
