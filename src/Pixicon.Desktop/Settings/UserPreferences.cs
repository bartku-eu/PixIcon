using System.Text.Json;

namespace Pixicon.Desktop.Settings;

public sealed class UserPreferences
{
    public string Theme { get; set; } = "System";
    public string Language { get; set; } = "en-US";
    public int IconSize { get; set; } = 256;
    public bool PreserveAlpha { get; set; } = true;
}

public static class PreferencesStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Pixicon",
        "settings.json");

    public static UserPreferences Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<UserPreferences>(File.ReadAllText(FilePath)) ?? new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Keep the application usable if preferences are missing or malformed.
        }

        return new UserPreferences();
    }

    public static void Save(UserPreferences preferences)
    {
        try
        {
            var directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(preferences, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Preferences are optional; a failed write must not prevent normal use.
        }
    }
}
