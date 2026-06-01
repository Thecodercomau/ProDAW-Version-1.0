using System.Collections.Concurrent;
using ProDAW.Core.Models;

namespace ProDAW.Core.Plugins;

public sealed class PluginHost
{
    private readonly ConcurrentDictionary<Guid, IPlugin> _loaded = new();
    private readonly ConcurrentDictionary<string, PluginDescriptor> _database = new();
    private readonly List<string> _scanPaths = [];

    public event Action<PluginDescriptor>? PluginDiscovered;
    public event Action<string>? ScanProgress;

    public IReadOnlyCollection<PluginDescriptor> Database => _database.Values.ToList();

    public void AddScanPath(string path)
    {
        if (Directory.Exists(path) && !_scanPaths.Contains(path))
            _scanPaths.Add(path);
    }

    public async Task ScanAsync(CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            foreach (var path in _scanPaths)
            {
                ScanProgress?.Invoke(path);
                // VST.NET / native bridge integration point
                foreach (var dll in Directory.GetFiles(path, "*.dll", SearchOption.AllDirectories))
                {
                    if (ct.IsCancellationRequested) return;
                    var desc = new PluginDescriptor
                    {
                        Id = Guid.NewGuid(),
                        Name = Path.GetFileNameWithoutExtension(dll),
                        Path = dll,
                        Format = PluginFormat.Vst3,
                        Category = "Effect"
                    };
                    _database[desc.Path] = desc;
                    PluginDiscovered?.Invoke(desc);
                }
            }
        }, ct);
    }

    public void RegisterBuiltIn(IPlugin plugin)
    {
        var desc = new PluginDescriptor
        {
            Id = plugin.Id,
            Name = plugin.Name,
            Format = PluginFormat.BuiltIn,
            Category = plugin.Category,
            IsInstrument = plugin.IsInstrument
        };
        _database[plugin.Id.ToString()] = desc;
        _loaded[plugin.Id] = plugin;
    }

    public IPlugin? LoadPlugin(PluginDescriptor descriptor)
    {
        if (descriptor.Format == PluginFormat.BuiltIn && _loaded.TryGetValue(descriptor.Id, out var builtIn))
            return builtIn;

        // Sandboxed load wrapper — isolate native VST crashes
        try
        {
            return LoadNativePlugin(descriptor);
        }
        catch (Exception ex)
        {
            ScanProgress?.Invoke($"Failed to load {descriptor.Name}: {ex.Message}");
            return null;
        }
    }

    private static IPlugin? LoadNativePlugin(PluginDescriptor descriptor)
    {
        // Placeholder for VST.NET / interop bridge
        return null;
    }

    public void Unload(Guid pluginId)
    {
        if (_loaded.TryRemove(pluginId, out var plugin))
            plugin.Dispose();
    }
}

public sealed class PluginDescriptor
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string Category { get; set; } = "";
    public PluginFormat Format { get; set; }
    public bool IsInstrument { get; set; }
    public string? Manufacturer { get; set; }
}
