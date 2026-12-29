using System;
using System.IO;

namespace LaunchProbe;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            var marker = Environment.GetEnvironmentVariable("DESKISLE_PROBE_MARKER");
            if (string.IsNullOrWhiteSpace(marker))
            {
                marker = Path.Combine(AppContext.BaseDirectory, "launched.txt");
            }

            var dir = Path.GetDirectoryName(marker);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.AppendAllText(marker,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} probe launched, pid={Environment.ProcessId}, args=[{string.Join(" ", args)}]{Environment.NewLine}");
        }
        catch
        {
            // The probe only proves that a launch happened.
        }

        return 0;
    }
}
