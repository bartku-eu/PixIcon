using System.Text.Json;

namespace Pixicon.Desktop.Settings;

public sealed record LanguageOption(string Code, string DisplayName);

public sealed class LocalizationService
{
    private readonly string _languageDirectory = Path.Combine(AppContext.BaseDirectory, "Resources", "Languages");
    private Dictionary<string, string> _strings = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<LanguageOption> _languages = [];

    public static LocalizationService Instance { get; } = new();

    public event EventHandler? LanguageChanged;
    public string CurrentLanguage { get; private set; } = "en-US";
    public IReadOnlyList<LanguageOption> Languages => _languages;

    private LocalizationService() => DiscoverLanguages();

    public string Get(string key, params object?[] arguments)
    {
        if (!_strings.TryGetValue(key, out var value))
            value = key;

        return arguments.Length == 0 ? value : string.Format(System.Globalization.CultureInfo.CurrentCulture, value, arguments);
    }

    public void SetLanguage(string? languageCode)
    {
        var selected = _languages.FirstOrDefault(language => language.Code.Equals(languageCode, StringComparison.OrdinalIgnoreCase))
            ?? _languages.FirstOrDefault(language => language.Code.Equals("en-US", StringComparison.OrdinalIgnoreCase))
            ?? _languages.FirstOrDefault();

        if (selected is null || selected.Code.Equals(CurrentLanguage, StringComparison.OrdinalIgnoreCase) && _strings.Count > 0)
            return;

        try
        {
            var path = Path.Combine(_languageDirectory, selected.Code + ".json");
            _strings = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))
                ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            CurrentLanguage = selected.Code;
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            if (!selected.Code.Equals("en-US", StringComparison.OrdinalIgnoreCase))
                SetLanguage("en-US");
        }
    }

    private void DiscoverLanguages()
    {
        try
        {
            if (!Directory.Exists(_languageDirectory))
                return;

            _languages = Directory.EnumerateFiles(_languageDirectory, "*.json")
                .Select(path =>
                {
                    var code = Path.GetFileNameWithoutExtension(path);
                    var strings = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
                    return strings is not null && strings.TryGetValue("language.name", out var name)
                        ? new LanguageOption(code, name)
                        : null;
                })
                .Where(language => language is not null)
                .Cast<LanguageOption>()
                .OrderBy(language => language.Code, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _languages = [];
        }
    }
}
