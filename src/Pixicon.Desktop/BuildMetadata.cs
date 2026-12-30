using System.Reflection;

namespace Pixicon.Desktop;

internal static class BuildMetadata
{
    public static string InformationalVersion { get; } =
        typeof(BuildMetadata).Assembly
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .Cast<AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion?.Split('+', 2)[0].Trim()
        ?? "RC Build unknown";

    public static string Phase { get; } = ParsePhase(InformationalVersion);
    public static string BuildId { get; } = ParseBuildId(InformationalVersion);
    public static string Display => $"{Phase} · Build {BuildId}";

    private static string ParsePhase(string informational)
    {
        var parts = informational.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 3 && parts[^2] == "Build"
            ? string.Join(' ', parts[..^2])
            : "unknown";
    }

    private static string ParseBuildId(string informational)
    {
        var parts = informational.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 1 && parts[^1].Length == 9 && parts[^1].All(char.IsDigit)
            ? parts[^1]
            : "unknown";
    }
}
