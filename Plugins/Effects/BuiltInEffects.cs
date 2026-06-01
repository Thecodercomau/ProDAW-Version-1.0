using ProDAW.Core.Audio;
using ProDAW.Core.Plugins;

namespace ProDAW.Plugins.Effects;

public abstract class EffectBase : IPlugin, IPluginProcessor
{
    protected readonly Dictionary<string, float> Params = new();
    public abstract string Name { get; }
    public Guid Id { get; } = Guid.NewGuid();
    public string Category => "Effect";
    public bool IsInstrument => false;
    public PluginFormat Format => PluginFormat.BuiltIn;

    public abstract void Process(float[] left, float[] right, int sampleCount, int sampleRate);
    public void Process(float[] left, float[] right, int sampleCount) =>
        Process(left, right, sampleCount, 44100);

    public void ProcessMidi(byte[] midiData, int offset, int count) { }
    public void SetParameter(string name, float value) => Params[name] = value;
    public float GetParameter(string name) => Params.GetValueOrDefault(name);
    public IReadOnlyDictionary<string, float> GetPreset() => Params;
    public void LoadPreset(IReadOnlyDictionary<string, float> preset) { foreach (var kv in preset) Params[kv.Key] = kv.Value; }
    public virtual void Dispose() { }
}

public sealed class CompressorEffect : EffectBase
{
    public override string Name => "Compressor";
    public CompressorEffect() { Params["threshold"] = 0.5f; Params["ratio"] = 4f; }

    public override void Process(float[] left, float[] right, int sampleCount, int sampleRate)
    {
        var thresh = Params["threshold"];
        for (var i = 0; i < sampleCount; i++)
        {
            left[i] = Compress(left[i], thresh);
            right[i] = Compress(right[i], thresh);
        }
    }

    private static float Compress(float sample, float threshold) =>
        Math.Abs(sample) > threshold ? Math.Sign(sample) * (threshold + (Math.Abs(sample) - threshold) / 4f) : sample;
}

public sealed class ReverbEffect : EffectBase
{
    private readonly float[] _delay = new float[44100];
    private int _writePos;

    public override string Name => "Reverb";
    public ReverbEffect() { Params["mix"] = 0.3f; Params["size"] = 0.5f; }

    public override void Process(float[] left, float[] right, int sampleCount, int sampleRate)
    {
        var mix = Params["mix"];
        var delaySamples = (int)(Params["size"] * sampleRate * 0.05);
        for (var i = 0; i < sampleCount; i++)
        {
            var delayed = _delay[(_writePos - delaySamples + _delay.Length) % _delay.Length];
            _delay[_writePos] = (left[i] + right[i]) * 0.5f;
            _writePos = (_writePos + 1) % _delay.Length;
            left[i] = left[i] * (1 - mix) + delayed * mix;
            right[i] = right[i] * (1 - mix) + delayed * mix;
        }
    }
}

public sealed class DelayEffect : EffectBase
{
    private readonly float[] _buffer = new float[88200];
    private int _pos;

    public override string Name => "Delay";
    public DelayEffect() { Params["time"] = 0.25f; Params["feedback"] = 0.4f; Params["mix"] = 0.35f; }

    public override void Process(float[] left, float[] right, int sampleCount, int sampleRate)
    {
        var delaySamples = (int)(Params["time"] * sampleRate);
        var fb = Params["feedback"];
        var mix = Params["mix"];
        for (var i = 0; i < sampleCount; i++)
        {
            var read = _buffer[(_pos - delaySamples + _buffer.Length) % _buffer.Length];
            var mono = (left[i] + right[i]) * 0.5f;
            _buffer[_pos] = mono + read * fb;
            _pos = (_pos + 1) % _buffer.Length;
            left[i] = left[i] * (1 - mix) + read * mix;
            right[i] = right[i] * (1 - mix) + read * mix;
        }
    }
}

public sealed class ParametricEqEffect : EffectBase
{
    public override string Name => "Parametric EQ";
    public ParametricEqEffect() { Params["low"] = 1f; Params["mid"] = 1f; Params["high"] = 1f; }

    public override void Process(float[] left, float[] right, int sampleCount, int sampleRate)
    {
        var g = (Params["low"] + Params["mid"] + Params["high"]) / 3f;
        for (var i = 0; i < sampleCount; i++)
        {
            left[i] *= g;
            right[i] *= g;
        }
    }
}

public sealed class DistortionEffect : EffectBase
{
    public override string Name => "Distortion";
    public DistortionEffect() { Params["drive"] = 0.5f; }

    public override void Process(float[] left, float[] right, int sampleCount, int sampleRate)
    {
        var drive = 1 + Params["drive"] * 10;
        for (var i = 0; i < sampleCount; i++)
        {
            left[i] = (float)Math.Tanh(left[i] * drive);
            right[i] = (float)Math.Tanh(right[i] * drive);
        }
    }
}

public static class EffectRegistry
{
    public static IEnumerable<IPlugin> CreateAll() =>
    [
        new CompressorEffect(),
        new ReverbEffect(),
        new DelayEffect(),
        new ParametricEqEffect(),
        new DistortionEffect()
    ];
}
