using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;
using Pixicon.Desktop;
using Pixicon.Desktop.Services;
using Pixicon.Desktop.ViewModels;
using SkiaSharp;

internal static class Program
{
    private const string OutDir = "/workspace/Projects/Pixicon/docs/screenshots";
    private const string SampleFolder = "/tmp/pixshot/batch";
    private const string SingleSample = "/tmp/pixshot/single.png";

    [STAThread]
    private static void Main()
    {
        Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", "/tmp/pixshot/config");
        Directory.CreateDirectory(OutDir);
        Directory.CreateDirectory(SampleFolder);

        MakeSample(SingleSample, 720, 720, "#6D4FD0", "#9A6BE8", "#FFD24D", ring: true);
        MakeSample(Path.Combine(SampleFolder, "gradient.png"), 800, 800, "#6D4FD0", "#9A6BE8", "#FFD24D", ring: true);
        MakeSample(Path.Combine(SampleFolder, "landscape.png"), 960, 600, "#2F7D6D", "#7CD99A", "#FFD24D", ring: false);
        MakeSample(Path.Combine(SampleFolder, "portrait.png"), 480, 720, "#B94155", "#FF9EAC", "#FFD24D", ring: true);
        MakeSample(Path.Combine(SampleFolder, "yellow.png"), 640, 640, "#DDB733", "#FFD24D", "#6D4FD0", ring: false);

        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();

        CaptureSingle(ThemeVariant.Light, "main-light.png");
        CaptureSingle(ThemeVariant.Dark, "main-dark.png");
        CaptureBatch(ThemeVariant.Light, "batch-light.png");
        CaptureBatch(ThemeVariant.Dark, "batch-dark.png");
        CaptureSettings(ThemeVariant.Light, "settings-light.png");
        CaptureSettings(ThemeVariant.Dark, "settings-dark.png");
        CaptureMin(ThemeVariant.Light, "min-single.png", batch: false);
        CaptureMin(ThemeVariant.Dark, "min-batch.png", batch: true);
        Console.WriteLine("gotowe");
    }

    private static void MakeSample(string path, int width, int height, string from, string to, string accent, bool ring)
    {
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        var canvas = surface.Canvas;
        using (var shader = SKShader.CreateLinearGradient(
                   new SKPoint(0, 0), new SKPoint(width, height),
                   new[] { SKColor.Parse(from), SKColor.Parse(to) },
                   new[] { 0f, 1f }, SKShaderTileMode.Clamp))
        using (var paint = new SKPaint { Shader = shader })
        {
            canvas.DrawRect(0, 0, width, height, paint);
        }

        using (var glow = new SKPaint { Color = new SKColor(255, 255, 255, 34), IsAntialias = true })
        {
            canvas.DrawCircle(width * 0.22f, height * 0.24f, Math.Min(width, height) * 0.24f, glow);
            canvas.DrawCircle(width * 0.82f, height * 0.82f, Math.Min(width, height) * 0.34f, glow);
        }

        if (ring)
        {
            using var ringPaint = new SKPaint
            {
                Color = new SKColor(255, 255, 255, 190),
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = Math.Max(6, Math.Min(width, height) / 42f)
            };
            canvas.DrawCircle(width / 2f, height / 2f, Math.Min(width, height) * 0.3f, ringPaint);
        }

        using (var accentPaint = new SKPaint { Color = SKColor.Parse(accent), IsAntialias = true })
        {
            canvas.DrawRoundRect(
                new SKRect(width * 0.66f, height * 0.12f, width * 0.88f, height * 0.28f),
                Math.Min(width, height) * 0.04f,
                Math.Min(width, height) * 0.04f,
                accentPaint);
        }

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = File.Create(path);
        data.SaveTo(stream);
    }

    private static MainWindow CreateWindow(ThemeVariant variant)
    {
        var window = new MainWindow { RequestedThemeVariant = variant };
        window.Show();
        Pump();
        return window;
    }

    private static void SelectSizes(MainWindowViewModel viewModel, int[] icoSizes, int[] pngSizes)
    {
        foreach (var choice in viewModel.IcoSizeChoices)
            choice.IsSelected = icoSizes.Contains(choice.Value);
        foreach (var choice in viewModel.PngSizeChoices)
            choice.IsSelected = pngSizes.Contains(choice.Value);
        Pump();
    }

    private static void CaptureSingle(ThemeVariant variant, string file)
    {
        var window = CreateWindow(variant);
        var viewModel = (MainWindowViewModel)window.DataContext!;
        SelectSizes(viewModel, new[] { 16, 32, 48, 256 }, new[] { 32, 48, 256, 512, 1024 });

        Wait(viewModel.LoadImageAsync(SingleSample));
        Pump();
        Thread.Sleep(60);
        Pump();

        Save(window, file);
        window.Close();
        Pump();
    }

    private static void CaptureBatch(ThemeVariant variant, string file)
    {
        var window = CreateWindow(variant);
        var viewModel = (MainWindowViewModel)window.DataContext!;
        SelectSizes(viewModel, new[] { 16, 32, 48, 256 }, new[] { 32, 48, 256, 512, 1024 });

        Wait(viewModel.LoadFolderAsync(SampleFolder));
        WaitForThumbnails(viewModel);
        if (viewModel.BatchItems.Count > 1)
            viewModel.SelectedBatchItem = viewModel.BatchItems[1];

        Pump();
        Thread.Sleep(80);
        Pump();

        Save(window, file);
        window.Close();
        Pump();
    }

    private static void CaptureMin(ThemeVariant variant, string file, bool batch)
    {
        var window = new MainWindow { RequestedThemeVariant = variant, Width = 800, Height = 560 };
        window.Show();
        Pump();
        var viewModel = (MainWindowViewModel)window.DataContext!;
        SelectSizes(viewModel, new[] { 16, 32, 48, 256 }, new[] { 32, 48, 256, 512, 1024 });
        if (batch)
        {
            Wait(viewModel.LoadFolderAsync(SampleFolder));
            WaitForThumbnails(viewModel);
        }
        else
        {
            Wait(viewModel.LoadImageAsync(SingleSample));
        }

        Pump();
        Thread.Sleep(60);
        Pump();
        var frame = window.CaptureRenderedFrame();
        frame?.Save(Path.Combine("/tmp/pixshot", file));
        Console.WriteLine($"{file}: {frame?.PixelSize}");
        window.Close();
        Pump();
    }

    private static void CaptureSettings(ThemeVariant variant, string file)
    {
        var main = CreateWindow(variant);
        var settings = new SettingsWindow
        {
            DataContext = main.DataContext,
            RequestedThemeVariant = variant
        };
        settings.Show();
        Pump();
        Thread.Sleep(50);
        Pump();

        Save(settings, file);
        settings.Close();
        main.Close();
        Pump();
    }

    private static void Save(Window window, string file)
    {
        var path = Path.Combine(OutDir, file);
        var frame = window.CaptureRenderedFrame();
        if (frame is null)
        {
            Console.WriteLine("BRAK KLATKI: " + file);
            return;
        }

        frame.Save(path);
        Console.WriteLine($"{file}: {frame.PixelSize.Width}x{frame.PixelSize.Height}");
    }

    private static void Wait(Task task, int timeoutMs = 10000)
    {
        var started = Environment.TickCount64;
        while (!task.IsCompleted && Environment.TickCount64 - started < timeoutMs)
        {
            Pump();
            Thread.Sleep(10);
        }

        Pump();
        if (task.IsFaulted)
            throw task.Exception!;
    }

    private static void WaitForThumbnails(MainWindowViewModel viewModel, int timeoutMs = 10000)
    {
        var started = Environment.TickCount64;
        while (Environment.TickCount64 - started < timeoutMs)
        {
            Pump();
            if (viewModel.BatchItems.Count > 0 && viewModel.BatchItems.All(item => item.Thumbnail is not null))
                return;
            Thread.Sleep(10);
        }
    }

    private static void Pump() => Dispatcher.UIThread.RunJobs();
}
