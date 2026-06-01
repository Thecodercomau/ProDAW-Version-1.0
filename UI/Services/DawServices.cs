using System.IO;
using ProDAW.AI;
using ProDAW.Core.Audio;
using ProDAW.Core.Midi;
using ProDAW.Core.Models;
using ProDAW.Core.Plugins;
using ProDAW.Core.Project;
using ProDAW.Database;
using ProDAW.Plugins;

namespace ProDAW.UI.Services;

public sealed class DawServices : IDisposable
{
    public AudioEngine AudioEngine { get; } = new();
    public MidiEngine MidiEngine { get; } = new();
    public PluginHost PluginHost { get; } = new();
    public ProjectManager ProjectManager { get; } = new();
    public AudioDriverManager DriverManager { get; } = new();
    public StudioAI StudioAI { get; } = new();
    public BeatGenerator BeatGenerator { get; } = new();
    public MasteringEngine MasteringEngine { get; } = new();
    public PluginDatabase Database { get; }
    public AppSettings Settings { get; set; } = new();

    public DawServices()
    {
        var appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ProDAW");
        Directory.CreateDirectory(appData);
        Database = new PluginDatabase(Path.Combine(appData, "prodaw.db"));
        PluginRegistry.RegisterAll(PluginHost);
    }

    public void Initialize()
    {
        AudioEngine.Initialize(Settings.Audio);
        AudioEngine.AttachProject(ProjectManager.Current);
        ProjectManager.ProjectChanged += p => AudioEngine.AttachProject(p);
    }

    public void Dispose()
    {
        AudioEngine.Dispose();
        MidiEngine.Dispose();
        Database.Dispose();
    }
}
