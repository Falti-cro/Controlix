using System.Diagnostics;
using System.IO;

namespace Controlix.Services;

public static class SettingsLauncher
{
    public static void Launch(string command)
    {
        if (string.IsNullOrWhiteSpace(command))
            throw new ArgumentException("The launch command is empty.", nameof(command));

        command = command.Trim();

        // URI and shell namespace targets must be handed intact to the Windows shell.
        if (command.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase) ||
            command.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) ||
            command.StartsWith("windowsdefender:", StringComparison.OrdinalIgnoreCase))
        {
            Process.Start(new ProcessStartInfo(command) { UseShellExecute = true });
            return;
        }

        // Catalog command targets can include arguments (for example "perfmon /rel"
        // or "control.exe /name Microsoft.NetworkAndSharingCenter"). Split the
        // executable from its arguments rather than passing the entire string as a path.
        var separator = command.IndexOfAny([' ', '\t']);
        var fileName = separator < 0 ? command : command[..separator];
        var arguments = separator < 0 ? string.Empty : command[(separator + 1)..].Trim();

        // ShellExecute resolves EXE, CPL, MSC, Control Panel verbs and registered
        // URI handlers. Do not elevate implicitly; Windows handles UAC normally.
        var startInfo = new ProcessStartInfo(fileName)
        {
            Arguments = arguments,
            UseShellExecute = true
        };
        Process.Start(startInfo);
    }
}
