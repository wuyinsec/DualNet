using System.IO;
using System.Text.Json;
using DualNet.Models;

namespace DualNet.Services;

public sealed class SiteProfileStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _profileFilePath;
    private readonly string _stateFilePath;

    public SiteProfileStore()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var directory = Path.Combine(appData, "DualNet");
        _profileFilePath = Path.Combine(directory, "site-profiles.json");
        _stateFilePath = Path.Combine(directory, "state.json");
    }

    public IReadOnlyList<SiteProfile> LoadProfiles()
    {
        if (!File.Exists(_profileFilePath))
        {
            return [CreateDefaultProfile()];
        }

        try
        {
            var json = File.ReadAllText(_profileFilePath);
            var profiles = JsonSerializer.Deserialize<List<SiteProfile>>(json, SerializerOptions);
            if (profiles is not { Count: > 0 })
            {
                return [CreateDefaultProfile()];
            }

            foreach (var profile in profiles)
            {
                NormalizeProfile(profile);
            }

            return profiles;
        }
        catch
        {
            return [CreateDefaultProfile()];
        }
    }

    public void SaveProfiles(IEnumerable<SiteProfile> profiles)
    {
        foreach (var profile in profiles)
        {
            NormalizeProfile(profile);
        }

        var directory = Path.GetDirectoryName(_profileFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(profiles, SerializerOptions);
        File.WriteAllText(_profileFilePath, json);
    }

    public string ProfileFilePath => _profileFilePath;

    public string? LoadCurrentProfileId()
    {
        if (!File.Exists(_stateFilePath))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(_stateFilePath);
            var state = JsonSerializer.Deserialize<SiteProfileState>(json, SerializerOptions);
            return state?.CurrentProfileId;
        }
        catch
        {
            return null;
        }
    }

    public void SaveCurrentProfileId(string profileId)
    {
        var directory = Path.GetDirectoryName(_stateFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(new SiteProfileState { CurrentProfileId = profileId }, SerializerOptions);
        File.WriteAllText(_stateFilePath, json);
    }

    private static SiteProfile CreateDefaultProfile()
    {
        return new SiteProfile
        {
            ProfileName = "默认现场方案",
            CustomerName = "未绑定单位",
            Notes = "首次启动自动创建"
        };
    }

    private static void NormalizeProfile(SiteProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.Id))
        {
            profile.Id = Guid.NewGuid().ToString("N");
        }

        if (!Enum.IsDefined(profile.NetworkMode))
        {
            profile.NetworkMode = NetworkMode.Single;
        }

        if (profile.IntranetRouteTargets.Count == 0 && !string.IsNullOrWhiteSpace(profile.IntranetCidr))
        {
            profile.IntranetRouteTargets.Add(new IntranetRouteTarget
            {
                Cidr = profile.IntranetCidr.Trim(),
                Notes = "兼容旧版内网路由网段"
            });
        }

        profile.IntranetRouteTargets = profile.IntranetRouteTargets
            .Where(target => !string.IsNullOrWhiteSpace(target.Cidr))
            .Select(target => new IntranetRouteTarget
            {
                Cidr = target.Cidr.Trim(),
                Notes = target.Notes.Trim()
            })
            .ToList();

        profile.IntranetCidr = profile.IntranetRouteTargets.FirstOrDefault()?.Cidr ?? profile.IntranetCidr.Trim();
    }

    private sealed class SiteProfileState
    {
        public string CurrentProfileId { get; set; } = string.Empty;
    }
}
