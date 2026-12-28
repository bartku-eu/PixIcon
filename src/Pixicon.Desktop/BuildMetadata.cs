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

    public static string Display => InformationalVersion.Replace(" Build ", " · Build ");
}
