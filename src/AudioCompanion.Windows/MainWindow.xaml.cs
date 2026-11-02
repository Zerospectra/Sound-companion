using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AudioCompanion.Core;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace AudioCompanion.Windows;

public partial class MainWindow : Window
{
    private readonly ProfileStore store=new(App.DataDirectory);
    private readonly AppSettings settings;
    private readonly OraimoAdapter adapter=new();
    private readonly List<Slider> bands=[];
    private readonly List<TextBlock> bandLabels=[];
    private readonly Forms.NotifyIcon tray;
    private readonly DispatcherTimer applyTimer=new(){Interval=TimeSpan.FromMilliseconds(400)};
    private readonly DispatcherTimer discoveryTimer=new(){Interval=TimeSpan.FromSeconds(15)};
    private List<AudioEndpoint> outputs=[];
    private List<BluetoothDevice> bluetooth=[];
    private List<HardwareDevice> hardware=[];
    private List<HardwareDevice>? usbBaseline;
    private List<DiagnosticReading> readings=DiagnosticCatalog.Unknown();
    private AudioProfile? profile;
    private bool loading=true,refreshing,probing,quitting;
    private readonly CancellationTokenSource lifetime=new();
    private string? lastProbeAddress;
    private static readonly JsonSerializerOptions JsonOptions=new(){WriteIndented=true};
    public MainWindow()
    {
        InitializeComponent();settings=store.Load();
        SourceInitialized+=(_,_)=>WindowBackdrop.Apply(this);
        BuildBands();BuildPresets();Capabilities.ItemsSource=adapter.Capabilities;
        GlobalBypass.IsChecked=settings.GlobalBypass;StartupCheck.IsChecked=settings.StartWithWindows;TrayCheck.IsChecked=settings.MinimizeToTray;
        ApoPath.Text=settings.ApoConfigDirectory??FindApoDirectory();
        LoadDiagnosticsCache();RenderReadings();
        ProbeStatus.Text=ProbeMessages.NotStarted;LoadProbeStatus();
        UpdateNavigation();UpdateHome();
        tray=new Forms.NotifyIcon{Icon=System.Drawing.SystemIcons.Application,Text="Sound Companion",Visible=true};
        var menu=new Forms.ContextMenuStrip();menu.Items.Add("Open Sound Companion",null,(_,_)=>Dispatcher.Invoke(ShowWindow));
        menu.Items.Add("Bypass all PC effects",null,(_,_)=>Dispatcher.Invoke(()=>{GlobalBypass.IsChecked=!settings.GlobalBypass;GlobalBypassChanged(this,new RoutedEventArgs());}));
        menu.Items.Add("Exit",null,(_,_)=>Dispatcher.Invoke(Quit));tray.ContextMenuStrip=menu;tray.DoubleClick+=(_,_)=>Dispatcher.Invoke(ShowWindow);
        applyTimer.Tick+=async(_,_)=>{applyTimer.Stop();await Apply(false);};
        discoveryTimer.Tick+=async(_,_)=>await RefreshDevices(false);
        Loaded+=async(_,_)=>{loading=false;await RefreshDevices(true);InspectBackend();discoveryTimer.Start();if(store.RecoveryMessage!=null)Status(store.RecoveryMessage);};
        Closing+=OnClosing;
        PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Q&&System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control)){e.Handled=true;Quit();}};
        Microsoft.Win32.SystemEvents.PowerModeChanged+=PowerChanged;
    }
    private void ShowWindow(){Show();WindowState=WindowState.Normal;Activate();}
    private void BuildBands()
    {
        foreach(var (frequency,index) in Presets.Frequencies.Select((f,i)=>(f,i)))
        {
            var panel=new StackPanel{HorizontalAlignment=HorizontalAlignment.Stretch};
            var value=new TextBlock{Text="0",HorizontalAlignment=HorizontalAlignment.Center,FontSize=13};
            var slider=new Slider{Orientation=Orientation.Vertical,Minimum=-10,Maximum=10,Value=0,Height=112,HorizontalAlignment=HorizontalAlignment.Center,TickFrequency=1,IsSnapToTickEnabled=true,Tag=index};
            System.Windows.Automation.AutomationProperties.SetName(slider,$"{frequency} Hz gain in dB");
            slider.ValueChanged+=(_,_)=>{value.Text=slider.Value.ToString("+0;-0;0");if(!loading&&profile!=null){profile.Gains[index]=slider.Value;profile.PresetId="custom";Changed();}};
            panel.Children.Add(value);panel.Children.Add(slider);panel.Children.Add(new TextBlock{Text=frequency>=1000?(frequency/1000d).ToString("0.#")+"k":frequency.ToString(),HorizontalAlignment=HorizontalAlignment.Center,Foreground=(System.Windows.Media.Brush)FindResource("Muted"),FontSize=12,Margin=new Thickness(0,6,0,0)});
            BandPanel.Children.Add(panel);bands.Add(slider);bandLabels.Add(value);
        }
    }
    private void BuildPresets()
    {
        PresetPanel.Children.Clear();
        foreach(var preset in Presets.BuiltIn)
        {
            var button=new Button{Content=preset.Name,Tag=preset,MinWidth=94,Padding=new Thickness(14,9,14,9)};
            button.Click+=(_,_)=>SelectPreset(preset);PresetPanel.Children.Add(button);
        }
        CustomPresetPicker.ItemsSource=null;CustomPresetPicker.ItemsSource=settings.CustomPresets;
    }
    private void SelectPreset(Preset preset)
    {if(profile==null)return;profile.Gains=preset.Gains.ToArray();profile.PresetId=preset.Id;LoadProfile();Changed();}
    private void Navigate(object sender,RoutedEventArgs e){if(sender is Button b){Pages.SelectedIndex=int.Parse((string)b.Tag);UpdateNavigation();}}
    private void PageChanged(object sender,SelectionChangedEventArgs e){if(e.Source!=Pages||PageTitle is null)return;UpdateNavigation();if(Pages.SelectedIndex==3&&!loading)InspectBackend();}
    private void UpdateNavigation()
    {
        if(PageTitle is null)return;
        PageTitle.Text=Pages.SelectedIndex switch{0=>"Equalizer",1=>"Device controls",2=>"Diagnostics",3=>"System",_=>BluetoothPicker.SelectedItem is BluetoothDevice bt?bt.Name:"Sound Companion"};
        BackButton.Visibility=Pages.SelectedIndex==4?Visibility.Collapsed:Visibility.Visible;
        foreach(var index in new[]{0,1,2,3,4})
        {
            if(FindName("Nav"+index) is not Button button)continue;
            button.Background=new System.Windows.Media.SolidColorBrush(Pages.SelectedIndex==index?System.Windows.Media.Color.FromArgb(65,124,58,237):System.Windows.Media.Colors.Transparent);
            if(button.Content is TextBlock icon)icon.Foreground=(System.Windows.Media.Brush)FindResource(Pages.SelectedIndex==index?"Accent":"Muted");
        }
    }
    private void UpdateHome()
    {
        if(HomeLeftBattery is null)return;
        var left=readings.FirstOrDefault(r=>r.Key=="leftBattery");var right=readings.FirstOrDefault(r=>r.Key=="rightBattery");var caseReading=readings.FirstOrDefault(r=>r.Key=="caseBattery");
        HomeLeftBattery.Text=left?.Value??"—";HomeRightBattery.Text=right?.Value??"—";
        string State(DiagnosticReading? reading)=>reading?.Value is null?"Awaiting reading":(reading.Availability==Availability.Stale?"Last known":"Device reading")+(reading.Verified?"":" · unverified");
        HomeLeftState.Text=State(left);HomeRightState.Text=State(right);
        HomeCaseBattery.Text=caseReading?.Value is {} value&&value!="0%"?"Case  "+value:"Case  —";
        var windows=readings.FirstOrDefault(r=>r.Key=="windowsBattery");
        HomeBatteryNote.Text=windows?.Value is {} battery?"Windows battery  "+battery+" · cached":left?.UpdatedAt is {} at?"Last device read "+at.ToLocalTime().ToString("HH:mm"):"Read your device to update its battery levels.";
        HomeConnection.Text=BluetoothPicker.SelectedItem is BluetoothDevice bt?bt.Name+(bt.Connected==true?" · Connected":" · Paired") :"Select your output and headphones in System settings.";
        UpdateNavigation();
    }
    private async void RefreshClicked(object sender,RoutedEventArgs e)=>await RefreshDevices(true);
    private async Task RefreshDevices(bool announce)
    {
        if(refreshing)return;refreshing=true;
        try
        {
            var results=await Task.Run(()=>
            {
                var errors=new List<string>();List<AudioEndpoint> audio=[];List<BluetoothDevice> bt=[];List<HardwareDevice> hw=[];
                try{audio=AudioDiscovery.Outputs();}catch(Exception ex){errors.Add("Audio discovery: "+ex.Message);}
                try{bt=NativeDiscovery.Bluetooth();}catch(Exception ex){errors.Add("Bluetooth discovery: "+ex.Message);}
                try{hw=NativeDiscovery.Hardware();}catch(Exception ex){errors.Add("USB discovery: "+ex.Message);}
                return(audio,bt,hw,errors);
            });
            var selectedOutput=(OutputPicker.SelectedItem as AudioEndpoint)?.Id;
            var selectedBt=(BluetoothPicker.SelectedItem as BluetoothDevice)?.Address??settings.SelectedBluetoothAddress;
            var audioChanged=!outputs.Select(x=>(x.Id,x.IsDefault)).SequenceEqual(results.audio.Select(x=>(x.Id,x.IsDefault)));
            outputs=results.audio;bluetooth=results.bt;hardware=results.hw;
            var wasLoading=loading;loading=true;
            if(audioChanged||OutputPicker.Items.Count==0)
            {
                OutputPicker.ItemsSource=outputs;
                OutputPicker.SelectedItem=outputs.FirstOrDefault(x=>x.Id==selectedOutput)??outputs.FirstOrDefault(x=>settings.Profiles.Any(p=>p.Id==settings.SelectedProfileId&&p.EndpointId==x.Id))??outputs.FirstOrDefault();
            }
            BluetoothPicker.ItemsSource=bluetooth;
            BluetoothPicker.SelectedItem=bluetooth.FirstOrDefault(b=>b.Address==selectedBt)??bluetooth.FirstOrDefault(b=>b.Name.Contains("Neo+",StringComparison.OrdinalIgnoreCase))??bluetooth.FirstOrDefault(b=>b.Name.Contains("oraimo",StringComparison.OrdinalIgnoreCase));
            settings.SelectedBluetoothAddress=(BluetoothPicker.SelectedItem as BluetoothDevice)?.Address;
            loading=wasLoading;
            if(audioChanged||profile==null)PopulateProfiles();
            var current=BluetoothPicker.SelectedItem as BluetoothDevice;
            ConnectionStatus.Text=current==null?"No paired Oraimo device selected.":current.Name+" · "+current.Address+" · "+(current.Connected switch{true=>"Bluetooth connected",false=>"Bluetooth disconnected · cached readings may be stale",null=>"Paired device found through Windows PnP · connection state not reported"});
            if(current?.Connected!=true) {readings=readings.Select(r=>r.MarkStale()).ToList();RenderReadings();}
            if(current is not null)await ReadWindowsBattery(current.Address);
            UpdateHome();
            var snapshot=new{At=DateTimeOffset.Now,Outputs=outputs,Bluetooth=bluetooth,Hardware=hardware,Errors=results.errors};
            ProfileStore.AtomicWrite(Path.Combine(App.DataDirectory,"discovery.json"),JsonSerializer.Serialize(snapshot,JsonOptions));
            if(announce)Status(results.errors.Count>0?string.Join(" · ",results.errors):$"Found {outputs.Count} playback outputs and {bluetooth.Count} paired Bluetooth devices.");
        }
        catch(Exception ex){Status("Device refresh: "+ex.Message);}
        finally{refreshing=false;}
    }
    private void OutputChanged(object sender,SelectionChangedEventArgs e){if(!loading)PopulateProfiles();}
    private void PopulateProfiles()
    {
        if(OutputPicker.SelectedItem is not AudioEndpoint output){profile=null;ProfilePicker.ItemsSource=null;return;}
        var available=settings.Profiles.Where(p=>p.EndpointId==output.Id).ToList();
        if(available.Count==0){var created=new AudioProfile{EndpointId=output.Id,Name=output.Name};settings.Profiles.Add(created);available.Add(created);}
        loading=true;ProfilePicker.ItemsSource=available;
        ProfilePicker.SelectedItem=available.FirstOrDefault(p=>p.Id==settings.SelectedProfileId)??available.FirstOrDefault(p=>p.Active)??available[0];loading=false;
        ActivateProfile();
    }
    private void ProfileChanged(object sender,SelectionChangedEventArgs e){if(!loading)ActivateProfile();}
    private void ActivateProfile()
    {
        if(ProfilePicker.SelectedItem is not AudioProfile selected)return;
        foreach(var p in settings.Profiles.Where(p=>p.EndpointId==selected.EndpointId))p.Active=p.Id==selected.Id;
        profile=selected;settings.SelectedProfileId=selected.Id;LoadProfile();Save();
        if(!loading)applyTimer.Start();
    }
    private void LoadProfile()
    {
        if(profile==null)return;var previous=loading;loading=true;
        for(var i=0;i<7;i++){bands[i].Value=profile.Gains[i];bandLabels[i].Text=profile.Gains[i].ToString("+0;-0;0");}
        SpatialEnabled.IsChecked=profile.SpatialEnabled;SpatialIntensity.Value=profile.SpatialIntensity;SpatialLabel.Text="Intensity · "+profile.SpatialIntensity.ToString("0")+"%";
        foreach(Button b in PresetPanel.Children)b.BorderBrush=(System.Windows.Media.Brush)FindResource(((Preset)b.Tag).Id==profile.PresetId?"Accent":"Line");
        loading=previous;UpdateCurve();
    }
    private void Changed(){if(profile==null||loading)return;UpdateCurve();Save();applyTimer.Stop();applyTimer.Start();}
    private void UpdateCurve()
    {
        if(profile==null)return;Curve.Gains=profile.Gains.ToArray();Curve.InvalidateVisual();HeadroomText.Text="Headroom  "+DspConfiguration.Headroom(profile).ToString("0.0")+" dB";
        ProfileStatus.Text="Changes are saved locally. When linked, PC effects update automatically. Onboard EQ is unchanged.";
        foreach(Button b in PresetPanel.Children)b.BorderBrush=(System.Windows.Media.Brush)FindResource(((Preset)b.Tag).Id==profile.PresetId?"Accent":"Line");
    }
    private void SoundChanged(object sender,RoutedEventArgs e){if(loading||profile==null)return;profile.SpatialEnabled=SpatialEnabled.IsChecked==true;Changed();}
    private void IntensityChanged(object sender,RoutedPropertyChangedEventArgs<double> e){if(SpatialLabel==null)return;SpatialLabel.Text="Intensity · "+e.NewValue.ToString("0")+"%";if(loading||profile==null)return;profile.SpatialIntensity=e.NewValue;Changed();}
    private async void GlobalBypassChanged(object sender,RoutedEventArgs e){if(loading)return;settings.GlobalBypass=GlobalBypass.IsChecked==true;Save();await Apply(false);}
    private void ResetFlat(object sender,RoutedEventArgs e)=>SelectPreset(Presets.BuiltIn[0]);
    private void Save(){try{store.Save(settings);}catch(Exception ex){Status("Could not save settings: "+ex.Message);}}
    private async void ApplyClicked(object sender,RoutedEventArgs e)=>await Apply(true);
    private async Task Apply(bool announce)
    {
        try
        {
            var backend=Backend();var status=backend.Inspect();
            if(!status.Integrated){if(announce){Pages.SelectedIndex=3;Status("Set up Equalizer APO first. Your profile is saved.");}return;}
            await backend.ApplyAsync(settings,lifetime.Token);
            InspectBackend();if(announce)Status(settings.GlobalBypass?"All Audio Companion PC effects are bypassed.":"PC processing configuration updated. Toggle bypass while listening to confirm the effect.");
        }
        catch(Exception ex){Status("Audio backend: "+ex.Message);}
    }
    private string? AskName(string title,string current)
    {
        var dialog=new Window{Title=title,Owner=this,Width=420,Height=190,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new StackPanel{Margin=new Thickness(20)};var text=new TextBox{Text=current,MaxLength=80};panel.Children.Add(text);
        var ok=new Button{Content="Save",IsDefault=true,HorizontalAlignment=HorizontalAlignment.Right};ok.Click+=(_,_)=>{if(!string.IsNullOrWhiteSpace(text.Text))dialog.DialogResult=true;};panel.Children.Add(ok);dialog.Content=panel;
        dialog.Loaded+=(_,_)=>{text.Focus();text.SelectAll();};return dialog.ShowDialog()==true?text.Text.Trim():null;
    }
    private void SavePreset(object sender,RoutedEventArgs e){if(profile==null)return;var name=AskName("Save custom preset","My preset");if(name==null)return;var preset=new Preset(Guid.NewGuid().ToString("N"),name,profile.Gains.ToArray());settings.CustomPresets.Add(preset);BuildPresets();CustomPresetPicker.SelectedItem=preset;Save();}
    private void CustomPresetChanged(object sender,SelectionChangedEventArgs e){if(!loading&&CustomPresetPicker.SelectedItem is Preset preset)SelectPreset(preset);}
    private void RenamePreset(object sender,RoutedEventArgs e){if(CustomPresetPicker.SelectedItem is not Preset preset)return;var name=AskName("Rename preset",preset.Name);if(name==null)return;var next=preset with{Name=name};settings.CustomPresets[settings.CustomPresets.IndexOf(preset)]=next;BuildPresets();CustomPresetPicker.SelectedItem=next;Save();}
    private void DeletePreset(object sender,RoutedEventArgs e){if(CustomPresetPicker.SelectedItem is not Preset preset)return;settings.CustomPresets.Remove(preset);foreach(var p in settings.Profiles.Where(p=>p.PresetId==preset.Id))p.PresetId="custom";BuildPresets();Save();}
    private void NewProfile(object sender,RoutedEventArgs e){if(OutputPicker.SelectedItem is not AudioEndpoint output)return;var name=AskName("New headphone profile","My wired headphones");if(name==null)return;foreach(var p in settings.Profiles.Where(p=>p.EndpointId==output.Id))p.Active=false;var created=new AudioProfile{EndpointId=output.Id,Name=name};settings.Profiles.Add(created);settings.SelectedProfileId=created.Id;PopulateProfiles();}
    private void RenameProfile(object sender,RoutedEventArgs e){if(profile==null)return;var name=AskName("Rename headphone profile",profile.Name);if(name==null)return;profile.Name=name;PopulateProfiles();Save();}
    private void DeleteProfile(object sender,RoutedEventArgs e){if(profile==null)return;settings.Profiles.Remove(profile);profile=null;PopulateProfiles();Save();applyTimer.Start();}
    private void BluetoothChanged(object sender,SelectionChangedEventArgs e)
    {
        if(loading)return;
        settings.SelectedBluetoothAddress=(BluetoothPicker.SelectedItem as BluetoothDevice)?.Address;
        if(lastProbeAddress!=settings.SelectedBluetoothAddress){readings=DiagnosticCatalog.Unknown();RenderReadings();}
        Save();
    }
    private async void ProbeClicked(object sender,RoutedEventArgs e)
    {
        if(probing)return;if(BluetoothPicker.SelectedItem is not BluetoothDevice bt){Status("Select the paired Neo+ on the Device page first.");Pages.SelectedIndex=1;return;}
        if(!bt.Name.Contains("SpaceBuds Neo+",StringComparison.OrdinalIgnoreCase)){Status("This hardware probe is for the SpaceBuds Neo+ only. PC EQ works independently for other outputs.");return;}
        probing=true;ProbeButton.IsEnabled=false;DiagnosticReadButton.IsEnabled=false;ProbeStatus.Text="Connecting to your Neo+ and reading diagnostics… No device settings are changed.";
        try
        {
            await adapter.ConnectAsync(bt.Address,lifetime.Token);var incoming=await adapter.ReadAsync(lifetime.Token);
            settings.SelectedBluetoothAddress=bt.Address;Save();
            if(lastProbeAddress!=bt.Address)readings=DiagnosticCatalog.Unknown();
            readings=DiagnosticCatalog.Merge(readings,incoming);lastProbeAddress=bt.Address;RenderReadings();SaveDiagnosticsCache();
            ProbeStatus.Text="RCSP reads succeeded. Battery mapping and additional controls still require comparison with the official app.";Status("Device responded to read-only RCSP commands.");
        }
        catch(Exception ex){readings=readings.Select(r=>r.MarkStale()).ToList();RenderReadings();ProbeStatus.Text=ProbeMessages.Failure(ex);Status(ProbeStatus.Text);}
        finally
        {
            await adapter.DisconnectAsync();probing=false;ProbeButton.IsEnabled=true;DiagnosticReadButton.IsEnabled=true;
            await ReadWindowsBattery(bt.Address);
            try{ProfileStore.AtomicWrite(Path.Combine(App.DataDirectory,"last-probe.json"),JsonSerializer.Serialize(new{At=DateTimeOffset.Now,Address=bt.Address,Status=ProbeStatus.Text,Trace=adapter.LastTrace},JsonOptions));}
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){Status("Reading finished, but the log could not be saved: "+ex.Message);}
        }
    }
    private async Task ReadWindowsBattery(string address)
    {
        try
        {
            var windows=await Task.Run(()=>NativeDiscovery.WindowsBattery(address));
            foreach(var incoming in windows){readings.RemoveAll(r=>r.Key==incoming.Key);readings.Insert(0,incoming);}
            WindowsBatteryStatus.Text=windows.Count>0?"Windows exposes a cached battery reading below. Separate earbud/case readings still need the device protocol.":"Windows has no cached battery value for this device. Click Read device now to try its Bluetooth control service.";
            RenderReadings();
        }
        catch(Exception ex){WindowsBatteryStatus.Text="Windows battery query: "+ex.Message;}
    }
    private void LoadProbeStatus()
    {
        var path=Path.Combine(App.DataDirectory,"last-probe.json");if(!File.Exists(path))return;
        try{using var doc=JsonDocument.Parse(File.ReadAllText(path));if(doc.RootElement.TryGetProperty("Status",out var value)&&value.GetString() is {} text)ProbeStatus.Text="Previous attempt: "+text;}
        catch(Exception ex) when(ex is IOException or JsonException){Status("Previous probe log could not be read: "+ex.Message);}
    }
    private void RenderReadings(){DiagnosticCards.ItemsSource=readings.Where(r=>!r.Key.StartsWith("attribute")&&r.Key!="targetInfo").OrderBy(r=>r.Key=="windowsBattery"?0:1).ToList();UpdateHome();}
    private void LoadDiagnosticsCache()
    {
        var path=Path.Combine(App.DataDirectory,"telemetry.json");if(!File.Exists(path))return;
        try{var cache=JsonSerializer.Deserialize<TelemetryCache>(File.ReadAllText(path));if(cache is not null&&cache.Readings is not null&&cache.Address==settings.SelectedBluetoothAddress){lastProbeAddress=cache.Address;readings=cache.Readings.Where(r=>r is not null).Select(r=>r.MarkStale()).ToList();}}
        catch(Exception ex) when(ex is JsonException or IOException){Status("Cached telemetry could not be loaded: "+ex.Message);}
    }
    private void SaveDiagnosticsCache()=>ProfileStore.AtomicWrite(Path.Combine(App.DataDirectory,"telemetry.json"),JsonSerializer.Serialize(new TelemetryCache(lastProbeAddress,readings),JsonOptions));
    private sealed record TelemetryCache(string? Address,List<DiagnosticReading> Readings);
    private async void UsbBaseline(object sender,RoutedEventArgs e)
    {
        try{usbBaseline=await Task.Run(()=>NativeDiscovery.Hardware().Where(d=>d.Transport=="USB").ToList());UsbStatus.Text=$"Baseline saved: {usbBaseline.Count} USB devices. Connect the case, then compare.";UsbDetails.Text="";}catch(Exception ex){UsbStatus.Text=ex.Message;}
    }
    private async void UsbCompare(object sender,RoutedEventArgs e)
    {
        if(usbBaseline==null){UsbStatus.Text="Unplug the case and save a baseline first.";return;}
        try
        {
            var current=await Task.Run(()=>NativeDiscovery.Hardware().Where(d=>d.Transport=="USB").ToList());var added=current.Where(d=>usbBaseline.All(b=>b.InstanceId!=d.InstanceId)).ToList();var removed=usbBaseline.Where(b=>current.All(d=>d.InstanceId!=b.InstanceId)).ToList();
            UsbStatus.Text=added.Count==0?"No new USB data interface detected. USB diagnostics are unavailable from this comparison; available Bluetooth readings remain usable.":$"{added.Count} new USB device(s) detected. Identity and telemetry protocol require verification.";
            UsbDetails.Text=string.Join("\n\n",added.Select(d=>"ADDED · "+d.Name+"\n"+d.InstanceId+"\n"+d.HardwareIds).Concat(removed.Select(d=>"REMOVED · "+d.Name+"\n"+d.InstanceId)));
            ProfileStore.AtomicWrite(Path.Combine(App.DataDirectory,"usb-comparison.json"),JsonSerializer.Serialize(new{At=DateTimeOffset.Now,Added=added,Removed=removed,Message=UsbStatus.Text},JsonOptions));
        }catch(Exception ex){UsbStatus.Text="USB comparison failed: "+ex.Message;}
    }
    private async void ImportCapture(object sender,RoutedEventArgs e)
    {
        var picker=new OpenFileDialog{Title="Import a short Bluetooth capture",Filter="Bluetooth captures|*.log;*.btsnoop;*.bin;*.pcap;*.pcapng|All files|*.*"};if(picker.ShowDialog(this)!=true)return;
        try
        {
            var report=await Task.Run(()=>{using var input=File.OpenRead(picker.FileName);return BluetoothCapture.Inspect(input);});
            var summary=new{report.Format,report.Records,report.Notes,Frames=report.Frames.Select(f=>new{f.Milliseconds,f.Received,f.Handle,f.Channel,Flag=f.Frame.Flag.ToString("X2"),Opcode=f.Frame.Opcode.ToString("X2"),f.Frame.Status,f.Frame.Sequence,Payload=Convert.ToHexString(f.Frame.Payload)}).ToList()};
            ProfileStore.AtomicWrite(Path.Combine(App.DataDirectory,"capture-candidates.json"),JsonSerializer.Serialize(summary,JsonOptions));
            CaptureSummary.Text=$"{report.Format}: {report.Records} records, {report.Frames.Count} candidate RCSP frames. Saved decoded candidates locally. "+string.Join(" ",report.Notes);Status("Capture inspected locally. No settings commands were enabled automatically.");
        }catch(Exception ex){CaptureSummary.Text="Capture import: "+ex.Message;}
    }
    private void ExportDiagnostics(object sender,RoutedEventArgs e)
    {
        var dialog=new SaveFileDialog{Title="Export local diagnostics",FileName="AudioCompanion-diagnostics.json",Filter="JSON|*.json"};if(dialog.ShowDialog(this)!=true)return;
        File.WriteAllText(dialog.FileName,JsonSerializer.Serialize(new{At=DateTimeOffset.Now,Device=BluetoothPicker.SelectedItem,Readings=readings,Capabilities=adapter.Capabilities,UsbStatus=UsbStatus.Text,ProbeStatus=ProbeStatus.Text,Trace=adapter.LastTrace},JsonOptions));Status("Diagnostics exported to "+dialog.FileName);
    }
    private ApoIntegration Backend()=>new(string.IsNullOrWhiteSpace(ApoPath.Text)?FindApoDirectory():ApoPath.Text.Trim());
    private static string FindApoDirectory()
    {
        using var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\EqualizerAPO");
        return key?.GetValue("ConfigPath") as string??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"EqualizerAPO","config");
    }
    private void InspectBackend()
    {
        try{var state=Backend().Inspect();SidebarBackend.Text=state.Integrated?"Linked · verify by listening":state.Installed?"Found · link required":"Backend not connected";BackendDetails.Text=state.Message;}
        catch(Exception ex){SidebarBackend.Text="Backend needs attention";BackendDetails.Text=ex.Message;}
    }
    private void BrowseApo(object sender,RoutedEventArgs e){var picker=new OpenFolderDialog{Title="Select Equalizer APO's config folder"};if(picker.ShowDialog(this)==true)ApoPath.Text=picker.FolderName;InspectBackend();}
    private async void ConnectBackend(object sender,RoutedEventArgs e)
    {
        try
        {
            var backend=Backend();if(!backend.Inspect().Installed){Status("Install Equalizer APO or select its config folder first.");return;}
            var sid=WindowsIdentity.GetCurrent().User?.Value??throw new InvalidOperationException("Windows account SID unavailable");
            var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=true,Verb="runas"};start.ArgumentList.Add("--integrate");start.ArgumentList.Add(backend.ConfigDirectory);start.ArgumentList.Add(sid);
            using var helper=Process.Start(start);if(helper==null)return;await helper.WaitForExitAsync();if(helper.ExitCode!=0){Status("Backend setup did not complete.");return;}
            settings.ApoConfigDirectory=backend.ConfigDirectory;Save();InspectBackend();await Apply(true);
        }catch(Exception ex){Status("Backend setup: "+ex.Message);}
    }
    private async void RestoreBackend(object sender,RoutedEventArgs e)
    {
        try
        {
            var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=true,Verb="runas"};start.ArgumentList.Add("--restore");start.ArgumentList.Add(Backend().ConfigDirectory);
            using var helper=Process.Start(start);if(helper==null)return;await helper.WaitForExitAsync();InspectBackend();Status(helper.ExitCode==0?"Audio Companion's include was removed. Existing and later user configuration was retained.":"Restoration did not complete.");
        }catch(Exception ex){Status("Restore: "+ex.Message);}
    }
    private void DownloadApo(object sender,RoutedEventArgs e)=>Launch("https://sourceforge.net/projects/equalizerapo/");
    private void OpenConfigurator(object sender,RoutedEventArgs e)
    {
        var root=Directory.GetParent(Backend().ConfigDirectory)?.FullName??"";
        var selector=new[]{"DeviceSelector.exe","Configurator.exe"}.Select(n=>Path.Combine(root,n)).FirstOrDefault(File.Exists);
        if(selector==null){Status("Install Equalizer APO first; Device Selector was not found.");return;}Launch(selector);
    }
    private void OpenSoundSettings(object sender,RoutedEventArgs e)=>Launch("ms-settings:sound");
    private void StartupChanged(object sender,RoutedEventArgs e)
    {
        if(loading)return;
        try{using var key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");if(StartupCheck.IsChecked==true)key.SetValue("AudioCompanion","\""+Environment.ProcessPath+"\" --tray");else key.DeleteValue("AudioCompanion",false);settings.StartWithWindows=StartupCheck.IsChecked==true;Save();}
        catch(Exception ex){StartupCheck.IsChecked=settings.StartWithWindows;Status("Startup setting: "+ex.Message);}
    }
    private void TrayChanged(object sender,RoutedEventArgs e){if(loading)return;settings.MinimizeToTray=TrayCheck.IsChecked==true;Save();}
    private void OpenData(object sender,RoutedEventArgs e){Directory.CreateDirectory(App.DataDirectory);Launch(App.DataDirectory);}
    private void OpenSetupGuide(object sender,RoutedEventArgs e)=>OpenGuide("SETUP.md");
    private void OpenCaptureGuide(object sender,RoutedEventArgs e)=>OpenGuide("CAPTURE-GUIDE.md");
    private void OpenGuide(string name){var path=Path.Combine(AppContext.BaseDirectory,name);if(File.Exists(path))Launch(path);else Status("See "+name+" in the delivered package.");}
    private void Launch(string target){try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}catch(Exception ex){Status("Could not open: "+ex.Message);}}
    private void PowerChanged(object sender,Microsoft.Win32.PowerModeChangedEventArgs e)
    {Dispatcher.BeginInvoke(async()=>{if(e.Mode==Microsoft.Win32.PowerModes.Resume)await RefreshDevices(false);else if(e.Mode==Microsoft.Win32.PowerModes.Suspend){readings=readings.Select(r=>r.MarkStale()).ToList();RenderReadings();}});}
    private void Status(string message)=>StatusText.Text=message;
    private void ExitClicked(object sender,RoutedEventArgs e)=>Quit();
    private void Quit(){quitting=true;Close();}
    private void OnClosing(object? sender,CancelEventArgs e)
    {
        if(!quitting&&settings.MinimizeToTray){e.Cancel=true;Hide();return;}
        lifetime.Cancel();applyTimer.Stop();discoveryTimer.Stop();tray.Dispose();Microsoft.Win32.SystemEvents.PowerModeChanged-=PowerChanged;Save();
    }
}
