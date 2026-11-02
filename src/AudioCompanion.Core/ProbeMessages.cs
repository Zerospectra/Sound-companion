using System.ComponentModel;

namespace AudioCompanion.Core;

public static class ProbeMessages
{
    public const string NotStarted = "No device reading has been attempted. Click Read device now to connect to your Neo+. Unknown fields do not mean the device lacks those features.";
    public static string Failure(Exception error)
    {
        if(error is Win32Exception native)
            return native.NativeErrorCode switch
            {
                5 or 10013 => $"Windows denied Bluetooth access ({native.NativeErrorCode}). No diagnostic read completed. Run the app directly from Windows and retry with the phone app disconnected.",
                10060 => "The Bluetooth connection timed out (10060). Keep the earbuds out of the case and disconnect the phone app before retrying.",
                10061 => "The earbuds refused this Bluetooth control connection (10061). The service or protocol still needs verification for your Neo+.",
                _ => $"Bluetooth error {native.NativeErrorCode}: {native.Message}"
            };
        return error is TimeoutException or OperationCanceledException
            ? "The device reading timed out. No current telemetry was obtained; previous readings remain last known. " + error.Message
            : "Device read failed: " + error.Message;
    }
}
