using NAudio.Wave;
using ProDAW.Core.Models;

namespace ProDAW.Core.Audio;

public static class AudioImporter
{
    private static readonly string[] SupportedExtensions =
        [".wav", ".mp3", ".flac", ".ogg", ".aiff", ".aac", ".m4a"];

    public static bool IsSupported(string path) =>
        SupportedExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

    public static async Task<AudioClipData> ImportAsync(string path, CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            using var reader = new AudioFileReader(path);
            var samples = new float[reader.Length / sizeof(float)];
            var read = reader.Read(samples, 0, samples.Length);
            return new AudioClipData
            {
                FilePath = path,
                SampleRate = reader.WaveFormat.SampleRate,
                Channels = reader.WaveFormat.Channels,
                Samples = samples.AsSpan(0, read).ToArray(),
                DurationSeconds = reader.TotalTime.TotalSeconds
            };
        }, ct);
    }
}

public sealed class AudioClipData
{
    public string FilePath { get; set; } = "";
    public int SampleRate { get; set; }
    public int Channels { get; set; }
    public float[] Samples { get; set; } = [];
    public double DurationSeconds { get; set; }
}
