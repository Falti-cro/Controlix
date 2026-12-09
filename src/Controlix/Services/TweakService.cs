using System.Diagnostics;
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
        File.WriteAllText(temporaryFile, JsonSerializer.Serialize(backups,
            new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporaryFile, _backupFile, true);
    }

    private static RegistryKey GetRoot(string root) => root switch
    {
        "HKCU" => Registry.CurrentUser,
        "HKLM" => Registry.LocalMachine,
        _ => throw new NotSupportedException($"Registry root {root} is not supported.")
    };

    public bool? ReadState(TweakDefinition tweak)
    {
        using var key = GetRoot(tweak.RegistryRoot).OpenSubKey(tweak.RegistryPath, false);
        var value = key?.GetValue(tweak.ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (value is null)
            return tweak.ValueKind == "Binary" ? false : null;

        if (tweak.ValueKind == "Binary")
        {
            if (value is not byte[] current || tweak.EnabledValue is not byte[] enabledBytes)
                return null;
            if (current.SequenceEqual(enabledBytes))
                return true;
            if (tweak.DisabledValue is byte[] disabledBytes && current.SequenceEqual(disabledBytes))
                return false;
            return null;
        }

        var enabled = Convert.ToString(tweak.EnabledValue, System.Globalization.CultureInfo.InvariantCulture);
        var disabled = Convert.ToString(tweak.DisabledValue, System.Globalization.CultureInfo.InvariantCulture);
        var currentValue = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
        if (string.Equals(currentValue, enabled, StringComparison.OrdinalIgnoreCase))
            return true;
        if (string.Equals(currentValue, disabled, StringComparison.OrdinalIgnoreCase))
            return false;
        return null;
    }

    public void SetEnabled(TweakDefinition tweak, bool enabled)
    {
        var backups = LoadBackups();
        var addedBackup = false;

        if (!backups.ContainsKey(tweak.Id))
        {
            using var key = GetRoot(tweak.RegistryRoot).OpenSubKey(tweak.RegistryPath, false);
            var existing = key?.GetValue(tweak.ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            backups[tweak.Id] = existing is null
                ? new TweakSnapshot(false, string.Empty, null)
                : new TweakSnapshot(
                    true,
                    key!.GetValueKind(tweak.ValueName).ToString(),
                    existing is byte[] bytes
                        ? Convert.ToBase64String(bytes)
                        : Convert.ToString(existing, System.Globalization.CultureInfo.InvariantCulture));
            SaveBackups(backups);
            addedBackup = true;
        }

        try
        {
            if (tweak.ValueKind == "Binary")
            {
                if (tweak.RegistryRoot != "HKLM")
                    throw new NotSupportedException("Elevated binary registry tweaks are currently supported only under HKLM.");

                if (enabled)
                {
                    if (tweak.EnabledValue is not byte[] data)
                        throw new InvalidOperationException("The binary registry value is invalid.");
                    RunElevatedReg("add", tweak.RegistryPath, tweak.ValueName, "REG_BINARY",
                        Convert.ToHexString(data));
                }
                else
                {
                    RunElevatedReg("delete", tweak.RegistryPath, tweak.ValueName);
                }
                return;
            }

            using var writeKey = GetRoot(tweak.RegistryRoot).CreateSubKey(tweak.RegistryPath, true)
                ?? throw new InvalidOperationException("Could not open the registry key.");

            var value = enabled ? tweak.EnabledValue : tweak.DisabledValue;
            writeKey.SetValue(tweak.ValueName, value, tweak.ValueKind == "String"
                ? RegistryValueKind.String
                : RegistryValueKind.DWord);
        }
        catch
        {
            if (addedBackup)
            {
                backups.Remove(tweak.Id);
                SaveBackups(backups);
            }
            throw;
        }
    }

    private static void RunElevatedReg(string operation, string keyPath, string valueName,
        string? valueType = null, string? data = null)
    {
        var arguments = new List<string> { operation, $@"HKLM\\{keyPath}", "/v", valueName };
        if (valueType is not null)
        {
            arguments.Add("/t");
            arguments.Add(valueType);
        }
        if (data is not null)
        {
            arguments.Add("/d");
            arguments.Add(data);
        }
        arguments.Add("/f");

        var startInfo = new ProcessStartInfo
        {
            FileName = "reg.exe",
            UseShellExecute = true,
            Verb = "runas"
        };
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Could not start the elevated Registry command.");
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Registry command failed with exit code {process.ExitCode}.");
    }

    public bool HasBackup(string tweakId) => LoadBackups().ContainsKey(tweakId);

    public void Restore(TweakDefinition tweak)
    {
        var backups = LoadBackups();
        if (!backups.TryGetValue(tweak.Id, out var snapshot))
            return;

        if (tweak.ValueKind == "Binary")
        {
            if (tweak.RegistryRoot != "HKLM")
                throw new NotSupportedException("Elevated binary registry tweaks are currently supported only under HKLM.");

            if (!snapshot.Existed)
            {
                RunElevatedReg("delete", tweak.RegistryPath, tweak.ValueName);
            }
            else if (snapshot.ValueKind == RegistryValueKind.Binary.ToString())
            {
                var bytes = Convert.FromBase64String(snapshot.Value ?? string.Empty);
                RunElevatedReg("add", tweak.RegistryPath, tweak.ValueName,
                    "REG_BINARY", Convert.ToHexString(bytes));
            }
            else
            {
                throw new NotSupportedException(
                    $"The original registry type {snapshot.ValueKind} cannot be restored as a binary tweak.");
            }
        }
        else
        {
            using var key = GetRoot(tweak.RegistryRoot).CreateSubKey(tweak.RegistryPath, true)
                ?? throw new InvalidOperationException("Could not open the registry key.");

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
        }

        backups.Remove(tweak.Id);
        SaveBackups(backups);
    }
}
