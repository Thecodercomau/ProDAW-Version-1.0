using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Threading;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using ProDAW.AI;
using ProDAW.Core.Models;
using ProDAW.UI.Services;

namespace ProDAW.UI.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly DawServices _services;
    private readonly DispatcherTimer _playheadTimer;

    [ObservableProperty] private string _projectTitle = "Untitled";
    [ObservableProperty] private double _tempo = 120;
    [ObservableProperty] private string _timeSignature = "4/4";
    [ObservableProperty] private bool _loopEnabled;
    [ObservableProperty] private bool _metronomeEnabled;
    [ObservableProperty] private bool _isPlaying;
    [ObservableProperty] private WorkspaceView _centerView = WorkspaceView.Playlist;
    [ObservableProperty] private BottomView _bottomView = BottomView.Mixer;
    [ObservableProperty] private string _selectedBrowserCategory = "Instruments";
    [ObservableProperty] private string _aiChatInput = "";
    [ObservableProperty] private string _aiChatOutput = "Studio AI ready. Try: \"Create a Bass House beat\"";
    [ObservableProperty] private double _playheadBeat;

    public ObservableCollection<string> BrowserCategories { get; } = new ObservableCollection<string>
    {
        "Instruments", "Effects", "Plugins", "Samples", "Loops", "Presets", "AI Assistant"
    };

    public ObservableCollection<BrowserItemViewModel> BrowserItems { get; } = new ObservableCollection<BrowserItemViewModel>();
    [ObservableProperty] private BrowserItemViewModel? _selectedBrowserItem;
    public ObservableCollection<TrackViewModel> Tracks { get; } = new ObservableCollection<TrackViewModel>();
    public ObservableCollection<PatternViewModel> Patterns { get; } = new ObservableCollection<PatternViewModel>();
    private PatternViewModel? _selectedPattern;
    public PatternViewModel? SelectedPattern
    {
        get => _selectedPattern;
        set => SetProperty(ref _selectedPattern, value);
    }
    public ObservableCollection<MixerChannelViewModel> MixerChannels { get; } = new ObservableCollection<MixerChannelViewModel>();
    public ObservableCollection<string> AiChatHistory { get; } = new ObservableCollection<string>();

    public MainViewModel(DawServices services)
    {
        _services = services;
        _services.ProjectManager.ProjectChanged += OnProjectChanged;
        RefreshFromProject(_services.ProjectManager.Current);
        LoadBrowserItems();
        _playheadTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _playheadTimer.Tick += (s, e) =>
        {
            // advance playhead in beats: tempo (bpm) => beats per second = Tempo/60
            var seconds = _playheadTimer.Interval.TotalSeconds;
            PlayheadBeat += Tempo / 60.0 * seconds;
        };
    }

    [RelayCommand]
    private void EditBrowserItem(BrowserItemViewModel item)
    {
        if (item is null) return;
        // Placeholder: open editor dialog or switch to appropriate UI
        System.Diagnostics.Debug.WriteLine($"EditBrowserItem invoked: {item.Name} ({item.Category})");
    }

    [RelayCommand]
    private void RemoveBrowserItem(BrowserItemViewModel item)
    {
        if (item is null) return;
        BrowserItems.Remove(item);
    }

    [RelayCommand]
    private void SelectPattern(PatternViewModel pattern)
    {
        SelectedPattern = pattern;
    }

    [RelayCommand]
    private void SnapshotUndo()
    {
        _services.ProjectManager.PushSnapshot();
    }

    partial void OnSelectedBrowserItemChanged(BrowserItemViewModel? value)
    {
        System.Diagnostics.Debug.WriteLine($"Browser item selected: {value?.Name} / {value?.Category}");
    }

    [RelayCommand]
    private void Play()
    {
        _services.AudioEngine.Play();
        IsPlaying = true;
        if (!_playheadTimer.IsEnabled)
            _playheadTimer.Start();
    }

    [RelayCommand]
    private void Stop()
    {
        _services.AudioEngine.Stop();
        IsPlaying = false;
        PlayheadBeat = 0;
        if (_playheadTimer.IsEnabled)
            _playheadTimer.Stop();
    }

    [RelayCommand]
    private void Pause()
    {
        _services.AudioEngine.Pause();
        IsPlaying = false;
        if (_playheadTimer.IsEnabled)
            _playheadTimer.Stop();
    }

    [RelayCommand]
    private void Record()
    {
        _services.AudioEngine.Record();
        IsPlaying = true;
        if (!_playheadTimer.IsEnabled)
            _playheadTimer.Start();
    }

    [RelayCommand]
    private void ToggleLoop() => LoopEnabled = !LoopEnabled;

    [RelayCommand]
    private void ToggleMetronome()
    {
        MetronomeEnabled = !MetronomeEnabled;
        _services.AudioEngine.SetMetronome(MetronomeEnabled);
    }

    [RelayCommand]
    private async Task SaveProject()
    {
        var dlg = new SaveFileDialog { Filter = "ProDAW Project|*.prodaw", DefaultExt = ".prodaw" };
        if (dlg.ShowDialog() != true) return;
        await _services.ProjectManager.SaveAsync(dlg.FileName);
        ProjectTitle = _services.ProjectManager.Current.Name;
        _services.Database.LogProjectSave(_services.ProjectManager.Current.Id, dlg.FileName);
    }

    [RelayCommand]
    private async Task LoadProject()
    {
        var dlg = new OpenFileDialog { Filter = "ProDAW Project|*.prodaw" };
        if (dlg.ShowDialog() != true) return;
        await _services.ProjectManager.LoadAsync(dlg.FileName);
    }

    [RelayCommand]
    private void Undo() => _services.ProjectManager.Undo();

    [RelayCommand]
    private void Redo() => _services.ProjectManager.Redo();

    [RelayCommand]
    private async Task Export()
    {
        var dlg = new SaveFileDialog { Filter = "WAV Audio|*.wav", DefaultExt = ".wav" };
        if (dlg.ShowDialog() != true) return;
        await _services.AudioEngine.RenderOfflineAsync(
            _services.ProjectManager.Current, dlg.FileName, ExportTarget.Wav);
        MessageBox.Show("Export completed.", "ProDAW", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    [RelayCommand]
    private async Task SendAiMessage()
    {
        if (string.IsNullOrWhiteSpace(AiChatInput)) return;
        var prompt = AiChatInput;
        AiChatHistory.Add($"You: {prompt}");
        AiChatInput = "";

        if (prompt.Contains("beat", StringComparison.OrdinalIgnoreCase) ||
            prompt.Contains("pattern", StringComparison.OrdinalIgnoreCase) ||
            prompt.Contains("trap", StringComparison.OrdinalIgnoreCase) ||
            prompt.Contains("house", StringComparison.OrdinalIgnoreCase))
        {
            await GenerateBeatFromPrompt(prompt);
            return;
        }

        var response = await _services.StudioAI.ChatAsync(prompt);
        AiChatOutput = response;
        AiChatHistory.Add($"Studio AI: {response}");
    }

    [RelayCommand]
    private void SelectCenterView(string view)
    {
        if (Enum.TryParse<WorkspaceView>(view, out var v))
            CenterView = v;
    }

    [RelayCommand]
    private void SelectBottomView(string view)
    {
        if (Enum.TryParse<BottomView>(view, out var v))
            BottomView = v;
    }

    [RelayCommand]
    private async Task OpenBrowserItem(BrowserItemViewModel item)
    {
        if (item is null) return;
        System.Diagnostics.Debug.WriteLine($"OpenBrowserItem invoked: {item.Name} ({item.Category})");
        // simple behavior: if AI item, open AI chat; if plugin/instrument open Playlist
        if (item.Category == "AI")
        {
            BottomView = BottomView.AiChat;
            AiChatOutput = "Studio AI ready. Try: \"Create a Bass House beat\"";
            System.Diagnostics.Debug.WriteLine("Switched BottomView to AiChat");
            return;
        }

        // otherwise select main playlist view and focus selection
        CenterView = WorkspaceView.Playlist;
        System.Diagnostics.Debug.WriteLine("Switched CenterView to Playlist");
    }

    partial void OnSelectedBrowserCategoryChanged(string value) => LoadBrowserItems();

    partial void OnTempoChanged(double value)
    {
        _services.ProjectManager.Current.Tempo = value;
    }

    private async Task GenerateBeatFromPrompt(string prompt)
    {
        var genre = "house";
        if (prompt.Contains("trap", StringComparison.OrdinalIgnoreCase)) genre = "trap";
        else if (prompt.Contains("bass house", StringComparison.OrdinalIgnoreCase)) genre = "bass house";
        System.Diagnostics.Debug.WriteLine($"GenerateBeatFromPrompt start: {genre}");

        // run CPU-bound generation on background thread to avoid blocking UI
        var generated = await Task.Run(() =>
        {
            var drums = _services.BeatGenerator.GenerateDrumPattern(genre);
            var melody = _services.BeatGenerator.GenerateMelody("pentatonic");
            var bass = _services.BeatGenerator.GenerateBassline(genre);
            return (drums, melody, bass);
        });

        // apply changes on UI thread (collections are bound to UI)
        Application.Current.Dispatcher.Invoke(() =>
        {
            _services.BeatGenerator.ApplyToProject(_services.ProjectManager.Current, generated.drums, generated.melody, generated.bass);
            RefreshFromProject(_services.ProjectManager.Current);
        });

        var msg = await _services.StudioAI.ChatAsync(prompt);
        AiChatOutput = msg + "\n\nBeat pattern, melody, and bass have been added to your project.";
        AiChatHistory.Add($"Studio AI: {AiChatOutput}");
        System.Diagnostics.Debug.WriteLine("GenerateBeatFromPrompt finished");
    }

    private void LoadBrowserItems()
    {
        BrowserItems.Clear();
        switch (SelectedBrowserCategory)
        {
            case "Instruments":
                foreach (var p in _services.PluginHost.Database.Where(d => d.IsInstrument))
                    BrowserItems.Add(new BrowserItemViewModel(p.Name, p.Category));
                break;
            case "Effects":
                foreach (var p in _services.PluginHost.Database.Where(d => !d.IsInstrument))
                    BrowserItems.Add(new BrowserItemViewModel(p.Name, p.Category));
                break;
            case "AI Assistant":
                BrowserItems.Add(new BrowserItemViewModel("Generate Beat", "AI"));
                BrowserItems.Add(new BrowserItemViewModel("Generate Melody", "AI"));
                BrowserItems.Add(new BrowserItemViewModel("Mastering Assistant", "AI"));
                break;
            default:
                BrowserItems.Add(new BrowserItemViewModel($"Browse {SelectedBrowserCategory}", "Library"));
                break;
        }
    }

    private void OnProjectChanged(DawProject project) => RefreshFromProject(project);

    private void RefreshFromProject(DawProject project)
    {
        ProjectTitle = project.Name;
        Tempo = project.Tempo;
        TimeSignature = $"{project.TimeSignatureNumerator}/{project.TimeSignatureDenominator}";
        LoopEnabled = project.LoopEnabled;

        Tracks.Clear();
        foreach (var t in project.Tracks)
            Tracks.Add(new TrackViewModel(t));

        Patterns.Clear();
        foreach (var p in project.Patterns)
            Patterns.Add(new PatternViewModel(p));

        // Select first pattern by default
        SelectedPattern = Patterns.FirstOrDefault();

        MixerChannels.Clear();
        foreach (var m in project.MixerChannels)
            MixerChannels.Add(new MixerChannelViewModel(m));
    }
}

public sealed record BrowserItemViewModel(string Name, string Category);
public sealed partial class TrackViewModel : ObservableObject
{
    public TrackViewModel(Track track)
    {
        Name = track.Name;
        Color = track.Color;
        IsMuted = track.Mute;
    }

    [ObservableProperty] private string _name;
    [ObservableProperty] private string _color;
    [ObservableProperty] private bool _isMuted;
}

public sealed partial class PatternViewModel : ObservableObject
{
    public Pattern Model { get; }

    public PatternViewModel(Pattern pattern)
    {
        Model = pattern;
        Name = pattern.Name;
        Color = pattern.Color;
    }

    [ObservableProperty] private string _name;
    [ObservableProperty] private string _color;
}

public sealed partial class MixerChannelViewModel : ObservableObject
{
    public MixerChannelViewModel(MixerChannel channel)
    {
        Name = channel.Name;
        Volume = channel.Volume;
        Pan = channel.Pan;
        PeakL = channel.Meter.PeakL;
        PeakR = channel.Meter.PeakR;
    }

    [ObservableProperty] private string _name;
    [ObservableProperty] private float _volume;
    [ObservableProperty] private float _pan;
    [ObservableProperty] private float _peakL;
    [ObservableProperty] private float _peakR;
}
