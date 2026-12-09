using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using Controlix.Models;

namespace Controlix.Services;

public sealed class TweakService
{
    private readonly string _backupFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Controlix", "TweakBackups.json");

    private Dictionary<string, TweakSnapshot> LoadBackups()
    {
        try
        {
            if (!File.Exists(_backupFile))
                return new Dictionary<string, TweakSnapshot>();

            return JsonSerializer.Deserialize<Dictionary<string, TweakSnapshot>>(
                File.ReadAllText(_backupFile)) ?? new Dictionary<string, TweakSnapshot>();
        }
        catch
        {
            return new Dictionary<string, TweakSnapshot>();
        }
    }

    private void SaveBackups(Dictionary<string, TweakSnapshot> backups)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_backupFile)!);
        var temporaryFile = _backupFile + ".tmp";
        File.WriteAllText(temporaryFile, JsonSerializer.Serialize(backups, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporaryFile, _backupFile, true);
    }

    public bool? ReadState(TweakDefinition tweak)
    {
        using var key = Registry.CurrentUser.OpenSubKey(tweak.RegistryPath, false);
        var value = key?.GetValue(tweak.ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (value is null)
            return null;

        var enabled = Convert.ToString(tweak.EnabledValue, System.Globalization.CultureInfo.InvariantCulture);
        var disabled = Convert.ToString(tweak.DisabledValue, System.Globalization.CultureInfo.InvariantCulture);
        var current = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
        if (string.Equals(current, enabled, StringComparison.OrdinalIgnoreCase))
            return true;
        if (string.Equals(current, disabled, StringComparison.OrdinalIgnoreCase))
            return false;
        return null;
    }

    public void SetEnabled(TweakDefinition tweak, bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(tweak.RegistryPath, true)
            ?? throw new InvalidOperationException("Could not open the current-user registry key.");

        var backups = LoadBackups();
        if (!backups.ContainsKey(tweak.Id))
        {
            var existing = key.GetValue(tweak.ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            backups[tweak.Id] = existing is null
                ? new TweakSnapshot(false, string.Empty, null)
                : new TweakSnapshot(
                    true,
                    key.GetValueKind(tweak.ValueName).ToString(),
                    Convert.ToString(existing, System.Globalization.CultureInfo.InvariantCulture));
            SaveBackups(backups);
        }

        var value = enabled ? tweak.EnabledValue : tweak.DisabledValue;
        key.SetValue(tweak.ValueName, value, tweak.ValueKind == "String"
            ? RegistryValueKind.String
            : RegistryValueKind.DWord);
    }

    public bool HasBackup(string tweakId) => LoadBackups().ContainsKey(tweakId);

    public void Restore(TweakDefinition tweak)
    {
        var backups = LoadBackups();
        if (!backups.TryGetValue(tweak.Id, out var snapshot))
            return;

        using var key = Registry.CurrentUser.CreateSubKey(tweak.RegistryPath, true)
            ?? throw new InvalidOperationException("Could not open the current-user registry key.");

        if (!snapshot.Existed)
        {
            key.DeleteValue(tweak.ValueName, false);
        }
        else
        {
            var kind = Enum.Parse<RegistryValueKind>(snapshot.ValueKind);
            object value = kind switch
            {
                RegistryValueKind.DWord => int.Parse(snapshot.Value!, System.Globalization.CultureInfo.InvariantCulture),
                RegistryValueKind.QWord => long.Parse(snapshot.Value!, System.Globalization.CultureInfo.InvariantCulture),
                RegistryValueKind.String or RegistryValueKind.ExpandString => snapshot.Value ?? string.Empty,
                _ => throw new NotSupportedException($"Restoring registry type {kind} is not supported.")
            };
            key.SetValue(tweak.ValueName, value, kind);
        }

        backups.Remove(tweak.Id);
        SaveBackups(backups);
    }
}
