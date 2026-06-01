namespace ProDAW.Core.Models;

public sealed class Track
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Track";
    public TrackType Type { get; set; } = TrackType.Instrument;
    public string Color { get; set; } = "#6B8E23";
    public bool Mute { get; set; }
    public bool Solo { get; set; }
    public bool Arm { get; set; }
    public float Volume { get; set; } = 0.8f;
    public float Pan { get; set; }
    public Guid? MixerChannelId { get; set; }
    public Guid? PluginId { get; set; }
    public List<Guid> PatternIds { get; set; } = [];
    public List<PlaylistClip> Clips { get; set; } = [];
    public Guid? SidechainSourceId { get; set; }
}

public sealed class PlaylistClip
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? PatternId { get; set; }
    public string? AudioFilePath { get; set; }
    public double StartBeat { get; set; }
    public double LengthBeats { get; set; } = 4;
    public float Gain { get; set; } = 1f;
}
