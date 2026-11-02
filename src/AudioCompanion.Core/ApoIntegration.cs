using System.Text;

namespace AudioCompanion.Core;

public sealed class ApoIntegration(string configDirectory) : IAudioBackend
{
    public const string StartMarker = "# BEGIN AudioCompanion managed include";
    public const string EndMarker = "# END AudioCompanion managed include";
    public static readonly string ManagedName = Path.Combine("audio-companion", "config.txt");
    public string ConfigDirectory { get; } = Path.GetFullPath(configDirectory);
    private string MainPath => Path.Combine(ConfigDirectory, "config.txt");
    public BackendStatus Inspect()
    {
        var installed = File.Exists(MainPath);
        var integrated = installed && File.ReadAllText(MainPath).Contains(StartMarker, StringComparison.Ordinal);
        return new(installed, integrated, ConfigDirectory, !installed ? "Equalizer APO config.txt was not found." : integrated ? "Configuration linked · audible verification required" : "Equalizer APO found · integration needed");
    }
    public Task ApplyAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var text = DspConfiguration.Generate(settings);
        var status = Inspect();
        if (!status.Installed) throw new InvalidOperationException(status.Message);
        if (!status.Integrated) throw new InvalidOperationException("Link Equalizer APO first using Settings → Connect audio backend.");
        ProfileStore.AtomicWrite(Path.Combine(ConfigDirectory, ManagedName), text);
        return Task.CompletedTask;
    }
    public void Integrate()
    {
        if (!File.Exists(MainPath)) throw new FileNotFoundException("Select Equalizer APO's config folder containing config.txt.");
        var bytes = File.ReadAllBytes(MainPath);
        var text = Decode(bytes, out var encoding);
        if (text.Contains(StartMarker, StringComparison.Ordinal)) return;
        var backup = MainPath + ".audio-companion-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".bak";
        File.WriteAllBytes(backup, bytes);
        ProfileStore.AtomicWrite(Path.Combine(ConfigDirectory, ManagedName), "# Audio Companion — bypass until a profile is applied.\n");
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var updated = text + (text.EndsWith('\n') ? "" : newline) + StartMarker + newline + "Include: " + ManagedName + newline + EndMarker + newline;
        WriteEncoded(MainPath, updated, encoding);
    }
    public Task RestoreAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!File.Exists(MainPath)) return Task.CompletedTask;
        var original = File.ReadAllBytes(MainPath);
        var text = Decode(original, out var encoding);
        var updated = RemoveManagedBlock(text);
        if (text != updated)
        {
            File.WriteAllBytes(MainPath + ".before-companion-restore-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".bak", original);
            WriteEncoded(MainPath, updated, encoding);
        }
        // Keep the now-inactive managed file: restoration never deletes someone else's files.
        return Task.CompletedTask;
    }
    public static string RemoveManagedBlock(string text)
    {
        var start = text.IndexOf(StartMarker, StringComparison.Ordinal);
        if (start < 0) return text;
        if (start > 0 && text[start - 1] != '\n') throw new InvalidDataException("Managed marker is not on its own line");
        var end = text.IndexOf(EndMarker, start, StringComparison.Ordinal);
        if (end < 0) throw new InvalidDataException("Managed block is damaged; restore from a backup manually.");
        end += EndMarker.Length;
        if (end < text.Length && text[end] == '\r') end++;
        if (end < text.Length && text[end] == '\n') end++;
        return text.Remove(start, end-start);
    }
    private static string Decode(byte[] bytes, out Encoding encoding)
    {
        encoding = bytes.AsSpan().StartsWith(new byte[]{0xff,0xfe}) ? new UnicodeEncoding(false,true,true)
            : bytes.AsSpan().StartsWith(new byte[]{0xfe,0xff}) ? new UnicodeEncoding(true,true,true)
            : new UTF8Encoding(bytes.AsSpan().StartsWith(new byte[]{0xef,0xbb,0xbf}), true);
        var preamble = encoding.GetPreamble();
        var skip = bytes.AsSpan().StartsWith(preamble) ? preamble.Length : 0;
        return encoding.GetString(bytes, skip, bytes.Length-skip);
    }
    private static void WriteEncoded(string path, string text, Encoding encoding)
    {
        var bytes = encoding.GetPreamble().Concat(encoding.GetBytes(text)).ToArray();
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllBytes(temp, bytes); File.Move(temp,path,true); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
