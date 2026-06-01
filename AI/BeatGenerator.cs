using ProDAW.Core.Models;

namespace ProDAW.AI;

public sealed class BeatGenerator
{
    public Pattern GenerateDrumPattern(string genre, int steps = 16)
    {
        var pattern = new Pattern
        {
            Name = $"{genre} Drums",
            LengthSteps = steps,
            Color = "#E74C3C"
        };

        var kick = CreateChannel("Kick", 36, steps);
        var snare = CreateChannel("Snare", 38, steps);
        var hat = CreateChannel("Hi-Hat", 42, steps);

        switch (genre.ToLowerInvariant())
        {
            case "trap":
                SetSteps(kick, [0, 6, 8, 14]);
                SetSteps(snare, [4, 12]);
                SetSteps(hat, Enumerable.Range(0, steps).Where(i => i % 2 == 0).ToArray());
                pattern.Swing = 0.12;
                break;
            case "house":
            case "bass house":
                SetSteps(kick, Enumerable.Range(0, steps).Where(i => i % 4 == 0).ToArray());
                SetSteps(snare, [4, 12]);
                SetSteps(hat, Enumerable.Range(0, steps).Where(i => i % 2 == 1).ToArray());
                break;
            default:
                SetSteps(kick, [0, 8]);
                SetSteps(snare, [4, 12]);
                SetSteps(hat, [2, 6, 10, 14]);
                break;
        }

        pattern.Channels.AddRange([kick, snare, hat]);
        return pattern;
    }

    public List<MidiNote> GenerateMelody(string scale, int bars = 4, int root = 60)
    {
        var notes = new List<MidiNote>();
        var intervals = scale.ToLowerInvariant() switch
        {
            "minor" => new[] { 0, 2, 3, 5, 7, 8, 10 },
            "pentatonic" => new[] { 0, 2, 4, 7, 9 },
            _ => new[] { 0, 2, 4, 5, 7, 9, 11 }
        };

        var random = new Random(42);
        for (var bar = 0; bar < bars; bar++)
        {
            for (var beat = 0; beat < 4; beat++)
            {
                if (random.NextDouble() < 0.6)
                {
                    var interval = intervals[random.Next(intervals.Length)];
                    notes.Add(new MidiNote
                    {
                        Pitch = root + interval,
                        StartBeat = bar * 4 + beat,
                        DurationBeats = 0.5,
                        Velocity = 70 + random.Next(40)
                    });
                }
            }
        }
        return notes;
    }

    public List<MidiNote> GenerateBassline(string genre, int bars = 4, int root = 36)
    {
        var notes = new List<MidiNote>();
        var pattern = genre.ToLowerInvariant() switch
        {
            "trap" => new[] { 0, 0, 3, 0, 5, 3, 0, 7 },
            "house" => new[] { 0, 0, 7, 7, 5, 5, 3, 3 },
            _ => new[] { 0, 3, 5, 7 }
        };

        for (var bar = 0; bar < bars; bar++)
        {
            for (var i = 0; i < pattern.Length; i++)
            {
                notes.Add(new MidiNote
                {
                    Pitch = root + pattern[i],
                    StartBeat = bar * 8 + i,
                    DurationBeats = 0.45,
                    Velocity = 100
                });
            }
        }
        return notes;
    }

    public List<int> GenerateChordProgression(string style)
    {
        return style.ToLowerInvariant() switch
        {
            "future bass" => [6, 4, 1, 5],
            "pop" => [1, 5, 6, 4],
            "jazz" => [2, 5, 1, 6],
            _ => [1, 4, 5, 1]
        };
    }

    public DawProject ApplyToProject(DawProject project, Pattern drums, List<MidiNote>? melody = null, List<MidiNote>? bass = null)
    {
        project.Patterns.Add(drums);
        var drumTrack = new Track { Name = "AI Drums", Type = TrackType.Instrument, PatternIds = [drums.Id] };
        project.Tracks.Add(drumTrack);
        project.MixerChannels.Add(new MixerChannel { Name = drumTrack.Name, Volume = 0.8f });

        if (melody is { Count: > 0 })
        {
            var melPattern = new Pattern { Name = "AI Melody", Notes = melody };
            project.Patterns.Add(melPattern);
            project.Tracks.Add(new Track { Name = "AI Melody", PatternIds = [melPattern.Id] });
        }

        if (bass is { Count: > 0 })
        {
            var bassPattern = new Pattern { Name = "AI Bass", Notes = bass };
            project.Patterns.Add(bassPattern);
            project.Tracks.Add(new Track { Name = "AI Bass", PatternIds = [bassPattern.Id] });
        }

        project.Modified = DateTime.UtcNow;
        return project;
    }

    private static StepChannel CreateChannel(string name, int note, int steps) => new()
    {
        Name = name,
        MidiNote = note,
        Steps = new bool[steps],
        Velocities = Enumerable.Repeat(0.85f, steps).ToArray(),
        Probabilities = Enumerable.Repeat(1f, steps).ToArray()
    };

    private static void SetSteps(StepChannel channel, IEnumerable<int> active)
    {
        foreach (var i in active)
            if (i < channel.Steps.Length) channel.Steps[i] = true;
    }
}
