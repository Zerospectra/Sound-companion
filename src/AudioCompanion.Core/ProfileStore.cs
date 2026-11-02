using System.Text.Json;

namespace AudioCompanion.Core;

public sealed class ProfileStore(string directory)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    public string DirectoryPath { get; } = Path.GetFullPath(directory);
    public string? RecoveryMessage { get; private set; }
    public AppSettings Load()
    {
        var path = Path.Combine(DirectoryPath, "settings.json");
        if (!File.Exists(path)) return new();
        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Options) ?? throw new InvalidDataException("Empty settings");
            Validate(settings);
            return settings;
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or ArgumentException)
        {
            var backup = path + ".invalid-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
            File.Copy(path, backup);
            RecoveryMessage = "Invalid settings were preserved at " + backup + ". Starting with defaults.";
            return new();
        }
    }
    public void Save(AppSettings settings)
    {
        Validate(settings);
        Directory.CreateDirectory(DirectoryPath);
        AtomicWrite(Path.Combine(DirectoryPath, "settings.json"), JsonSerializer.Serialize(settings, Options));
    }
    public static void AtomicWrite(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllText(temp, content, new System.Text.UTF8Encoding(false)); File.Move(temp, path, true); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    public static void Validate(AppSettings settings)
    {
        if (settings.SchemaVersion != 1) throw new InvalidDataException("Unsupported profile version");
        if (settings.Profiles is null || settings.CustomPresets is null) throw new InvalidDataException("Missing profile lists");
        var ids = new HashSet<string>();
        foreach (var p in settings.Profiles)
        {
            if (p is null || string.IsNullOrWhiteSpace(p.Id) || !ids.Add(p.Id) || string.IsNullOrWhiteSpace(p.Name)) throw new InvalidDataException("Invalid profile");
            if (string.IsNullOrWhiteSpace(p.EndpointId)) throw new InvalidDataException("Missing audio endpoint");
            DspConfiguration.EndpointGuid(p.EndpointId);
            ValidateGains(p.Gains);
            if (!double.IsFinite(p.SpatialIntensity) || p.SpatialIntensity is < 0 or > 100) throw new InvalidDataException("Invalid spatial intensity");
        }
        foreach (var group in settings.Profiles.Where(p => p.Active).GroupBy(p => p.EndpointId))
            if (group.Count() > 1) throw new InvalidDataException("Multiple active profiles on one output");
        var presetIds = new HashSet<string>(Presets.BuiltIn.Select(p => p.Id));
        foreach (var p in settings.CustomPresets)
        {
            if (p is null || p.BuiltIn || string.IsNullOrWhiteSpace(p.Name) || !presetIds.Add(p.Id)) throw new InvalidDataException("Invalid preset");
            ValidateGains(p.Gains);
        }
    }
    public static void ValidateGains(double[] gains)
    {
        if (gains is null || gains.Length != 7 || gains.Any(g => !double.IsFinite(g) || g is < -10 or > 10)) throw new InvalidDataException("EQ requires seven finite gains between -10 and +10 dB");
    }
}
