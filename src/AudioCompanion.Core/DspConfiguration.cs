using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AudioCompanion.Core;

public static partial class DspConfiguration
{
    [GeneratedRegex(@"\{[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\}$")]
    private static partial Regex EndpointGuidPattern();
    private static string N(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);
    public static string EndpointGuid(string id)
    {
        var match = EndpointGuidPattern().Match(id);
        return match.Success ? match.Value : throw new InvalidDataException("An output needs a valid Windows endpoint GUID");
    }
    public static (double Direct, double Cross) SpatialMatrix(double intensity)
    {
        var s = Math.Clamp(intensity, 0, 100) / 100;
        var width = 1 + .65 * s;
        var direct = (1 + width) / 2;
        var cross = (1 - width) / 2;
        var feed = .08 * s;
        return ((direct + feed * cross) / (1 + feed), (cross + feed * direct) / (1 + feed));
    }
    public static double Headroom(AudioProfile profile)
    {
        ProfileStore.ValidateGains(profile.Gains);
        var (a,b) = profile.SpatialEnabled ? SpatialMatrix(profile.SpatialIntensity) : (1d,0d);
        var boost = Math.Max(0, profile.Gains.Max()) + 20 * Math.Log10(Math.Abs(a) + Math.Abs(b));
        return boost > 0 ? -(boost + 1) : 0;
    }
    public static string Generate(AppSettings settings)
    {
        ProfileStore.Validate(settings);
        var b = new StringBuilder("# Audio Companion — managed output processing\n# PC EQ is separate from earbud EQ.\n");
        if (settings.GlobalBypass) return b.Append("# Global bypass is enabled.\n").ToString();
        foreach (var p in settings.Profiles.Where(p => p.Active && !p.Bypass))
        {
            b.AppendLine("Device: " + EndpointGuid(p.EndpointId));
            b.AppendLine("Stage: post-mix");
            b.AppendLine("Channel: ALL");
            b.AppendLine("Preamp: " + N(Headroom(p)) + " dB");
            b.AppendLine("GraphicEQ: " + string.Join("; ", Presets.Frequencies.Zip(p.Gains, (f,g) => f + " " + N(g))));
            if (p.SpatialEnabled)
            {
                var (a,c) = SpatialMatrix(p.SpatialIntensity);
                b.AppendLine("If: inputChannelCount == 2 and outputChannelCount == 2");
                b.AppendLine($"Copy: L={N(a)}*L+{N(c)}*R R={N(a)}*R+{N(c)}*L");
                b.AppendLine("EndIf:");
            }
        }
        return b.Append("Device: all\nChannel: ALL\nStage: post-mix\n").ToString();
    }
}
