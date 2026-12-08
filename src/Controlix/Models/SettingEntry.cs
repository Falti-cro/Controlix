namespace Controlix.Models;

public sealed record SettingEntry(
    string Id,
    string Name,
    string Category,
    string Description,
    string Command,
    string Kind,
    string? MinimumWindowsVersion = null);
