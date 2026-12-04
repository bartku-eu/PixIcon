namespace Pixicon.Desktop.Services;

public sealed record BatchExportOptions(
    string DestinationRoot,
    IReadOnlyList<int> IcoSizes,
    IReadOnlyList<int> PngSizes,
    bool PreserveAlpha);

public sealed record BatchProgress(
    int Index,
    int Completed,
    int Total,
    string FileName,
    bool Success,
    string? Error);

public sealed record BatchItemOutcome(
    int Index,
    string SourcePath,
    string OutputDirectory,
    bool Success,
    bool IcoWritten,
    int PngCount,
    int Overwritten,
    string? Error);

public sealed record BatchExportSummary(IReadOnlyList<BatchItemOutcome> Items)
{
    public int Total => Items.Count;
    public int Succeeded => Items.Count(item => item.Success);
    public int Failed => Total - Succeeded;
    public int Overwritten => Items.Sum(item => item.Overwritten);
}

public static class BatchExportService
{
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    public static IReadOnlyList<string> FindImages(string folder) =>
        Directory.EnumerateFiles(folder)
            .Where(IconExportService.IsSupportedImage)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static BatchExportSummary Export(
        IReadOnlyList<string> sourcePaths,
        BatchExportOptions options,
        IProgress<BatchProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(options.DestinationRoot);

        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var outcomes = new List<BatchItemOutcome>(sourcePaths.Count);

        for (var index = 0; index < sourcePaths.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sourcePath = sourcePaths[index];
            var baseName = SafeFolderName(Path.GetFileNameWithoutExtension(sourcePath));
            var folderName = baseName;
            var suffix = 2;
            while (!usedNames.Add(folderName))
                folderName = $"{baseName}-{suffix++}";

            var outputDirectory = Path.Combine(options.DestinationRoot, folderName);
            try
            {
                var outcome = Task.Run(
                        () => IconExportService.ExportPackageAsync(
                            sourcePath,
                            outputDirectory,
                            options.IcoSizes,
                            options.PngSizes,
                            options.PreserveAlpha,
                            cancellationToken),
                        cancellationToken)
                    .GetAwaiter()
                    .GetResult();

                outcomes.Add(new BatchItemOutcome(
                    index,
                    sourcePath,
                    outputDirectory,
                    true,
                    outcome.IcoWritten,
                    outcome.PngCount,
                    outcome.Overwritten,
                    null));

                progress?.Report(new BatchProgress(index, index + 1, sourcePaths.Count, Path.GetFileName(sourcePath), true, null));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                outcomes.Add(new BatchItemOutcome(index, sourcePath, outputDirectory, false, false, 0, 0, ex.Message));
                progress?.Report(new BatchProgress(index, index + 1, sourcePaths.Count, Path.GetFileName(sourcePath), false, ex.Message));
            }
        }

        return new BatchExportSummary(outcomes);
    }

    private static string SafeFolderName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(character => invalid.Contains(character) ? '-' : character).ToArray())
            .Trim()
            .TrimEnd('.');

        if (cleaned.Length > 80)
            cleaned = cleaned[..80].TrimEnd();

        if (string.IsNullOrWhiteSpace(cleaned))
            cleaned = "icon";

        return ReservedNames.Contains(cleaned) ? "_" + cleaned : cleaned;
    }
}
