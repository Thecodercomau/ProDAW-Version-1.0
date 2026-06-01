using NAudio.Midi;
using ProDAW.Core.Models;

namespace ProDAW.Core.Midi;

public sealed class MidiEngine : IDisposable
{
    private readonly List<MidiIn> _inputs = [];
    private readonly List<MidiOut> _outputs = [];
    private readonly Dictionary<int, MidiMapping> _mappings = new();
    private bool _clockSyncEnabled;

    public event Action<MidiNote>? NoteReceived;
    public event Action<byte, byte, byte>? RawMidiReceived;

    public IReadOnlyList<string> InputDevices =>
        Enumerable.Range(0, MidiIn.NumberOfDevices)
            .Select(i => MidiIn.DeviceInfo(i).ProductName)
            .ToList();

    public IReadOnlyList<string> OutputDevices =>
        Enumerable.Range(0, MidiOut.NumberOfDevices)
            .Select(i => MidiOut.DeviceInfo(i).ProductName)
            .ToList();

    public void OpenInput(int deviceIndex)
    {
        var midiIn = new MidiIn(deviceIndex);
        midiIn.MessageReceived += OnMidiMessage;
        midiIn.Start();
        _inputs.Add(midiIn);
    }

    public void OpenOutput(int deviceIndex)
    {
        _outputs.Add(new MidiOut(deviceIndex));
    }

    public void SendNoteOn(int channel, int note, int velocity)
    {
        var msg = new NoteOnEvent(0, channel + 1, note, velocity, 0);
        Broadcast(msg.GetAsShortMessage());
    }

    public void SendNoteOff(int channel, int note)
    {
        var msg = new NoteOnEvent(0, channel + 1, note, 0, 0);
        Broadcast(msg.GetAsShortMessage());
    }

    public void StartClock() => Broadcast(0xF8);
    public void StopClock() => Broadcast(0xFC);

    public void LearnMapping(string parameterName, Action<float> setter)
    {
        _mappings[parameterName.GetHashCode()] = new MidiMapping(parameterName, setter);
    }

    public void MapController(string parameterName, int ccNumber, float min = 0, float max = 1)
    {
        _mappings[ccNumber] = new MidiMapping(parameterName, v => { }, ccNumber, min, max);
    }

    private void OnMidiMessage(object? sender, MidiInMessageEventArgs e)
    {
        var status = e.MidiEvent.CommandCode;
        if (status == MidiCommandCode.NoteOn)
        {
            var note = e.MidiEvent as NoteOnEvent;
            if (note is { Velocity: > 0 })
                NoteReceived?.Invoke(new MidiNote
                {
                    Pitch = note.NoteNumber,
                    Velocity = note.Velocity,
                    Channel = note.Channel - 1
                });
        }

        if (e.MidiEvent.CommandCode == MidiCommandCode.ControlChange)
        {
            var cc = e.MidiEvent as ControlChangeEvent;
            if (cc is not null && _mappings.TryGetValue(cc.ControllerValue, out var map))
                map.Apply(cc.ControllerValue / 127f);
        }

        RawMidiReceived?.Invoke((byte)(e.MidiEvent.CommandCode), 0, 0);
    }

    private void Broadcast(int message)
    {
        foreach (var output in _outputs)
            output.Send(message);
    }

    public void Dispose()
    {
        foreach (var input in _inputs) { input.Stop(); input.Dispose(); }
        foreach (var output in _outputs) output.Dispose();
        _inputs.Clear();
        _outputs.Clear();
    }

    private sealed class MidiMapping
    {
        private readonly Action<float> _setter;
        private readonly float _min, _max;

        public MidiMapping(string name, Action<float> setter, int cc = 0, float min = 0, float max = 1)
        {
            _setter = setter;
            _min = min;
            _max = max;
        }

        public void Apply(float normalized) => _setter(_min + normalized * (_max - _min));
    }
}
