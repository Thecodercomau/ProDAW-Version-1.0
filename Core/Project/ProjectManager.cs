using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProDAW.Core.Models;

namespace ProDAW.Core.Project;

public sealed class ProjectManager
{
    public ProjectManager() => Current = CreateDefault();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public DawProject Current { get; private set; }
    public string? CurrentPath { get; private set; }
    public Stack<DawProject> UndoStack { get; } = new();
    public Stack<DawProject> RedoStack { get; } = new();

    public event Action<DawProject>? ProjectChanged;
    public event Action<string>? AutosaveCompleted;

    public DawProject CreateDefault()
    {
        var project = new DawProject { Name = "Untitled" };
        var pattern = new Pattern { Name = "Pattern 1" };
        project.Patterns.Add(pattern);

        var track = new Track
        {
            Name = "Drums",
            Type = TrackType.Instrument,
            PatternIds = new List<Guid> { pattern.Id }
        };
        project.Tracks.Add(track);

        project.MixerChannels.Add(new MixerChannel
        {
            Name = "Master",
            Type = TrackType.Bus,
            Volume = 0.85f
        });

        foreach (var t in project.Tracks)
        {
            var mixerId = Guid.NewGuid();
            t.MixerChannelId = mixerId;
            project.MixerChannels.Add(new MixerChannel { Name = t.Name, Id = mixerId });
        }

        return project;
    }

    // Expose a public way for UI to push the current state to the undo stack
    public void PushSnapshot()
    {
        PushUndo();
    }


    public void NewProject()
    {
        PushUndo();
        Current = CreateDefault();
        CurrentPath = null;
        ProjectChanged?.Invoke(Current);
    }

    public async Task SaveAsync(string path, CancellationToken ct = default)
    {
        Current.Modified = DateTime.UtcNow;
        Current.FilePath = path;
        var json = JsonSerializer.Serialize(Current, JsonOptions);
        await File.WriteAllTextAsync(path, json, ct);
        CurrentPath = path;
    }

    public async Task LoadAsync(string path, CancellationToken ct = default)
    {
        var json = await File.ReadAllTextAsync(path, ct);
        var project = JsonSerializer.Deserialize<DawProject>(json, JsonOptions)
            ?? throw new InvalidDataException("Invalid project file.");
        PushUndo();
        Current = project;
        CurrentPath = path;
        ProjectChanged?.Invoke(Current);
    }

    public async Task AutosaveAsync(string backupFolder, CancellationToken ct = default)
    {
        Directory.CreateDirectory(backupFolder);
        var path = Path.Combine(backupFolder, $"{Current.Id:N}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.prodaw");
        await SaveAsync(path, ct);
        AutosaveCompleted?.Invoke(path);
    }

    public void Undo()
    {
        if (UndoStack.Count == 0) return;
        RedoStack.Push(Clone(Current));
        Current = UndoStack.Pop();
        ProjectChanged?.Invoke(Current);
    }

    public void Redo()
    {
        if (RedoStack.Count == 0) return;
        UndoStack.Push(Clone(Current));
        Current = RedoStack.Pop();
        ProjectChanged?.Invoke(Current);
    }

    public Pattern ClonePattern(Pattern source)
    {
        var clone = Clone(source);
        clone.Id = Guid.NewGuid();
        clone.Name = source.Name + " Copy";
        Current.Patterns.Add(clone);
        Current.Modified = DateTime.UtcNow;
        ProjectChanged?.Invoke(Current);
        return clone;
    }

    private void PushUndo()
    {
        UndoStack.Push(Clone(Current));
        if (UndoStack.Count > 100) UndoStack.Clear();
        RedoStack.Clear();
    }

    private static T Clone<T>(T obj) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(obj, JsonOptions), JsonOptions)!;
}
