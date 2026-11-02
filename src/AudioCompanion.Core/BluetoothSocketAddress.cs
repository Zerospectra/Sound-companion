using System.Buffers.Binary;

namespace AudioCompanion.Core;

public static class BluetoothSocketAddress
{
    public static readonly Guid JieliService = new("fe010000-1234-5678-abcd-00805f9b34fb");
    public static readonly Guid SerialService = new("00001101-0000-1000-8000-00805f9b34fb");
    public static byte[] Build(string address,int channel,Guid? service=null)
    {
        var compact=address.Replace(":","",StringComparison.Ordinal);
        if(compact.Length!=12||compact.Any(c=>!Uri.IsHexDigit(c)))throw new ArgumentException("Expected a six-byte Bluetooth address");
        if(channel is <0 or >30 || channel==0&&(service is null||service==Guid.Empty))throw new ArgumentOutOfRangeException(nameof(channel));
        var endpoint=new byte[30];BinaryPrimitives.WriteUInt16LittleEndian(endpoint,32);
        BinaryPrimitives.WriteUInt64LittleEndian(endpoint.AsSpan(2),Convert.ToUInt64(compact,16));
        if(channel==0)service!.Value.ToByteArray().CopyTo(endpoint,10);
        BinaryPrimitives.WriteUInt32LittleEndian(endpoint.AsSpan(26),(uint)channel);
        return endpoint;
    }
}
