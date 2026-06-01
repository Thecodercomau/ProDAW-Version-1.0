using ProDAW.Core.Plugins;

namespace ProDAW.Plugins.Instruments;

public sealed class Sampler : IPlugin
{
    private readonly Dictionary<int, SampleZone> _zones = new();
    private readonly Dictionary<string, float> _params = new();

    public Guid Id { get; } = Guid.NewGuid();
    public string Name => "Sampler";
    public string Category => "Instrument";
    public bool IsInstrument => true;
    public PluginFormat Format => PluginFormat.BuiltIn;

    public void LoadSample(int rootNote, float[] data, int sampleRate)
    {
        _zones[rootNote] = new SampleZone { Data = data, SampleRate = sampleRate, Root = rootNote };
    }

    public void Process(float[] left, float[] right, int sampleCount, int sampleRate)
    {
        foreach (var zone in _zones.Values)
            zone.Process(left, right, sampleCount);
    }

    public void ProcessMidi(byte[] midiData, int offset, int count) { }
    public void SetParameter(string name, float value) => _params[name] = value;
    public float GetParameter(string name) => _params.GetValueOrDefault(name);
    public IReadOnlyDictionary<string, float> GetPreset() => _params;
    public void LoadPreset(IReadOnlyDictionary<string, float> preset) { foreach (var kv in preset) _params[kv.Key] = kv.Value; }
    public void Dispose() => _zones.Clear();

    private sealed class SampleZone
    {
        public float[] Data { get; set; } = [];
        public int SampleRate { get; set; }
        public int Root { get; set; }
        private int _position;

        public void Process(float[] left, float[] right, int count)
        {
            for (var i = 0; i < count && _position < Data.Length; i++, _position++)
            {
                var s = Data[_position];
                left[i] += s * 0.5f;
                right[i] += s * 0.5f;
            }
        }
    }
}
