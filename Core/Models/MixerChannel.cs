namespace ProDAW.Core.Models;

public sealed class MixerChannel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Channel";
    public TrackType Type { get; set; } = TrackType.Instrument;
    public float Volume { get; set; } = 0.75f;
    public float Pan { get; set; }
    public bool Mute { get; set; }
    public bool Solo { get; set; }
    public List<Guid> SendIds { get; set; } = [];
    public Guid? BusId { get; set; }
    public Guid? SidechainSourceId { get; set; }
    public List<Guid> EffectChain { get; set; } = [];
    public MeterState Meter { get; set; } = new();
}

public sealed class MeterState
{
    public float PeakL { get; set; }
    public float PeakR { get; set; }
    public float RmsL { get; set; }
    public float RmsR { get; set; }
    public float Lufs { get; set; }
    public float Correlation { get; set; }
}
