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
    string SourceCopyPath,
    string IcoPath,
    string PngDirectory,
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
        var sourceDirectory = Path.Combine(options.DestinationRoot, "source");
        var icoDirectory = Path.Combine(options.DestinationRoot, "ico");
        var pngDirectory = Path.Combine(options.DestinationRoot, "png");
        Directory.CreateDirectory(sourceDirectory);
        Directory.CreateDirectory(icoDirectory);
        Directory.CreateDirectory(pngDirectory);

        var usedOutputNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usedSourceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var outcomes = new List<BatchItemOutcome>(sourcePaths.Count);

        for (var index = 0; index < sourcePaths.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sourcePath = sourcePaths[index];
            var baseName = SafeFolderName(Path.GetFileNameWithoutExtension(sourcePath));
            var outputName = UniqueName(baseName, usedOutputNames);
            var sourceName = UniqueFileName(Path.GetFileName(sourcePath), usedSourceNames);

            var sourceCopyPath = Path.Combine(sourceDirectory, sourceName);
            var icoPath = Path.Combine(icoDirectory, outputName + ".ico");
            var pngFilePrefix = outputName + "-";

            try
            {
                var sourceFullPath = Path.GetFullPath(sourcePath);
                var copyFullPath = Path.GetFullPath(sourceCopyPath);
                if (!string.Equals(sourceFullPath, copyFullPath, StringComparison.OrdinalIgnoreCase))
                    File.Copy(sourcePath, sourceCopyPath, overwrite: true);

                var outcome = Task.Run(
                        () => IconExportService.ExportPackageAsync(
                            sourcePath,
                            icoPath,
                            pngDirectory,
                            pngFilePrefix,
                            options.IcoSizes,
                            options.PngSizes,
                            options.PreserveAlpha,
                            writePerSizeIcons: true,
                            cancellationToken),
                        cancellationToken)
                    .GetAwaiter()
                    .GetResult();

                outcomes.Add(new BatchItemOutcome(
                    index,
                    sourcePath,
                    sourceCopyPath,
                    icoPath,
                    pngDirectory,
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
                outcomes.Add(new BatchItemOutcome(
                    index,
                    sourcePath,
                    sourceCopyPath,
                    icoPath,
                    pngDirectory,
                    false,
                    false,
                    0,
                    0,
                    ex.Message));
                progress?.Report(new BatchProgress(index, index + 1, sourcePaths.Count, Path.GetFileName(sourcePath), false, ex.Message));
            }
        }

        WriteReport(options, outcomes);
        return new BatchExportSummary(outcomes);
    }

    private static void WriteReport(BatchExportOptions options, IReadOnlyList<BatchItemOutcome> outcomes)
    {
        try
        {
            var lines = new List<string>
            {
                "Pixicon package",
                $"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                $"ICO sizes: {string.Join(", ", options.IcoSizes)}",
                $"PNG sizes: {string.Join(", ", options.PngSizes)}",
                string.Empty
            };

            foreach (var outcome in outcomes)
            {
                lines.Add(Path.GetFileName(outcome.SourcePath));
                if (!outcome.Success)
                {
                    lines.Add("  failed: " + outcome.Error);
                    lines.Add(string.Empty);
                    continue;
                }

                var outputName = Path.GetFileNameWithoutExtension(outcome.IcoPath);
                if (outcome.IcoWritten)
                {
                    lines.Add($"  ico/{outputName}.ico: {string.Join(", ", options.IcoSizes)}");
                    foreach (var size in options.IcoSizes)
                        lines.Add($"  ico/{outputName}-{size}.ico: {size}");
                }

                foreach (var size in options.PngSizes)
                    lines.Add($"  png/{outputName}-{size}.png");

                lines.Add($"  source/{Path.GetFileName(outcome.SourceCopyPath)}");
                lines.Add(string.Empty);
            }

            File.WriteAllLines(Path.Combine(options.DestinationRoot, "report.txt"), lines);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The report is diagnostic only; a failed write must not fail the export.
        }
    }

    private static string UniqueName(string baseName, HashSet<string> usedNames)
    {
        var name = baseName;
        var suffix = 2;
        while (!usedNames.Add(name))
            name = $"{baseName}-{suffix++}";

        return name;
    }

    private static string UniqueFileName(string fileName, HashSet<string> usedNames)
    {
        var name = fileName;
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var suffix = 2;
        while (!usedNames.Add(name))
            name = $"{stem}-{suffix++}{extension}";

        return name;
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
