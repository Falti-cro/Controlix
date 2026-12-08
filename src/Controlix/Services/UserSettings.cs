using System.IO;
using System.Text.Json;

namespace Controlix.Services;

public sealed class UserSettings
{
    public List<string> FavoriteIds { get; set; } =
    [
        "display", "sound", "network", "device-manager", "programs", "services"
    ];

    private static string FilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Controlix", "settings.json");

    public static UserSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new UserSettings();

            return JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(FilePath))
                   ?? new UserSettings();
        }
        catch
        {
            return new UserSettings();
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this,
            new JsonSerializerOptions { WriteIndented = true }));
    }
}
