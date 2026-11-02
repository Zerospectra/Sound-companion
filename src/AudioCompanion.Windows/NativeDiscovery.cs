using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.IO;
using AudioCompanion.Core;

namespace AudioCompanion.Windows;

public static class NativeDiscovery
{
    public static List<BluetoothDevice> Bluetooth()
    {
        var search = new BtSearch { Size=Marshal.SizeOf<BtSearch>(),Authenticated=true,Remembered=true,Unknown=false,Connected=true,Inquiry=false };
        var info=new BtInfo {Size=Marshal.SizeOf<BtInfo>(),Name=""};
        var handle=BluetoothFindFirstDevice(ref search,ref info);
        if(handle==0){var error=Marshal.GetLastWin32Error();if(error is 259 or 1168 or 0)return [];if(error==5)return BluetoothFromPnp();throw new Win32Exception(error);}
        var result=new List<BluetoothDevice>();
        try
        {
            do
            {
                var hex=info.Address.ToString("X12");
                var address=string.Join(":",Enumerable.Range(0,6).Select(i=>hex.Substring(i*2,2)));
                result.Add(new(address,info.Name,info.Connected,info.Remembered||info.Authenticated));
                info.Size=Marshal.SizeOf<BtInfo>();
            }while(BluetoothFindNextDevice(handle,ref info));
        }
        finally {BluetoothFindDeviceClose(handle);}
        return result;
    }
    private static List<BluetoothDevice> BluetoothFromPnp()=>Hardware().Where(d=>d.InstanceId.StartsWith("BTHENUM\\DEV_",StringComparison.OrdinalIgnoreCase))
        .Select(d=>new BluetoothDevice(string.Join(":",Enumerable.Range(0,6).Select(i=>d.InstanceId.Substring(12+i*2,2))),d.Name,null,true)).ToList();
    public static List<DiagnosticReading> WindowsBattery(string address)
    {
        var compact=address.Replace(":","",StringComparison.Ordinal);
        if(compact.Length!=12||compact.Any(c=>!Uri.IsHexDigit(c)))throw new InvalidDataException("Invalid Bluetooth address");
        var handle=SetupDiGetClassDevs(0,null,0,6);
        if(handle==-1)throw new Win32Exception(Marshal.GetLastWin32Error());
        try
        {
            var info=new DevInfo{Size=Marshal.SizeOf<DevInfo>()};
            var batteryKey=new DevicePropertyKey{Format=new Guid("104ea319-6ee2-4701-bd47-8ddbf425bbe5"),Id=2};
            var found=new List<(string Name,byte Percent)>();
            for(uint i=0;SetupDiEnumDeviceInfo(handle,i,ref info);i++)
            {
                var id=new StringBuilder(2048);
                if(!SetupDiGetDeviceInstanceId(handle,ref info,id,id.Capacity,out _)||!id.ToString().Contains(compact,StringComparison.OrdinalIgnoreCase))continue;
                var data=new byte[16];
                if(SetupDiGetDeviceProperty(handle,ref info,ref batteryKey,out var type,data,(uint)data.Length,out var size,0)&&type==3&&size==1&&data[0]<=100)
                    found.Add((Property(handle,ref info,12),data[0]));
            }
            if(found.Count==0)return [];
            var distinct=found.Select(f=>f.Percent).Distinct().ToArray();
            var label=distinct.Length==1?distinct[0]+"%":string.Join(" / ",distinct.Select(p=>p+"%"));
            return [new("windowsBattery","Battery reported to Windows",label,"Windows Bluetooth battery cache",DateTimeOffset.UtcNow,Availability.Live,
                "Windows cached reading; update time is the query time. This is not separate left/right/case telemetry or battery health. "+string.Join("; ",found.Select(f=>f.Name+": "+f.Percent+"%")))];
        }
        finally{SetupDiDestroyDeviceInfoList(handle);}
    }
    public static List<HardwareDevice> Hardware()
    {
        var handle=SetupDiGetClassDevs(0,null,0,6);
        if(handle==-1)throw new Win32Exception(Marshal.GetLastWin32Error());
        var result=new List<HardwareDevice>();
        try
        {
            var info=new DevInfo {Size=Marshal.SizeOf<DevInfo>()};
            for(uint i=0;SetupDiEnumDeviceInfo(handle,i,ref info);i++)
            {
                var id=new StringBuilder(2048);
                if(!SetupDiGetDeviceInstanceId(handle,ref info,id,id.Capacity,out _))continue;
                var instance=id.ToString();
                var transport=instance.StartsWith("USB\\",StringComparison.OrdinalIgnoreCase)?"USB":instance.StartsWith("BTH",StringComparison.OrdinalIgnoreCase)?"Bluetooth":null;
                if(transport is null)continue;
                var name=Property(handle,ref info,12);
                if(string.IsNullOrWhiteSpace(name))name=Property(handle,ref info,0);
                result.Add(new(instance,name,transport,Property(handle,ref info,1),Property(handle,ref info,11)));
            }
        }
        finally{SetupDiDestroyDeviceInfoList(handle);}
        return result;
    }
    private static string Property(nint handle,ref DevInfo info,uint property)
    {
        var bytes=new byte[8192];
        if(!SetupDiGetDeviceRegistryProperty(handle,ref info,property,out var type,bytes,(uint)bytes.Length,out var required))return "";
        var value=Encoding.Unicode.GetString(bytes,0,(int)Math.Min(required,(uint)bytes.Length));
        return type==7?value.TrimEnd('\0').Replace('\0',';'):value.Split('\0')[0];
    }
    [StructLayout(LayoutKind.Sequential)]private struct DevInfo {public int Size;public Guid ClassGuid;public uint DevInst;public nint Reserved;}
    [StructLayout(LayoutKind.Sequential)]private struct DevicePropertyKey {public Guid Format;public uint Id;}
    [StructLayout(LayoutKind.Sequential)]private struct BtSearch
    {
        public int Size;[MarshalAs(UnmanagedType.Bool)]public bool Authenticated,Remembered,Unknown,Connected,Inquiry;
        public byte Timeout;public nint Radio;
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]private struct BtInfo
    {
        public int Size; public ulong Address; public uint Class;
        [MarshalAs(UnmanagedType.Bool)]public bool Connected,Remembered,Authenticated;
        public SystemTime LastSeen,LastUsed;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=248)]public string Name;
    }
    [StructLayout(LayoutKind.Sequential)]private struct SystemTime {public ushort Year,Month,DayOfWeek,Day,Hour,Minute,Second,Milliseconds;}
    [DllImport("bthprops.cpl",SetLastError=true)]private static extern nint BluetoothFindFirstDevice(ref BtSearch search,ref BtInfo info);
    [DllImport("bthprops.cpl",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]private static extern bool BluetoothFindNextDevice(nint handle,ref BtInfo info);
    [DllImport("bthprops.cpl")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool BluetoothFindDeviceClose(nint handle);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true,EntryPoint="SetupDiGetClassDevsW")]private static extern nint SetupDiGetClassDevs(nint guid,string? enumerator,nint hwnd,uint flags);
    [DllImport("setupapi.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]private static extern bool SetupDiEnumDeviceInfo(nint handle,uint index,ref DevInfo info);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true,EntryPoint="SetupDiGetDeviceInstanceIdW")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool SetupDiGetDeviceInstanceId(nint handle,ref DevInfo info,StringBuilder id,int size,out uint required);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true,EntryPoint="SetupDiGetDeviceRegistryPropertyW")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool SetupDiGetDeviceRegistryProperty(nint handle,ref DevInfo info,uint property,out uint type,byte[] buffer,uint size,out uint required);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true,EntryPoint="SetupDiGetDevicePropertyW")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool SetupDiGetDeviceProperty(nint handle,ref DevInfo info,ref DevicePropertyKey key,out uint type,byte[] buffer,uint size,out uint required,uint flags);
    [DllImport("setupapi.dll")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool SetupDiDestroyDeviceInfoList(nint handle);
}

public static class AudioDiscovery
{
    public static List<AudioEndpoint> Outputs()
    {
        var enumerator=(IMMDeviceEnumerator)new MMDeviceEnumerator();
        IMMDeviceCollection? collection=null;IMMDevice? defaultDevice=null;
        try
        {
            string? defaultId=null;
            if(enumerator.GetDefaultAudioEndpoint(0,0,out defaultDevice)==0){defaultDevice.GetId(out defaultId);}
            Marshal.ThrowExceptionForHR(enumerator.EnumAudioEndpoints(0,1,out collection));
            collection.GetCount(out var count);var outputs=new List<AudioEndpoint>();
            for(uint i=0;i<count;i++)
            {
                collection.Item(i,out var device);IPropertyStore? store=null;
                try
                {
                    device.GetId(out var id);device.OpenPropertyStore(0,out store);
                    var key=new PropertyKey {Format=new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),Id=14};
                    store.GetValue(ref key,out var value);
                    string name;
                    try{name=Marshal.PtrToStringUni(value.Pointer)??"Audio output";}finally{PropVariantClear(ref value);}
                    outputs.Add(new(id,name,id==defaultId,"Windows playback endpoint"));
                }
                finally{if(store is not null)Marshal.ReleaseComObject(store);Marshal.ReleaseComObject(device);}
            }
            return outputs.OrderByDescending(x=>x.IsDefault).ThenBy(x=>x.Name).ToList();
        }
        finally
        {
            if(defaultDevice is not null)Marshal.ReleaseComObject(defaultDevice);
            if(collection is not null)Marshal.ReleaseComObject(collection);Marshal.ReleaseComObject(enumerator);
        }
    }
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]private class MMDeviceEnumerator { }
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]private interface IMMDeviceEnumerator
    {
        [PreserveSig]int EnumAudioEndpoints(int flow,uint state,out IMMDeviceCollection devices);
        [PreserveSig]int GetDefaultAudioEndpoint(int flow,int role,out IMMDevice endpoint);
        [PreserveSig]int GetDevice([MarshalAs(UnmanagedType.LPWStr)]string id,out IMMDevice device);
        [PreserveSig]int RegisterEndpointNotificationCallback(nint callback);
        [PreserveSig]int UnregisterEndpointNotificationCallback(nint callback);
    }
    [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]private interface IMMDeviceCollection
    {[PreserveSig]int GetCount(out uint count);[PreserveSig]int Item(uint index,out IMMDevice device);}
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]private interface IMMDevice
    {
        [PreserveSig]int Activate(ref Guid iid,uint context,nint activation,out nint instance);
        [PreserveSig]int OpenPropertyStore(uint access,out IPropertyStore store);
        [PreserveSig]int GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
        [PreserveSig]int GetState(out uint state);
    }
    [StructLayout(LayoutKind.Sequential)]private struct PropertyKey {public Guid Format;public uint Id;}
    [StructLayout(LayoutKind.Explicit,Size=24)]private struct PropVariant {[FieldOffset(0)]public ushort Type;[FieldOffset(8)]public nint Pointer;}
    [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]private interface IPropertyStore
    {
        [PreserveSig]int GetCount(out uint count);[PreserveSig]int GetAt(uint index,out PropertyKey key);
        [PreserveSig]int GetValue(ref PropertyKey key,out PropVariant value);
        [PreserveSig]int SetValue(ref PropertyKey key,ref PropVariant value);[PreserveSig]int Commit();
    }
    [DllImport("ole32.dll")]private static extern int PropVariantClear(ref PropVariant value);
}
