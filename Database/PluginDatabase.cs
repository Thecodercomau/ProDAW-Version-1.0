using Microsoft.Data.Sqlite;
using ProDAW.Core.Plugins;
using System.IO;

namespace ProDAW.Database;

public sealed class PluginDatabase : IDisposable
{
    private readonly string _connectionString;

    public PluginDatabase(string dbPath)
    {
        var dir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        _connectionString = $"Data Source={dbPath}";
        Initialize();
    }

    private void Initialize()
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Plugins (
                Id TEXT PRIMARY KEY,
                Name TEXT NOT NULL,
                Path TEXT,
                Category TEXT,
                Format INTEGER,
                IsInstrument INTEGER,
                Manufacturer TEXT,
                LastScanned TEXT
            );
            CREATE TABLE IF NOT EXISTS Presets (
                Id TEXT PRIMARY KEY,
                PluginId TEXT NOT NULL,
                Name TEXT NOT NULL,
                Data TEXT NOT NULL,
                FOREIGN KEY (PluginId) REFERENCES Plugins(Id)
            );
            CREATE TABLE IF NOT EXISTS ProjectHistory (
                Id TEXT PRIMARY KEY,
                ProjectId TEXT,
                Path TEXT NOT NULL,
                SavedAt TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public void UpsertPlugin(PluginDescriptor plugin)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT OR REPLACE INTO Plugins (Id, Name, Path, Category, Format, IsInstrument, Manufacturer, LastScanned)
            VALUES ($id, $name, $path, $category, $format, $instrument, $mfr, $scanned)
            """;
        cmd.Parameters.AddWithValue("$id", plugin.Id.ToString());
        cmd.Parameters.AddWithValue("$name", plugin.Name);
        cmd.Parameters.AddWithValue("$path", plugin.Path);
        cmd.Parameters.AddWithValue("$category", plugin.Category);
        cmd.Parameters.AddWithValue("$format", (int)plugin.Format);
        cmd.Parameters.AddWithValue("$instrument", plugin.IsInstrument ? 1 : 0);
        cmd.Parameters.AddWithValue("$mfr", plugin.Manufacturer ?? "");
        cmd.Parameters.AddWithValue("$scanned", DateTime.UtcNow.ToString("O"));
        cmd.ExecuteNonQuery();
    }

    public List<PluginDescriptor> GetAllPlugins()
    {
        var list = new List<PluginDescriptor>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Path, Category, Format, IsInstrument, Manufacturer FROM Plugins ORDER BY Name";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new PluginDescriptor
            {
                Id = Guid.Parse(reader.GetString(0)),
                Name = reader.GetString(1),
                Path = reader.IsDBNull(2) ? "" : reader.GetString(2),
                Category = reader.GetString(3),
                Format = (PluginFormat)reader.GetInt32(4),
                IsInstrument = reader.GetInt32(5) == 1,
                Manufacturer = reader.IsDBNull(6) ? null : reader.GetString(6)
            });
        }
        return list;
    }

    public void SavePreset(Guid pluginId, string name, string jsonData)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT OR REPLACE INTO Presets (Id, PluginId, Name, Data) VALUES ($id, $pid, $name, $data)";
        cmd.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        cmd.Parameters.AddWithValue("$pid", pluginId.ToString());
        cmd.Parameters.AddWithValue("$name", name);
        cmd.Parameters.AddWithValue("$data", jsonData);
        cmd.ExecuteNonQuery();
    }

    public void LogProjectSave(Guid projectId, string path)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO ProjectHistory (Id, ProjectId, Path, SavedAt) VALUES ($id, $pid, $path, $at)";
        cmd.Parameters.AddWithValue("$id", Guid.NewGuid().ToString());
        cmd.Parameters.AddWithValue("$pid", projectId.ToString());
        cmd.Parameters.AddWithValue("$path", path);
        cmd.Parameters.AddWithValue("$at", DateTime.UtcNow.ToString("O"));
        cmd.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    public void Dispose() { }
}
