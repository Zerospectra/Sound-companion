using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace AudioCompanion.Windows;

internal static class WindowBackdrop
{
    public static bool Apply(Window window)
    {
        if(SystemParameters.HighContrast||Environment.OSVersion.Version.Build<22000)return false;
        try
        {
            var handle=new WindowInteropHelper(window).Handle;
            int dark=1,rounded=2,acrylic=3;
            DwmSetWindowAttribute(handle,20,ref dark,sizeof(int));
            DwmSetWindowAttribute(handle,33,ref rounded,sizeof(int));
            var result=DwmSetWindowAttribute(handle,38,ref acrylic,sizeof(int));
            if(result!=0)return false;
            var margins=new Margins{Left=-1,Right=-1,Top=-1,Bottom=-1};
            if(DwmExtendFrameIntoClientArea(handle,ref margins)!=0)return false;
            if(HwndSource.FromHwnd(handle)?.CompositionTarget is {} target)target.BackgroundColor=Colors.Transparent;
            window.Background=Brushes.Transparent;
            return true;
        }
        catch(Exception error) when(error is DllNotFoundException or EntryPointNotFoundException){return false;}
    }
    [StructLayout(LayoutKind.Sequential)]private struct Margins{public int Left,Right,Top,Bottom;}
    [DllImport("dwmapi.dll")]private static extern int DwmSetWindowAttribute(nint window,int attribute,ref int value,int size);
    [DllImport("dwmapi.dll")]private static extern int DwmExtendFrameIntoClientArea(nint window,ref Margins margins);
}
