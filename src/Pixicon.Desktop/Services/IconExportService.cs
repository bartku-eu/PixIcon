using System.Buffers.Binary;
using SkiaSharp;

namespace Pixicon.Desktop.Services;

public static class IconExportService
{
    public static async Task SaveAsync(string sourcePath, string destinationPath, int size, bool preserveAlpha, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var source = SKBitmap.Decode(sourcePath) ?? throw new InvalidDataException("Plik nie zawiera obsługiwanego obrazu.");
        using var canvasBitmap = new SKBitmap(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(canvasBitmap))
        {
            canvas.Clear(preserveAlpha ? SKColors.Transparent : SKColors.White);
            var scale = Math.Min((double)size / source.Width, (double)size / source.Height);
            var width = (float)Math.Max(1, Math.Round(source.Width * scale));
            var height = (float)Math.Max(1, Math.Round(source.Height * scale));
            var destination = new SKRect((size - width) / 2, (size - height) / 2, (size + width) / 2, (size + height) / 2);
            var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
            using var sourceImage = SKImage.FromBitmap(source);
            canvas.DrawImage(sourceImage, destination, sampling);
            canvas.Flush();
        }

        if (Path.GetExtension(destinationPath).Equals(".ico", StringComparison.OrdinalIgnoreCase))
        {
            if (size > 256) throw new InvalidOperationException("Format ICO obsługuje rozmiary do 256 × 256 px. Dla większego obrazu wybierz PNG.");
            await WriteIcoAsync(canvasBitmap, destinationPath, cancellationToken);
        }
        else
        {
            using var encoded = SKImage.FromBitmap(canvasBitmap).Encode(SKEncodedImageFormat.Png, 100)
                ?? throw new InvalidOperationException("Nie udało się zakodować obrazu PNG.");
            await using var output = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
            await encoded.AsStream().CopyToAsync(output, cancellationToken);
        }
    }

    private static async Task WriteIcoAsync(SKBitmap image, string destinationPath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var png = SKImage.FromBitmap(image).Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException("Nie udało się zakodować obrazu PNG.");
        var pngData = png.ToArray();
        await using var output = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
        var header = new byte[22];
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(0, 2), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(2, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(4, 2), 1);
        header[6] = image.Width == 256 ? (byte)0 : (byte)image.Width;
        header[7] = image.Height == 256 ? (byte)0 : (byte)image.Height;
        header[8] = 0;
        header[9] = 0;
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(10, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(12, 2), 32);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(14, 4), checked((uint)pngData.Length));
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(18, 4), 22);
        await output.WriteAsync(header, cancellationToken);
        await output.WriteAsync(pngData, cancellationToken);
    }
}
