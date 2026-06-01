namespace ProDAW.Core.Models;

public sealed class DawProject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Untitled Project";
    public string FilePath { get; set; } = string.Empty;
    public double Tempo { get; set; } = 120;
    public int TimeSignatureNumerator { get; set; } = 4;
    public int TimeSignatureDenominator { get; set; } = 4;
    public int SampleRate { get; set; } = 44100;
    public int BitDepth { get; set; } = 24;
    public int BufferSize { get; set; } = 512;
    public bool LoopEnabled { get; set; }
    public double LoopStartBeat { get; set; }
    public double LoopEndBeat { get; set; } = 16;
    public List<Track> Tracks { get; set; } = [];
    public List<Pattern> Patterns { get; set; } = [];
    public List<MixerChannel> MixerChannels { get; set; } = [];
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Modified { get; set; } = DateTime.UtcNow;
}
