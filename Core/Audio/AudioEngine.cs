using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using ProDAW.Core.Models;
using ProDAW.Core.Plugins;

namespace ProDAW.Core.Audio;

public sealed class AudioEngine : IDisposable
{
    private readonly object _lock = new();
    private IWavePlayer? _output;
    private MixingSampleProvider? _mixer;
    private WaveFormat? _waveFormat;
    private DawProject? _project;
    private TransportState _state = TransportState.Stopped;
    private double _currentBeat;
    private readonly Dictionary<Guid, ISampleProvider> _trackProviders = new();
    private readonly List<MixBus> _buses = [];
    private bool _metronomeEnabled;
    private bool _use64Bit = true;

    public event Action<TransportState>? TransportChanged;
    public event Action<double>? PositionChanged;
    public event Action<MeterState>? MasterMeterUpdated;

    public TransportState State => _state;
    public double CurrentBeat => _currentBeat;
    public bool IsInitialized { get; private set; }

    public void Initialize(AudioSettings settings)
    {
        DisposeOutput();
        _waveFormat = WaveFormat.CreateIeeeFloatWaveFormat(settings.SampleRate, 2);
        _mixer = new MixingSampleProvider(_waveFormat) { ReadFully = true };
        _use64Bit = settings.Use64BitProcessing;

        _output = settings.Driver switch
        {
            AudioDriverType.Wasapi => new WasapiOut(NAudio.CoreAudioApi.AudioClientShareMode.Shared, settings.BufferSize),
            _ => new WaveOutEvent { DesiredLatency = settings.BufferSize }
        };

        _output.Init(_mixer);
        IsInitialized = true;
    }

    public void AttachProject(DawProject project)
    {
        lock (_lock)
        {
            _project = project;
            RebuildGraph();
        }
    }

    public void Play()
    {
        if (!IsInitialized) return;
        _output?.Play();
        _state = TransportState.Playing;
        TransportChanged?.Invoke(_state);
    }

    public void Pause()
    {
        _output?.Pause();
        _state = TransportState.Paused;
        TransportChanged?.Invoke(_state);
    }

    public void Stop()
    {
        _output?.Stop();
        _currentBeat = 0;
        _state = TransportState.Stopped;
        TransportChanged?.Invoke(_state);
        PositionChanged?.Invoke(_currentBeat);
    }

    public void Record()
    {
        if (!IsInitialized) return;
        _output?.Play();
        _state = TransportState.Recording;
        TransportChanged?.Invoke(_state);
    }

    public void SetMetronome(bool enabled) => _metronomeEnabled = enabled;

    public MixBus CreateBus(string name)
    {
        var bus = new MixBus { Name = name };
        _buses.Add(bus);
        return bus;
    }

    public void RegisterPluginTrack(Guid trackId, IPlugin plugin)
    {
        if (_waveFormat is null) return;
        var provider = new PluginSampleProvider(plugin, _waveFormat.SampleRate);
        lock (_lock)
        {
            _trackProviders[trackId] = provider;
            RebuildGraph();
        }
    }

    public void RebuildGraph()
    {
        if (_mixer is null || _waveFormat is null) return;
        var inputs = _mixer.MixerInputs.ToList();
        foreach (var input in inputs)
            _mixer.RemoveMixerInput(input);
        foreach (var provider in _trackProviders.Values)
            _mixer.AddMixerInput(provider);
    }

    public async Task RenderOfflineAsync(DawProject project, string outputPath, ExportTarget format, CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            var settings = new AudioSettings { SampleRate = project.SampleRate };
            Initialize(settings);
            AttachProject(project);
            // Offline render: extend with full timeline mixdown
            using var writer = new WaveFileWriter(outputPath, _waveFormat!);
            var buffer = new float[_waveFormat!.SampleRate * 2];
            var samples = (int)(project.LoopEndBeat / project.Tempo * 60 * project.SampleRate);
            for (var i = 0; i < samples && !ct.IsCancellationRequested; i += buffer.Length / 2)
            {
                _mixer!.Read(buffer, 0, Math.Min(buffer.Length, samples - i));
                writer.WriteSamples(buffer, 0, Math.Min(buffer.Length / 2, samples - i));
            }
        }, ct);
    }

    private void DisposeOutput()
    {
        _output?.Stop();
        _output?.Dispose();
        _output = null;
    }

    public void Dispose()
    {
        DisposeOutput();
        foreach (var p in _trackProviders.Values)
            (p as IDisposable)?.Dispose();
        _trackProviders.Clear();
    }
}

internal sealed class PluginSampleProvider : ISampleProvider, IDisposable
{
    private readonly IPlugin _plugin;
    private readonly int _sampleRate;
    private readonly float[] _left = new float[4096];
    private readonly float[] _right = new float[4096];

    public PluginSampleProvider(IPlugin plugin, int sampleRate)
    {
        _plugin = plugin;
        _sampleRate = sampleRate;
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 2);
    }

    public WaveFormat WaveFormat { get; }

    public int Read(float[] buffer, int offset, int count)
    {
        var frames = count / 2;
        Array.Clear(_left, 0, frames);
        Array.Clear(_right, 0, frames);
        _plugin.Process(_left, _right, frames, _sampleRate);
        for (var i = 0; i < frames; i++)
        {
            buffer[offset + i * 2] = _left[i];
            buffer[offset + i * 2 + 1] = _right[i];
        }
        return count;
    }

    public void Dispose() => _plugin.Dispose();
}
