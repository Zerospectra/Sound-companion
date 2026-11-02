using System.Buffers.Binary;
using System.Text;

namespace AudioCompanion.Core;

public record CapturedRcspFrame(double Milliseconds, bool Received, int Handle, int Channel, RcspFrame Frame);
public record CaptureReport(string Format, int Records, IReadOnlyList<CapturedRcspFrame> Frames, IReadOnlyList<string> Notes);

public static class BluetoothCapture
{
    public static CaptureReport Inspect(Stream input)
    {
        if(!input.CanSeek)throw new ArgumentException("Capture stream must support seeking");
        if(input.Length>128*1024*1024)throw new InvalidDataException("Capture exceeds 128 MB; export a shorter capture.");
        var signature=new byte[8];var n=input.Read(signature);input.Position=0;
        if(n!=8||Encoding.ASCII.GetString(signature)!="btsnoop\0")
        {
            var raw=CaptureInspector.Read(input).Select(f=>new CapturedRcspFrame(0,false,-1,-1,f)).ToArray();
            return new("Raw candidate scan",0,raw,["Transport boundaries and direction are unknown. These candidate frames do not establish command semantics."]);
        }
        using var reader=new BinaryReader(input,Encoding.ASCII,true);
        reader.ReadBytes(8);
        uint U32()=>BinaryPrimitives.ReadUInt32BigEndian(reader.ReadBytes(4));
        var version=U32();var datalink=U32();
        if(version!=1||datalink!=1002)throw new InvalidDataException($"Unsupported btsnoop format: version {version}, link {datalink}. Export HCI UART/H4 btsnoop (1002).");
        var fragments=new Dictionary<(int Handle,bool Rx),List<byte>>();
        var parsers=new Dictionary<(int Handle,bool Rx,int Cid,int Dlci),RcspParser>();
        var frames=new List<CapturedRcspFrame>();int records=0;ulong? firstTime=null;int discarded=0;
        while(input.Position<input.Length)
        {
            if(input.Length-input.Position<24)throw new InvalidDataException("Truncated btsnoop record header");
            var original=U32();var included=U32();var flags=U32();U32();
            var timestamp=BinaryPrimitives.ReadUInt64BigEndian(reader.ReadBytes(8));firstTime??=timestamp;
            if(included>1024*1024||included>original||included>input.Length-input.Position)throw new InvalidDataException("Invalid btsnoop record length");
            var packet=reader.ReadBytes((int)included);records++;
            if(packet.Length<5||packet[0]!=2)continue;
            var handleFlags=BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(1));
            var payloadLength=BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(3));
            if(payloadLength!=packet.Length-5){discarded++;continue;}
            var handle=handleFlags&0xfff;var pb=(handleFlags>>12)&3;var rx=(flags&1)!=0;
            var key=(handle,rx);
            if(pb!=1)fragments[key]=[];
            if(!fragments.TryGetValue(key,out var accumulated)){discarded++;continue;}
            accumulated.AddRange(packet[5..]);
            if(accumulated.Count<4)continue;
            var required=(accumulated[0]|(accumulated[1]<<8))+4;
            if(accumulated.Count<required)continue;
            if(accumulated.Count!=required){fragments.Remove(key);discarded++;continue;}
            var cid=accumulated[2]|(accumulated[3]<<8);
            var l2cap=accumulated.Skip(4).ToArray();fragments.Remove(key);
            // Dynamic channels only. Filter structurally valid RFCOMM UIH data frames;
            // separate parsers prevent mixing devices, directions, CIDs and DLCIs.
            if(cid<0x40||l2cap.Length<4||(l2cap[0]&1)==0||(l2cap[1]&0xef)!=0xef)continue;
            var dlci=l2cap[0]>>2;if(dlci==0)continue;
            var length=l2cap[2]>>1;var offset=3;
            if((l2cap[2]&1)==0){if(l2cap.Length<5)continue;length|=l2cap[3]<<7;offset++;}
            var creditBytes=(l2cap[1]&0x10)!=0?1:0;
            // In credit-based RFCOMM, the optional credit octet is not included in Length.
            if(offset+creditBytes+length+1!=l2cap.Length){discarded++;continue;}
            var streamKey=(handle,rx,cid,dlci);
            if(!parsers.TryGetValue(streamKey,out var parser))parsers[streamKey]=parser=new RcspParser();
            var relative=timestamp>=firstTime.Value?(timestamp-firstTime.Value)/1000d:0;
            foreach(var frame in parser.Push(l2cap.AsSpan(offset+creditBytes,length)))
                frames.Add(new(relative,rx,handle,dlci,frame));
            if(frames.Count>100000)throw new InvalidDataException("Too many RCSP frames");
        }
        return new("Android btsnoop / HCI UART",records,frames,[
            "HCI ACL fragments and RCSP streams were reassembled separately per handle, direction and RFCOMM stream.",
            "RFCOMM channels are structural candidates; no setting semantics or Neo+ support are inferred automatically.",
            $"Discarded {discarded} truncated or structurally inconsistent ACL/RFCOMM packet(s)."]);
    }
}
