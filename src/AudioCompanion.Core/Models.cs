using System.Globalization;

namespace AudioCompanion.Core;

public record AudioEndpoint(string Id, string Name, bool IsDefault, string Transport)
{
    public override string ToString() => Name + (IsDefault ? "  ·  Default output" : "");
}
public record Preset(string Id, string Name, double[] Gains, bool BuiltIn = false)
{
    public override string ToString() => Name;
}
public static class Presets
{
    public static readonly int[] Frequencies = [50, 100, 400, 1000, 2500, 6300, 16000];
    public static readonly Preset[] BuiltIn = [
        new("flat", "Flat", [0,0,0,0,0,0,0], true),
        new("standard", "Standard", [-3,-2,4,1,2,1,3], true),
        new("havybass", "HavyBass", [10,6,4,-1,-2,-3,1], true),
        new("rock", "Rock", [3,2,-3,3,-1,3,2], true),
        new("jazz", "Jazz", [-6,-3,-1,1,1,4,6], true),
        new("vocal", "Vocal", [-6,-3,6,4,3,-5,-6], true)];
}
public sealed class AudioProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string EndpointId { get; set; } = "";
    public string Name { get; set; } = "My headphones";
    public double[] Gains { get; set; } = new double[7];
    public string PresetId { get; set; } = "flat";
    public bool SpatialEnabled { get; set; }
    public double SpatialIntensity { get; set; } = 40;
    public bool Bypass { get; set; }
    public bool Active { get; set; } = true;
    public override string ToString() => Name;
}
public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 1;
    public List<AudioProfile> Profiles { get; set; } = [];
    public List<Preset> CustomPresets { get; set; } = [];
    public string? SelectedProfileId { get; set; }
    public string? SelectedBluetoothAddress { get; set; }
    public string? ApoConfigDirectory { get; set; }
    public bool StartWithWindows { get; set; }
    public bool MinimizeToTray { get; set; } = true;
    public bool GlobalBypass { get; set; }
}
public enum Availability { Live, Stale, NotReported, Unverified, Unavailable }
public record DiagnosticReading(string Key, string Label, string? Value, string Source,
    DateTimeOffset? UpdatedAt, Availability Availability, string? Note = null, bool Verified = true)
{
    public string DisplayValue => Availability switch
    {
        Availability.NotReported => "Not reported by device",
        Availability.Unavailable when Value is null => "Currently unavailable",
        Availability.Unverified => Value is null ? "Not yet verified" : Value + " · unverified",
        Availability.Stale => (Value ?? "Unknown") + " · last known" + (Verified ? "" : " · unverified"),
        _ => Value ?? "Unknown"
    };
    public string Details => Source + " · " + (Availability switch { Availability.Live=>"Updated", Availability.Stale=>"Last known", Availability.NotReported=>"Not reported", Availability.Unverified=>"Unverified", _=>"Unavailable" }) + (UpdatedAt is {} t ? " · " + t.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) : "") + (Note is null ? "" : "\n" + Note);
    public DiagnosticReading MarkStale() => this with { Availability = Value is null ? Availability : Availability.Stale };
}
public record HardwareDevice(string InstanceId, string Name, string Transport, string HardwareIds, string Manufacturer, string? Address = null);
public record BluetoothDevice(string Address, string Name, bool? Connected, bool Remembered);
public record DeviceCapability(string Key, string Name, string Status, string Explanation, bool CanWrite = false);
public record BackendStatus(bool Installed, bool Integrated, string? Directory, string Message);
public interface IAudioBackend
{
    BackendStatus Inspect();
    Task ApplyAsync(AppSettings settings, CancellationToken cancellationToken = default);
    Task RestoreAsync(CancellationToken cancellationToken = default);
}
public interface IDiagnosticsProvider
{
    Task<IReadOnlyList<DiagnosticReading>> ReadAsync(CancellationToken cancellationToken = default);
}
public interface IDeviceAdapter : IDiagnosticsProvider
{
    string Model { get; }
    IReadOnlyList<DeviceCapability> Capabilities { get; }
    Task ConnectAsync(string address, CancellationToken cancellationToken = default);
    Task DisconnectAsync();
    Task SetAsync(string capability, object value, CancellationToken cancellationToken = default);
}
public static class DiagnosticCatalog
{
    public static readonly (string Key, string Label)[] Fields = [
        ("leftBattery","Left earbud battery"),("rightBattery","Right earbud battery"),("caseBattery","Case battery"),
        ("leftCharging","Left earbud charging"),("rightCharging","Right earbud charging"),("caseCharging","Case charging"),
        ("leftDocked","Left earbud in case"),("rightDocked","Right earbud in case"),("lid","Case lid"),
        ("health","Battery health"),("capacity","Battery capacity"),("cycles","Charge cycles"),
        ("voltage","Battery voltage"),("temperature","Temperature"),("firmware","Firmware")];
    public static List<DiagnosticReading> Unknown() => Fields.Select(f => new DiagnosticReading(f.Key, f.Label, null, "Device support", null, Availability.Unverified, "Not yet verified for this model.", false)).ToList();
    public static List<DiagnosticReading> Merge(IEnumerable<DiagnosticReading> oldValues, IEnumerable<DiagnosticReading> incoming)
    {
        var values = oldValues.ToDictionary(v => v.Key, v => v.MarkStale());
        foreach (var reading in incoming)
            values[reading.Key] = reading.Value is null && values.TryGetValue(reading.Key,out var old) && old.Value is not null
                ? old.MarkStale() with { Note = reading.Note ?? old.Note } : reading;
        return values.Values.ToList();
    }
}
