namespace ProDAW.Core.Models;

public enum AudioDriverType { Wasapi, Asio, DirectSound }
public enum TransportState { Stopped, Playing, Paused, Recording }
public enum TrackType { Audio, Midi, Instrument, Bus, Send, Return }
public enum WorkspaceView { Playlist, PatternEditor, PianoRoll, Automation }
public enum BottomView { Mixer, AudioEditor, MidiEditor, AiChat }
public enum WaveformType { Sine, Saw, Square, Triangle, Noise }
public enum FilterType { LowPass, HighPass, BandPass, Notch }
public enum ExportTarget { Wav, Mp3, Flac, Ogg, Aiff, Aac, Midi }
public enum MasteringPlatform { Spotify, AppleMusic, YouTube, SoundCloud, Cd }
