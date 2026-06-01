namespace ProDAW.Core.Models;

public sealed class Pattern
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Pattern";
    public string Color { get; set; } = "#4A90D9";
    public int LengthSteps { get; set; } = 16;
    public int GroupId { get; set; }
    public double Swing { get; set; }
    public List<StepChannel> Channels { get; set; } = [];
    public List<MidiNote> Notes { get; set; } = [];
    public Dictionary<string, double> Automation { get; set; } = new();
}

public sealed class StepChannel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Channel";
    public bool[] Steps { get; set; } = new bool[16];
    public float[] Velocities { get; set; } = Enumerable.Repeat(0.8f, 16).ToArray();
    public float[] Probabilities { get; set; } = Enumerable.Repeat(1f, 16).ToArray();
    public int MidiNote { get; set; } = 36;
}
