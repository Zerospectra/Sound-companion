using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using System.Windows;
using AudioCompanion.Core;

namespace AudioCompanion.Windows;

public partial class App : System.Windows.Application
{
    public static string DataDirectory=>Environment.GetEnvironmentVariable("AUDIO_COMPANION_DATA")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AudioCompanion");
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException+=(s,args)=>{try{Directory.CreateDirectory(DataDirectory);File.AppendAllText(Path.Combine(DataDirectory,"errors.log"),DateTimeOffset.Now+" "+args.Exception+"\n");}catch(IOException){}System.Windows.MessageBox.Show(args.Exception.Message,"Audio Companion",MessageBoxButton.OK,MessageBoxImage.Warning);args.Handled=true;};
        if(e.Args.Length>0&&e.Args[0]=="--discover")
        {
            var output=e.Args.Length>1?e.Args[1]:Path.Combine(DataDirectory,"discovery.json");
            var errors=new List<string>();List<AudioEndpoint> endpoints=[];List<BluetoothDevice> bluetooth=[];List<HardwareDevice> hardware=[];
            try{endpoints=AudioDiscovery.Outputs();}catch(Exception ex){errors.Add("Audio: "+ex.Message);}
            try{bluetooth=NativeDiscovery.Bluetooth();}catch(Exception ex){errors.Add("Bluetooth: "+ex.Message);}
            try{hardware=NativeDiscovery.Hardware();}catch(Exception ex){errors.Add("PnP: "+ex.Message);}
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
            var windowsBattery=new Dictionary<string,List<DiagnosticReading>>();
            foreach(var device in bluetooth.Where(b=>b.Name.Contains("oraimo",StringComparison.OrdinalIgnoreCase)))
                try{windowsBattery[device.Address]=NativeDiscovery.WindowsBattery(device.Address);}catch(Exception ex){errors.Add("Windows battery: "+ex.Message);}
            File.WriteAllText(output,JsonSerializer.Serialize(new{At=DateTimeOffset.Now,Endpoints=endpoints,Bluetooth=bluetooth,Hardware=hardware,WindowsBattery=windowsBattery,Errors=errors},new JsonSerializerOptions{WriteIndented=true}));Shutdown(errors.Count==0?0:2);return;
        }
        if(e.Args.Length>=3&&e.Args[0]=="--probe")
        {
            var adapter=new OraimoAdapter();
            try{await adapter.ConnectAsync(e.Args[1]);var readings=await adapter.ReadAsync();File.WriteAllText(e.Args[2],JsonSerializer.Serialize(new{Readings=readings,Trace=adapter.LastTrace},new JsonSerializerOptions{WriteIndented=true}));Shutdown();}
            catch(Exception ex){File.WriteAllText(e.Args[2],JsonSerializer.Serialize(new{Error=ex.ToString(),Trace=adapter.LastTrace},new JsonSerializerOptions{WriteIndented=true}));Shutdown(2);}return;
        }
        if(e.Args.Length>=2&&e.Args[0] is "--integrate" or "--restore")
        {
            try
            {
                var path=Path.GetFullPath(e.Args[1]);
                if(!Path.GetFileName(path).Equals("config",StringComparison.OrdinalIgnoreCase)||!File.Exists(Path.Combine(path,"config.txt")))throw new InvalidDataException("Expected Equalizer APO's config directory");
                var backend=new ApoIntegration(path);
                if(e.Args[0]=="--integrate")
                {
                    backend.Integrate();
                    if(e.Args.Length>=3)
                    {
                        var sid=new SecurityIdentifier(e.Args[2]);
                        var directory=new DirectoryInfo(Path.Combine(path,"audio-companion"));
                        var acl=directory.GetAccessControl();acl.AddAccessRule(new FileSystemAccessRule(sid,FileSystemRights.Modify,InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit,PropagationFlags.None,AccessControlType.Allow));directory.SetAccessControl(acl);
                    }
                }
                else await backend.RestoreAsync();
                Shutdown();
            }
            catch(Exception ex){System.Windows.MessageBox.Show(ex.Message,"Backend setup failed",MessageBoxButton.OK,MessageBoxImage.Error);Shutdown(2);}return;
        }
        var window=new MainWindow();MainWindow=window;window.Show();
        if(e.Args.Contains("--tray"))window.Hide();
    }
}
