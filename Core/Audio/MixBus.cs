namespace ProDAW.Core.Audio;

public sealed class MixBus
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = "Bus";
    public float Volume { get; set; } = 1f;
    public float Pan { get; set; }
    public Guid? SidechainSourceId { get; set; }
    public float SidechainAmount { get; set; }
    public readonly List<MixBus> Sends = [];
    public readonly List<IPluginProcessor> Effects = [];

    public void Process(float[] left, float[] right, int count, double[]? sidechain = null)
    {
        foreach (var effect in Effects)
            effect.Process(left, right, count);

        if (sidechain is not null && SidechainAmount > 0)
            ApplySidechain(left, right, count, sidechain);

        ApplyPanVolume(left, right, count);
    }

    private void ApplyPanVolume(float[] left, float[] right, int count)
    {
        var panL = Pan <= 0 ? 1f : 1f - Pan;
        var panR = Pan >= 0 ? 1f : 1f + Pan;
        for (var i = 0; i < count; i++)
        {
            left[i] *= Volume * panL;
            right[i] *= Volume * panR;
        }
    }

    private static void ApplySidechain(float[] left, float[] right, int count, double[] sc)
    {
        for (var i = 0; i < count && i < sc.Length; i++)
        {
            var gain = (float)(1.0 - sc[i] * 0.5);
            left[i] *= gain;
            right[i] *= gain;
        }
    }
}

public interface IPluginProcessor
{
    void Process(float[] left, float[] right, int sampleCount);
}
