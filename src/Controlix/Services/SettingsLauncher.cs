using System.Diagnostics;
using System.IO;

namespace Controlix.Services;

public static class SettingsLauncher
{
    public static void Launch(string command)
    {
        if (string.IsNullOrWhiteSpace(command))
            throw new ArgumentException("The launch command is empty.", nameof(command));

        // URI destinations are opened through the Windows shell.
        if (command.Contains(':') && !Path.IsPathRooted(command))
        {
            Process.Start(new ProcessStartInfo(command) { UseShellExecute = true });
            return;
        }

        // CPL, MSC and EXE commands are resolved by Windows.
        Process.Start(new ProcessStartInfo(command) { UseShellExecute = true });
    }
}
