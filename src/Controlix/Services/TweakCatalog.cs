using Controlix.Models;

namespace Controlix.Services;

public static class TweakCatalog
{
    private const string ExplorerAdvanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    // These initial entries use documented Explorer values or Microsoft-documented
    // per-user personalization values. The Caps Lock remap is a machine-wide HKLM setting.
    public static IReadOnlyList<TweakDefinition> All { get; } =
    [
        new("show-file-extensions", "Show file extensions",
            "Display extensions such as .txt, .pdf and .exe in File Explorer.",
            ExplorerAdvanced, "HideFileExt", 0, 1, "DWord", "Restart File Explorer to refresh existing windows."),
        new("show-hidden-files", "Show hidden files and folders",
            "Show items marked with the Hidden attribute.",
            ExplorerAdvanced, "Hidden", 1, 2, "DWord", "File Explorer refresh may be required."),
        new("show-protected-files", "Show protected operating system files",
            "Also show system-protected files. Use this only when you know what you are changing.",
            ExplorerAdvanced, "ShowSuperHidden", 1, 0, "DWord", "File Explorer refresh may be required."),
        new("explorer-this-pc", "Open File Explorer to This PC",
            "Choose This PC instead of Quick access / Home as the default start location.",
            ExplorerAdvanced, "LaunchTo", 1, 2, "DWord", "Applies to newly opened File Explorer windows."),
        new("explorer-full-path", "Show full path in title bar",
            "Display the full folder path in the File Explorer title bar.",
            ExplorerAdvanced, "FullPath", 1, 0, "DWord", "File Explorer refresh may be required."),
        new("explorer-info-tips", "Show item information tips",
            "Show descriptive pop-up tips for files, folders and desktop items.",
            ExplorerAdvanced, "ShowInfoTip", 1, 0, "DWord", "File Explorer refresh may be required."),
        new("explorer-separate-process", "Launch folder windows in separate processes",
            "Run File Explorer folder windows in a separate process for improved isolation.",
            ExplorerAdvanced, "SeparateProcess", 1, 0, "DWord", "Applies to newly opened windows."),
        new("disable-recent-recommendations", "Disable recent items and recommendations",
            "Stop Windows from tracking recently opened documents for Start recommendations, File Explorer recent items and jump lists.",
            ExplorerAdvanced, "Start_TrackDocs", 0, 1, "DWord", "Sign out and back in if the change is not reflected immediately."),
        new("explorer-color-compression", "Show compressed and encrypted files in color",
            "Use color to distinguish compressed and encrypted NTFS files in File Explorer.",
            ExplorerAdvanced, "ShowCompColor", 1, 0, "DWord", "File Explorer refresh may be required."),
        new("disable-caps-lock", "Disable Caps Lock",
            "Disable the Caps Lock key for this Windows installation. Requires administrator approval and a restart.",
            @"SYSTEM\CurrentControlSet\Control\Keyboard Layout", "Scancode Map",
            new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0x3A, 0, 0, 0, 0, 0 },
            Array.Empty<byte>(), "Binary", "Restart Windows to apply the keyboard remapping.", "HKLM")
    ];
}
