namespace ProDAW.Core.Plugins;

public interface IPlugin : IDisposable
{
    Guid Id { get; }
    string Name { get; }
    string Category { get; }
    bool IsInstrument { get; }
    PluginFormat Format { get; }
    void Process(float[] left, float[] right, int sampleCount, int sampleRate);
    void ProcessMidi(byte[] midiData, int offset, int count);
    void SetParameter(string name, float value);
    float GetParameter(string name);
    IReadOnlyDictionary<string, float> GetPreset();
    void LoadPreset(IReadOnlyDictionary<string, float> preset);
}

public enum PluginFormat { BuiltIn, Vst2, Vst3, Clap }
