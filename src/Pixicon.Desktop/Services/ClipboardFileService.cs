namespace Pixicon.Desktop.Services;

public static class ClipboardFileService
{
    public const string FilePrefix = "pasted-";

    public static string CreateTempPath(DateTime timestamp)
    {
        var directory = Path.Combine(Path.GetTempPath(), "Pixicon", "clipboard");
        Directory.CreateDirectory(directory);
        var stem = $"{FilePrefix}{timestamp:yyyyMMdd-HHmmss}";
        var path = Path.Combine(directory, stem + ".png");
        var suffix = 1;
        while (File.Exists(path))
            path = Path.Combine(directory, $"{stem}-{suffix++}.png");
        return path;
    }
}
