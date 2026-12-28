using System.Text.Json;

namespace Pixicon.Desktop.Settings;

public sealed class UserPreferences
{
    public string Theme { get; set; } = "System";
    public string Language { get; set; } = "en-US";

    // Kept for settings written by Pixicon 1.0.x; migrated into IconSizes on startup.
    public int IconSize { get; set; } = 256;
    public List<int>? IconSizes { get; set; }

    // Output sizes split by format. A size in both lists is saved as ICO + PNG.
    public List<int>? IcoSizes { get; set; }
    public List<int>? PngSizes { get; set; }

    // Kept for settings written by Pixicon 1.1.x before the split lists existed.
    public Dictionary<int, string>? SizeFormats { get; set; }

    // Kept for settings written by Pixicon 1.0.x and early 1.1.x.
    public bool ExportIco { get; set; } = true;
    public bool ExportPng { get; set; } = true;
    public bool PreserveAlpha { get; set; } = true;
    public bool TrimTransparentMargins { get; set; }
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
