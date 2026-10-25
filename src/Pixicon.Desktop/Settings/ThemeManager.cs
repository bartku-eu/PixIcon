using Avalonia;
using Avalonia.Styling;

namespace Pixicon.Desktop.Settings;

public static class ThemeManager
{
    public static void Apply(string? preference)
    {
        if (Application.Current is not { } application)
            return;

        application.RequestedThemeVariant = preference switch
        {
            "Light" => ThemeVariant.Light,
            "Dark" => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }
}
