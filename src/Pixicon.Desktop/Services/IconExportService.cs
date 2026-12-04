using System.Buffers.Binary;
using SkiaSharp;

namespace Pixicon.Desktop.Services;

public sealed record IconExportOutcome(bool IcoWritten, int PngCount, int Overwritten, IReadOnlyList<int> IcoSizes);

public enum SingleSaveMode
{
    IcoFile,
    PngFile,
    Package
}

public static class IconExportService
{
    public const int MaxIcoSize = 256;

    /// <summary>
    /// Decides how a single image should be saved: one ICO file, one PNG file, or a package
    /// folder when both formats (or several PNG sizes) are requested.
    /// </summary>
    public static SingleSaveMode GetSingleSaveMode(int icoCount, int pngCount) =>
        icoCount > 0 && pngCount == 0 ? SingleSaveMode.IcoFile
        : icoCount == 0 && pngCount == 1 ? SingleSaveMode.PngFile
        : SingleSaveMode.Package;

    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp", ".bmp", ".gif", ".tif", ".tiff"
    };

    public static bool IsSupportedImage(string path) =>
        SupportedExtensions.Contains(Path.GetExtension(path));

    public static SKBitmap Decode(string sourcePath) =>
        SKBitmap.Decode(sourcePath) ?? throw new InvalidDataException("Plik nie zawiera obsługiwanego obrazu.");

    public static SKBitmap Render(SKBitmap source, int size, bool preserveAlpha)
    {
        var bitmap = new SKBitmap(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(preserveAlpha ? SKColors.Transparent : SKColors.White);
            var scale = Math.Min((double)size / source.Width, (double)size / source.Height);
            var width = (float)Math.Max(1, Math.Round(source.Width * scale));
            var height = (float)Math.Max(1, Math.Round(source.Height * scale));
            var destination = new SKRect((size - width) / 2, (size - height) / 2, (size + width) / 2, (size + height) / 2);

            // Mitchell keeps small sizes clean when a large source is scaled down a lot.
            var sampling = scale < 0.5
                ? new SKSamplingOptions(SKCubicResampler.Mitchell)
                : new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);

            using var sourceImage = SKImage.FromBitmap(source);
            canvas.DrawImage(sourceImage, destination, sampling);
            canvas.Flush();
        }

        return bitmap;
    }

    /// <summary>
    /// Writes a complete icon package for one source image. Every requested size is rendered once;
    /// the ICO contains all sizes up to 256 px and the PNG files cover every size.
    /// </summary>
    public static async Task<IconExportOutcome> ExportPackageAsync(
        string sourcePath,
        string icoPath,
        string pngDirectory,
        string pngFilePrefix,
        IReadOnlyList<int> icoSizes,
        IReadOnlyList<int> pngSizes,
        bool preserveAlpha,
        bool writePerSizeIcons = false,
        CancellationToken cancellationToken = default)
    {
        var requestedIco = icoSizes
            .Where(size => size > 0 && size <= MaxIcoSize)
            .Distinct()
            .OrderBy(size => size)
            .ToArray();
        var requestedPng = pngSizes
            .Where(size => size > 0)
            .Distinct()
            .OrderBy(size => size)
            .ToArray();
        var renderSizes = requestedIco.Union(requestedPng).OrderBy(size => size).ToArray();

        using var source = Decode(sourcePath);
        var rendered = new List<(int Size, SKBitmap Bitmap)>(renderSizes.Length);
        try
        {
            foreach (var size in renderSizes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                rendered.Add((size, Render(source, size, preserveAlpha)));
            }

            if (requestedIco.Length > 0)
            {
                var icoDirectory = Path.GetDirectoryName(icoPath);
                if (!string.IsNullOrEmpty(icoDirectory))
                    Directory.CreateDirectory(icoDirectory);
            }

            if (requestedPng.Length > 0)
                Directory.CreateDirectory(pngDirectory);

            var overwritten = 0;
            if (requestedIco.Length > 0 && File.Exists(icoPath))
                overwritten++;
            if (writePerSizeIcons)
            {
                var icoDirectory = Path.GetDirectoryName(icoPath) ?? string.Empty;
                var icoBaseName = Path.GetFileNameWithoutExtension(icoPath);
                foreach (var size in requestedIco)
                {
                    if (File.Exists(Path.Combine(icoDirectory, $"{icoBaseName}-{size}.ico")))
                        overwritten++;
                }
            }

            foreach (var size in requestedPng)
            {
                if (File.Exists(Path.Combine(pngDirectory, $"{pngFilePrefix}{size}.png")))
                    overwritten++;
            }

            var pngCount = 0;
            foreach (var size in requestedPng)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var bitmap = rendered.First(item => item.Size == size).Bitmap;
                await WritePngAsync(bitmap, Path.Combine(pngDirectory, $"{pngFilePrefix}{size}.png"), cancellationToken).ConfigureAwait(false);
                pngCount++;
            }

            var icoWritten = false;
            if (requestedIco.Length > 0)
            {
                var icoBitmaps = requestedIco
                    .Select(size => rendered.First(item => item.Size == size).Bitmap)
                    .ToArray();

                if (icoBitmaps.Length > 0)
                {
                    await WriteIcoAsync(icoBitmaps, icoPath, cancellationToken).ConfigureAwait(false);
                    icoWritten = true;
                }

                if (writePerSizeIcons)
                {
                    var icoDirectory = Path.GetDirectoryName(icoPath) ?? string.Empty;
                    var icoBaseName = Path.GetFileNameWithoutExtension(icoPath);
                    foreach (var size in requestedIco)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var bitmap = rendered.First(item => item.Size == size).Bitmap;
                        await WriteIcoAsync(
                                new[] { bitmap },
                                Path.Combine(icoDirectory, $"{icoBaseName}-{size}.ico"),
                                cancellationToken)
                            .ConfigureAwait(false);
                    }
                }
            }

            return new IconExportOutcome(icoWritten, pngCount, overwritten, requestedIco);
        }
        finally
        {
            foreach (var (_, bitmap) in rendered)
                bitmap.Dispose();
        }
    }

    /// <summary>
    /// Saves a single multi-entry ICO file. Sizes above 256 px are skipped because the ICO
    /// directory entry cannot represent them. Returns the sizes that were written.
    /// </summary>
    public static async Task<IReadOnlyList<int>> SaveIcoAsync(
        string sourcePath,
        string destinationPath,
        IReadOnlyList<int> sizes,
        bool preserveAlpha,
        CancellationToken cancellationToken = default)
    {
        var icoSizes = sizes
            .Where(size => size > 0 && size <= MaxIcoSize)
            .Distinct()
            .OrderBy(size => size)
            .ToArray();

        if (icoSizes.Length == 0)
            throw new InvalidOperationException("ICO supports sizes up to 256 px only.");

        using var source = Decode(sourcePath);
        var rendered = new List<SKBitmap>(icoSizes.Length);
        try
        {
            foreach (var size in icoSizes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                rendered.Add(Render(source, size, preserveAlpha));
            }

            await WriteIcoAsync(rendered, destinationPath, cancellationToken).ConfigureAwait(false);
            return icoSizes;
        }
        finally
        {
            foreach (var bitmap in rendered)
                bitmap.Dispose();
        }
    }

    public static async Task SavePngAsync(
        string sourcePath,
        string destinationPath,
        int size,
        bool preserveAlpha,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var source = Decode(sourcePath);
        using var bitmap = Render(source, size, preserveAlpha);
        await WritePngAsync(bitmap, destinationPath, cancellationToken).ConfigureAwait(false);
    }

    private static async Task WritePngAsync(SKBitmap image, string destinationPath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var encoded = SKImage.FromBitmap(image).Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException("Nie udało się zakodować obrazu PNG.");

        await using var output = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await encoded.AsStream().CopyToAsync(output, cancellationToken).ConfigureAwait(false);
    }

    private static async Task WriteIcoAsync(IReadOnlyList<SKBitmap> images, string destinationPath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (images.Count == 0)
            throw new InvalidOperationException("Brak rozmiarów do zapisania w pliku ICO.");

        var payloads = new List<byte[]>(images.Count);
        foreach (var image in images)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Windows only reliably reads PNG-compressed ICO entries at 256 px. Use the
            // classic 32-bit BMP payload for every size so all entries show up on Windows.
            payloads.Add(EncodeBmpPayload(image));
        }

        var directory = new byte[6 + images.Count * 16];
        BinaryPrimitives.WriteUInt16LittleEndian(directory.AsSpan(0, 2), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(directory.AsSpan(2, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(directory.AsSpan(4, 2), checked((ushort)images.Count));

        uint offset = checked((uint)directory.Length);
        for (var index = 0; index < images.Count; index++)
        {
            var image = images[index];
            var entry = 6 + index * 16;
            directory[entry] = image.Width >= 256 ? (byte)0 : (byte)image.Width;
            directory[entry + 1] = image.Height >= 256 ? (byte)0 : (byte)image.Height;
            directory[entry + 2] = 0;
            directory[entry + 3] = 0;
            BinaryPrimitives.WriteUInt16LittleEndian(directory.AsSpan(entry + 4, 2), 1);
            BinaryPrimitives.WriteUInt16LittleEndian(directory.AsSpan(entry + 6, 2), 32);
            BinaryPrimitives.WriteUInt32LittleEndian(directory.AsSpan(entry + 8, 4), checked((uint)payloads[index].Length));
            BinaryPrimitives.WriteUInt32LittleEndian(directory.AsSpan(entry + 12, 4), offset);
            offset += checked((uint)payloads[index].Length);
        }

        await using var output = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await output.WriteAsync(directory, cancellationToken).ConfigureAwait(false);
        foreach (var payload in payloads)
            await output.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Encodes an ICO image as a 32-bit BMP payload (BITMAPINFOHEADER + BGRA pixels + AND mask).
    /// This is the format Windows expects for icon sizes below 256 px.
    /// </summary>
    private static byte[] EncodeBmpPayload(SKBitmap image)
    {
        var width = image.Width;
        var height = image.Height;
        var xorStride = width * 4;
        var xorSize = xorStride * height;
        var andStride = ((width + 31) / 32) * 4;
        var andSize = andStride * height;
        var payload = new byte[40 + xorSize + andSize];

        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(0, 4), 40);
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(4, 4), width);
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(8, 4), height * 2);
        BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(12, 2), 1);
        BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(14, 2), 32);
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(16, 4), 0);
        BinaryPrimitives.WriteInt32LittleEndian(payload.AsSpan(20, 4), xorSize);

        var xorOffset = 40;
        var andOffset = xorOffset + xorSize;
        for (var y = 0; y < height; y++)
        {
            var sourceY = height - 1 - y;
            var rowOffset = xorOffset + y * xorStride;
            var andRowOffset = andOffset + y * andStride;

            for (var x = 0; x < width; x++)
            {
                var color = image.GetPixel(x, sourceY);
                var pixelOffset = rowOffset + x * 4;
                payload[pixelOffset] = color.Blue;
                payload[pixelOffset + 1] = color.Green;
                payload[pixelOffset + 2] = color.Red;
                payload[pixelOffset + 3] = color.Alpha;

                if (color.Alpha == 0)
                    payload[andRowOffset + (x >> 3)] |= (byte)(0x80 >> (x & 7));
            }
        }

        return payload;
    }
}
