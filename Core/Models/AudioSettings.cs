namespace ProDAW.Core.Models;

public sealed class AudioSettings
{
    public AudioDriverType Driver { get; set; } = AudioDriverType.Wasapi;
    public string? DeviceName { get; set; }
    public int SampleRate { get; set; } = 44100;
    public int BufferSize { get; set; } = 512;
    public int BitDepth { get; set; } = 24;
    public bool Use64BitProcessing { get; set; } = true;
}

public sealed class AppSettings
{
    public string Language { get; set; } = "en";
    public bool Autosave { get; set; } = true;
    public int BackupIntervalMinutes { get; set; } = 5;
    public bool GpuAcceleration { get; set; } = true;
    public int UndoHistoryLimit { get; set; } = 100;
    public AudioSettings Audio { get; set; } = new();
    public string ProjectFolder { get; set; } = "";
    public string SampleFolder { get; set; } = "";
    public string PluginFolder { get; set; } = "";
    public string ExportFolder { get; set; } = "";
    public string Theme { get; set; } = "Dark";
    public string AccentColor { get; set; } = "#4A90D9";
    public string? OpenAiApiKey { get; set; }
    public bool UseLocalAi { get; set; }
}
