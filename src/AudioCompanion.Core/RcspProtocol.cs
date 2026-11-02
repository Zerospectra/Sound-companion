using System.Buffers.Binary;

namespace AudioCompanion.Core;

public record RcspFrame(byte Flag, byte Opcode, byte[] Body)
{
    public byte? Status => Flag == 0 && Body.Length >= 2 ? Body[0] : null;
    public byte? Sequence => Body.Length >= (Flag == 0 ? 2 : 1) ? Body[Flag == 0 ? 1 : 0] : null;
    public byte[] Payload => Body.Length >= (Flag == 0 ? 2 : 1) ? Body[(Flag == 0 ? 2 : 1)..] : [];
}
public sealed class RcspParser
{
    private readonly List<byte> buffer = [];
    public int RejectedFrames { get; private set; }
    public IReadOnlyList<RcspFrame> Push(ReadOnlySpan<byte> chunk)
    {
        var output = new List<RcspFrame>();
        foreach (var value in chunk)
        {
            buffer.Add(value);
            while (buffer.Count >= 3 && !(buffer[0] == 0xfe && buffer[1] == 0xdc && buffer[2] == 0xba)) buffer.RemoveAt(0);
            if (buffer.Count < 7) continue;
            var count = (buffer[5] << 8) | buffer[6];
            if (count > 8192) { RejectedFrames++; buffer.RemoveAt(0); continue; }
            if (buffer.Count < count + 8) continue;
            if (buffer[count+7] != 0xef || buffer[3] is not (0x00 or 0x80 or 0xc0))
            { RejectedFrames++; buffer.RemoveAt(0); continue; }
            output.Add(new(buffer[3],buffer[4],buffer.GetRange(7,count).ToArray()));
            buffer.RemoveRange(0,count+8);
        }
        return output;
    }
    public static byte[] Encode(byte flag, byte opcode, ReadOnlySpan<byte> body)
    {
        if (body.Length > 8192) throw new ArgumentOutOfRangeException(nameof(body));
        var bytes = new byte[body.Length+8];
        bytes[0]=0xfe; bytes[1]=0xdc; bytes[2]=0xba; bytes[3]=flag; bytes[4]=opcode;
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(5), (ushort)body.Length);
        body.CopyTo(bytes.AsSpan(7)); bytes[^1]=0xef; return bytes;
    }
    public static Dictionary<byte,byte[]> Attributes(ReadOnlySpan<byte> bytes)
    {
        var result = new Dictionary<byte,byte[]>();
        while (!bytes.IsEmpty)
        {
            var n=bytes[0];
            if (n<1 || n+1>bytes.Length) throw new InvalidDataException("Truncated RCSP attribute");
            result[bytes[1]]=bytes[2..(n+1)].ToArray(); bytes=bytes[(n+1)..];
        }
        return result;
    }
    public static List<DiagnosticReading> UnverifiedBattery(Dictionary<byte,byte[]> attributes, DateTimeOffset timestamp)
    {
        if (!attributes.TryGetValue(0,out var raw) || raw.Length!=3) return [];
        // Related Neo interpretation is not evidence of a Neo+ battery layout.
        var result = new List<DiagnosticReading>();
        for (var i=0;i<3;i++)
        {
            var field = new[]{"leftBattery","rightBattery","caseBattery"}[i];
            var label = new[]{"Left earbud battery","Right earbud battery","Case battery"}[i];
            var percent=raw[i]&0x7f;
            result.Add(new(field,label,percent<=100 ? percent+"%" : "Unknown", "RCSP attribute 0x00",timestamp,Availability.Unverified,
                "Provisional Neo layout; byte "+i+" = 0x"+raw[i].ToString("X2")+". Zero may mean absent telemetry. Charging and dock state are not inferred.",false));
        }
        return result;
    }
}
public static class CaptureInspector
{
    public static IReadOnlyList<RcspFrame> Read(Stream input)
    {
        // Scan candidate frames within a bounded capture. This deliberately does not claim
        // HCI/L2CAP/RFCOMM reassembly or infer command semantics from matching bytes.
        var parser = new RcspParser();
        var frames = new List<RcspFrame>();
        var bytes = new byte[65536];
        long total=0; int count;
        while ((count=input.Read(bytes))>0)
        {
            total+=count;
            if (total>128*1024*1024) throw new InvalidDataException("Capture exceeds 128 MB; export a shorter capture.");
            frames.AddRange(parser.Push(bytes.AsSpan(0,count)));
            if (frames.Count>100000) throw new InvalidDataException("Too many candidate frames");
        }
        return frames;
    }
}
