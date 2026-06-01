using ProDAW.Core.Models;
using ProDAW.Core.Plugins;

namespace ProDAW.Plugins.Instruments;

public sealed class DrumMachine : IPlugin
{
    private Pattern? _pattern;
    private int _currentStep;
    private double _samplesPerStep;
    private double _sampleCounter;

    public Guid Id { get; } = Guid.NewGuid();
    public string Name => "Drum Machine";
    public string Category => "Instrument";
    public bool IsInstrument => true;
    public PluginFormat Format => PluginFormat.BuiltIn;

    public void SetPattern(Pattern pattern) => _pattern = pattern;

    public void Process(float[] left, float[] right, int sampleCount, int sampleRate)
    {
        if (_pattern is null) return;
        _samplesPerStep = 60.0 / 120 / 4 * sampleRate;
        for (var i = 0; i < sampleCount; i++)
        {
            if (_sampleCounter >= _samplesPerStep)
            {
                _sampleCounter = 0;
                TriggerStep(_currentStep);
                _currentStep = (_currentStep + 1) % _pattern.LengthSteps;
            }
            _sampleCounter++;
        }
    }

    private void TriggerStep(int step)
    {
        if (_pattern is null) return;
        foreach (var ch in _pattern.Channels)
        {
            if (!ch.Steps[step % ch.Steps.Length]) continue;
            if (Random.Shared.NextDouble() > ch.Probabilities[step % ch.Probabilities.Length]) continue;
        }
    }

    public void ProcessMidi(byte[] midiData, int offset, int count) { }
    public void SetParameter(string name, float value) { }
    public float GetParameter(string name) => 0;
    public IReadOnlyDictionary<string, float> GetPreset() => new Dictionary<string, float>();
    public void LoadPreset(IReadOnlyDictionary<string, float> preset) { }
    public void Dispose() { }
}
