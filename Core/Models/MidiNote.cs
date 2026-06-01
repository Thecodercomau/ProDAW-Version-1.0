namespace ProDAW.Core.Models;

public sealed class MidiNote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Pitch { get; set; }
    public double StartBeat { get; set; }
    public double DurationBeats { get; set; }
    public int Velocity { get; set; } = 100;
    public int Channel { get; set; }
    public bool IsGhost { get; set; }
}
