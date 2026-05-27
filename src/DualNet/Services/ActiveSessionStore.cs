using System.IO;
using System.Text.Json;
using DualNet.Models;

namespace DualNet.Services;

public sealed class ActiveSessionStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _sessionFilePath;

    public ActiveSessionStore()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var directory = Path.Combine(appData, "DualNet");
        _sessionFilePath = Path.Combine(directory, "active-session.json");
    }

    public ActiveNetworkSession? Load()
    {
        if (!File.Exists(_sessionFilePath))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(_sessionFilePath);
            var session = JsonSerializer.Deserialize<ActiveNetworkSession>(json, SerializerOptions);
            if (session?.AppliedRouteRule is not null && session.AppliedRouteRules.Count == 0)
            {
                session.AppliedRouteRules.Add(session.AppliedRouteRule);
            }

            return session;
        }
        catch
        {
            return null;
        }
    }

    public void Save(ActiveNetworkSession session)
    {
        var directory = Path.GetDirectoryName(_sessionFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(session, SerializerOptions);
        File.WriteAllText(_sessionFilePath, json);
    }

    public void Clear()
    {
        if (File.Exists(_sessionFilePath))
        {
            File.Delete(_sessionFilePath);
        }
    }
}
