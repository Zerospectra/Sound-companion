using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using AudioCompanion.Core;

namespace AudioCompanion.Windows;

public sealed class BluetoothTransport : IDisposable
{
    private nint socket = -1;
    private int winsockStarted;
    private readonly RcspParser parser = new();
    private byte sequence=0x50;
    public List<string> Trace {get;}=[];
    public void Connect(string address,int channel,CancellationToken token,Guid? service=null)
    {
        var endpoint=BluetoothSocketAddress.Build(address,channel,service);
        var startup=WSAStartup(0x202,new byte[512]);if(startup!=0)throw new Win32Exception(startup);
        winsockStarted=1;
        try
        {
            socket=NativeSocket(32,1,3);
            if(socket==-1)throw new Win32Exception(WSAGetLastError());
            using var registration=token.Register(Dispose);
            Trace.Add(channel==0?"CONNECT service "+service:"CONNECT channel "+channel);
            if(NativeConnect(socket,endpoint,endpoint.Length)!=0)throw new Win32Exception(WSAGetLastError());
            int timeout=400;SetSockOpt(socket,0xffff,0x1006,ref timeout,4);timeout=2000;SetSockOpt(socket,0xffff,0x1005,ref timeout,4);
            Authenticate(token);
        }
        catch{Dispose();throw;}
    }
    private void Authenticate(CancellationToken token)
    {
        var authentication=new RcspAuthentication(RandomNumberGenerator.GetBytes(16));
        Send(authentication.Start());
        var buffer=new List<byte>();
        var until=DateTime.UtcNow.AddSeconds(6);
        while(DateTime.UtcNow<until)
        {
            token.ThrowIfCancellationRequested();buffer.AddRange(Receive());
            while(buffer.Count>0)
            {
                var n=buffer[0] switch{0 or 1=>17,2=>5,_=>throw new InvalidDataException("Unrecognized RCSP authentication response")};
                if(buffer.Count<n)break;
                var msg=buffer.GetRange(0,n).ToArray();buffer.RemoveRange(0,n);
                var response=authentication.Accept(msg);
                if(response is not null)Send(response);
                if(authentication.Complete)return;
            }
        }
        throw new TimeoutException("RCSP authentication timed out. This model may use another service or protocol.");
    }
    public byte[] Read(byte opcode,byte[] payload,CancellationToken token)
    {
        // Production probe permits read opcodes only. No unverified settings writes.
        if(opcode is not (0x03 or 0xc1))throw new InvalidOperationException("Unverified write commands are disabled");
        sequence++;var request=RcspParser.Encode(0xc0,opcode,new[]{sequence}.Concat(payload).ToArray());Send(request);
        var until=DateTime.UtcNow.AddSeconds(3);
        while(DateTime.UtcNow<until)
        {
            token.ThrowIfCancellationRequested();
            foreach(var frame in parser.Push(Receive()))
            {
                if(frame.Flag==0xc0&&frame.Opcode==opcode&&frame.Sequence==sequence)
                    throw new InvalidDataException("The Bluetooth service echoed the command instead of returning a device reply.");
                if(frame.Flag!=0||frame.Opcode!=opcode||frame.Sequence!=sequence)continue;
                if(frame.Status!=0)throw new InvalidDataException("Device rejected read command: "+frame.Status);
                return frame.Payload;
            }
        }
        throw new TimeoutException("No response to RCSP read 0x"+opcode.ToString("X2"));
    }
    private void Send(byte[] bytes)
    {
        Trace.Add("TX "+Convert.ToHexString(bytes));
        var offset=0;
        while(offset<bytes.Length){var part=bytes[offset..];var n=NativeSend(socket,part,part.Length,0);if(n<=0)throw new Win32Exception(WSAGetLastError());offset+=n;}
    }
    private byte[] Receive()
    {
        var bytes=new byte[4096];var n=NativeReceive(socket,bytes,bytes.Length,0);
        if(n<0){var error=WSAGetLastError();if(error==10060)return [];throw new Win32Exception(error);}
        if(n==0)throw new IOException("The earbuds closed the control connection");
        var received=bytes[..n];Trace.Add("RX "+Convert.ToHexString(received));return received;
    }
    public void Dispose(){var previous=Interlocked.Exchange(ref socket,-1);if(previous!=-1)CloseSocket(previous);if(Interlocked.Exchange(ref winsockStarted,0)==1)WSACleanup();}
    [DllImport("ws2_32.dll",EntryPoint="socket",SetLastError=true)]private static extern nint NativeSocket(int family,int type,int protocol);
    [DllImport("ws2_32.dll",EntryPoint="connect",SetLastError=true)]private static extern int NativeConnect(nint handle,byte[] address,int length);
    [DllImport("ws2_32.dll",EntryPoint="send",SetLastError=true)]private static extern int NativeSend(nint handle,byte[] bytes,int length,int flags);
    [DllImport("ws2_32.dll",EntryPoint="recv",SetLastError=true)]private static extern int NativeReceive(nint handle,byte[] bytes,int length,int flags);
    [DllImport("ws2_32.dll",EntryPoint="setsockopt")]private static extern int SetSockOpt(nint handle,int level,int option,ref int value,int length);
    [DllImport("ws2_32.dll",EntryPoint="closesocket")]private static extern int CloseSocket(nint handle);
    [DllImport("ws2_32.dll")]private static extern int WSAStartup(ushort version,byte[] data);
    [DllImport("ws2_32.dll")]private static extern int WSACleanup();
    [DllImport("ws2_32.dll")]private static extern int WSAGetLastError();
}

public sealed class OraimoAdapter : IDeviceAdapter
{
    private string? address;
    public string Model=>"SpaceBuds Neo+ · OTW-323P";
    public List<string> LastTrace {get;private set;}=[];
    public IReadOnlyList<DeviceCapability> Capabilities {get;}=new[]{
        ("anc","Noise cancellation","ANC / Off / Transparency"),("game","Game mode","Onboard low-latency mode"),
        ("sound360","Sound360","Onboard spatial audio"),("eq","Onboard equalizer","Separate from PC EQ"),
        ("gestures","Touch controls","Single / double / triple tap actions"),("finder","Find earbuds","Nearby sound command")
    }.Select(v=>new DeviceCapability(v.Item1,v.Item2,"Awaiting Neo+ verification",v.Item3+". Official-app capture and device readback required.")).ToArray();
    public Task ConnectAsync(string selectedAddress,CancellationToken cancellationToken=default)
    { cancellationToken.ThrowIfCancellationRequested();address=selectedAddress;return Task.CompletedTask; }
    public Task DisconnectAsync(){address=null;return Task.CompletedTask;}
    public Task SetAsync(string capability,object value,CancellationToken cancellationToken=default)=>throw new NotSupportedException("This Neo+ setting is not verified. Import official-app captures before enabling writes.");
    public async Task<IReadOnlyList<DiagnosticReading>> ReadAsync(CancellationToken cancellationToken=default)
    {
        var selected=address??throw new InvalidOperationException("Choose your paired earbuds first");
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);timeout.CancelAfter(TimeSpan.FromSeconds(14));
        return await Task.Run<IReadOnlyList<DiagnosticReading>>(()=>
        {
            using var transport=new BluetoothTransport();using var registration=timeout.Token.Register(transport.Dispose);
            try
            {
                transport.Connect(selected,0,timeout.Token,BluetoothSocketAddress.SerialService);
                var target=transport.Read(3,[255,255,255,255,0],timeout.Token);
                var attrs=RcspParser.Attributes(transport.Read(0xc1,[255,255,255,255],timeout.Token));
                var result=RcspParser.UnverifiedBattery(attrs,DateTimeOffset.UtcNow);
                result.Add(new("targetInfo","Raw target info",Convert.ToHexString(target),"Bluetooth RCSP read",DateTimeOffset.UtcNow,Availability.Live,"Firmware fields have not been decoded."));
                foreach(var attr in attrs.Where(a=>a.Key!=0))result.Add(new("attribute"+attr.Key,"RCSP attribute 0x"+attr.Key.ToString("X2"),Convert.ToHexString(attr.Value),"Bluetooth RCSP read",DateTimeOffset.UtcNow,Availability.Live,"Raw bytes; semantics unverified."));
                return result;
            }
            finally{LastTrace=transport.Trace.ToList();}
        },timeout.Token);
    }
}
