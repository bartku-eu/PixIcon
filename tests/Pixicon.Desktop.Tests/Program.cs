using System.Buffers.Binary;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Pixicon.Desktop;
using Pixicon.Desktop.Services;
using Pixicon.Desktop.Settings;
using Pixicon.Desktop.ViewModels;
using SkiaSharp;

var root = "/tmp/pixvm/work";
if (Directory.Exists(root)) Directory.Delete(root, true);
Directory.CreateDirectory(root + "/src");
Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", "/tmp/pixvm/config");
var prefsPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Pixicon", "settings.json");
if (File.Exists(prefsPath)) File.Delete(prefsPath);

void Make(string path, int w, int h)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    using var bmp = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
    using (var c = new SKCanvas(bmp))
    {
        c.Clear(SKColors.Transparent);
        using var p = new SKPaint { Color = new SKColor(109, 79, 208, 255), IsAntialias = true };
        c.DrawCircle(w / 2f, h / 2f, Math.Min(w, h) / 2.5f, p);
    }
    using var img = SKImage.FromBitmap(bmp);
    using var data = img.Encode(SKEncodedImageFormat.Png, 100);
    using var fs = File.Create(path);
    data.SaveTo(fs);
}

Make(root + "/src/alpha.png", 600, 400);
Make(root + "/src/beta.png", 300, 500);
File.WriteAllText(root + "/src/broken.png", "not an image");

AppBuilder.Configure<App>()
    .UseSkia()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .SetupWithoutStarting();

var failures = 0;
void Check(string name, bool ok, string? detail = null)
{
    Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (detail is null ? "" : " :: " + detail));
    if (!ok) failures++;
}

void Pump() => Dispatcher.UIThread.RunJobs();

void Wait(Task task, int timeout = 15000)
{
    var start = Environment.TickCount64;
    while (!task.IsCompleted && Environment.TickCount64 - start < timeout)
    {
        Pump();
        Thread.Sleep(5);
    }
    Pump();
    if (task.IsFaulted) throw task.Exception!;
}

string[] Pngs(string dir) => Directory.Exists(dir)
    ? Directory.GetFiles(dir, "*.png")
        .Select(Path.GetFileName)
        .OrderBy(name => int.Parse(Path.GetFileNameWithoutExtension(name!)!))
        .ToArray()!
    : [];

string[] PngsFor(string dir, string prefix) => Directory.Exists(dir)
    ? Directory.GetFiles(dir, prefix + "-*.png")
        .Select(Path.GetFileName)
        .OrderBy(name => int.Parse(Path.GetFileNameWithoutExtension(name!)!.Split('-').Last()))
        .ToArray()!
    : [];

int[] IcoEntrySizes(string path)
{
    var bytes = File.ReadAllBytes(path);
    var count = BitConverter.ToUInt16(bytes, 4);
    var sizes = new int[count];
    for (var i = 0; i < count; i++)
    {
        var at = 6 + i * 16;
        sizes[i] = bytes[at] == 0 ? 256 : bytes[at];
    }
    return sizes;
}

IcoEntry[] ReadIco(string path)
{
    var bytes = File.ReadAllBytes(path);
    var count = BitConverter.ToUInt16(bytes, 4);
    var entries = new IcoEntry[count];
    for (var i = 0; i < count; i++)
    {
        var at = 6 + i * 16;
        var width = bytes[at] == 0 ? 256 : bytes[at];
        var height = bytes[at + 1] == 0 ? 256 : bytes[at + 1];
        var length = (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at + 8, 4));
        var offset = (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at + 12, 4));
        var payload = bytes.AsSpan(offset, length);
        var isPng = length >= 8 && payload[0] == 0x89 && payload[1] == 0x50 && payload[2] == 0x4E && payload[3] == 0x47;
        var headerWidth = 0;
        var headerHeight = 0;
        var headerBitCount = 0;
        var sizeImage = 0;
        if (!isPng && length >= 40)
        {
            headerWidth = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(4, 4));
            headerHeight = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(8, 4));
            headerBitCount = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(14, 2));
            sizeImage = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(20, 4));
        }
        entries[i] = new IcoEntry(width, height, isPng, length, offset, headerWidth, headerHeight, headerBitCount, sizeImage);
    }
    return entries;
}

void CheckIcoPng(string path, int[] expectedSizes, string label)
{
    var entries = ReadIco(path);
    Check(label + " entry count", entries.Length == expectedSizes.Length,
        string.Join(",", entries.Select(entry => entry.Width)));
    var bytes = File.ReadAllBytes(path);
    foreach (var size in expectedSizes)
    {
        var entry = entries.FirstOrDefault(item => item.Width == size);
        Check(label + " " + size + " is PNG", entry is { IsPng: true },
            entry is null ? "missing" : $"png={entry.IsPng}");
        if (entry is null) continue;

        using var decoded = SKBitmap.Decode(bytes.AsSpan(entry.Offset, entry.Length).ToArray());
        Check(label + " " + size + " decodes",
            decoded is not null && decoded.Width == size && decoded.Height == size,
            decoded is null ? "null" : $"{decoded.Width}x{decoded.Height}");
        if (decoded is null) continue;

        Check(label + " " + size + " alpha corner", decoded.GetPixel(0, 0).Alpha == 0,
            decoded.GetPixel(0, 0).Alpha.ToString());
        Check(label + " " + size + " alpha center", decoded.GetPixel(size / 2, size / 2).Alpha == 255,
            decoded.GetPixel(size / 2, size / 2).Alpha.ToString());
    }
}

ToggleButton? FindChip(Window window, IconSizeChoice choice) =>
    window.GetVisualDescendants().OfType<ToggleButton>()
        .FirstOrDefault(toggle => ReferenceEquals(toggle.DataContext, choice));

void Click(Window window, Control control)
{
    var point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window);
    if (point is null) throw new InvalidOperationException("Control is not attached to the window.");
    window.MouseDown(point.Value, MouseButton.Left);
    window.MouseUp(point.Value, MouseButton.Left);
    Pump();
}

var vm = new MainWindowViewModel();

// Fresh preferences start with 256 px in both groups.
Check("fresh ICO default", string.Join(",", vm.SelectedIcoSizes) == "256", string.Join(",", vm.SelectedIcoSizes));
Check("fresh PNG default", string.Join(",", vm.SelectedPngSizes) == "256", string.Join(",", vm.SelectedPngSizes));

// Select-all works independently for each group.
vm.SelectAllIcoSizes();
Check("all ICO sizes", string.Join(",", vm.SelectedIcoSizes) == "16,24,32,48,64,128,256", string.Join(",", vm.SelectedIcoSizes));
Check("ICO group has no 512/1024", vm.IcoSizeChoices.All(choice => choice.Value <= 256));
vm.SelectAllPngSizes();
Check("all PNG sizes", string.Join(",", vm.SelectedPngSizes) == "16,24,32,48,64,128,256,512,1024", string.Join(",", vm.SelectedPngSizes));

// Mixed output: 16 ICO only, 32 PNG only, 48/256 both, 512/1024 PNG only.
foreach (var choice in vm.IcoSizeChoices)
    choice.IsSelected = choice.Value is 16 or 48 or 256;
foreach (var choice in vm.PngSizeChoices)
    choice.IsSelected = choice.Value is 32 or 48 or 256 or 512 or 1024;

Check("mixed ICO sizes", string.Join(",", vm.SelectedIcoSizes) == "16,48,256", string.Join(",", vm.SelectedIcoSizes));
Check("mixed PNG sizes", string.Join(",", vm.SelectedPngSizes) == "32,48,256,512,1024", string.Join(",", vm.SelectedPngSizes));
Check("union sizes", string.Join(",", vm.SelectedSizes) == "16,32,48,256,512,1024", string.Join(",", vm.SelectedSizes));

var persisted = PreferencesStore.Load();
Check("persist ICO", string.Join(",", persisted.IcoSizes ?? []) == "16,48,256", string.Join(",", persisted.IcoSizes ?? []));
Check("persist PNG", string.Join(",", persisted.PngSizes ?? []) == "32,48,256,512,1024", string.Join(",", persisted.PngSizes ?? []));

// Click the real UI chips and verify the model changes through the binding.
var window = new MainWindow();
window.Show();
Pump();
var uiVm = (MainWindowViewModel)window.DataContext!;
var ico16Choice = uiVm.IcoSizeChoices.First(choice => choice.Value == 16);
var png16Choice = uiVm.PngSizeChoices.First(choice => choice.Value == 16);
var ico16Toggle = FindChip(window, ico16Choice);
var png16Toggle = FindChip(window, png16Choice);
Check("ICO 16 chip found", ico16Toggle is not null);
Check("PNG 16 chip found", png16Toggle is not null);
if (ico16Toggle is not null) Click(window, ico16Toggle);
Check("UI click removes 16 from ICO", !ico16Choice.IsSelected);
if (png16Toggle is not null) Click(window, png16Toggle);
Check("UI click adds 16 to PNG", png16Choice.IsSelected);
window.Close();
Pump();

// Mixed batch export uses source/ico/png subfolders.
Wait(vm.LoadFolderAsync(root + "/src"));
var mixed = root + "/mixed";
Wait(vm.ExportBatchAsync(mixed));
Check("2 of 3 exported", vm.StatusMessage.Contains("2 of 3"), vm.StatusMessage);
Check("source folder", Directory.Exists(mixed + "/source"));
Check("source copies alpha/beta/broken",
    File.Exists(mixed + "/source/alpha.png") &&
    File.Exists(mixed + "/source/beta.png") &&
    File.Exists(mixed + "/source/broken.png"));
Check("ico folder files", File.Exists(mixed + "/ico/alpha.ico") && File.Exists(mixed + "/ico/beta.ico"));
Check("no ico for broken image", !File.Exists(mixed + "/ico/broken.ico"));
Check("mixed png alpha", string.Join(",", PngsFor(mixed + "/png", "alpha")) == "alpha-32.png,alpha-48.png,alpha-256.png,alpha-512.png,alpha-1024.png",
    string.Join(",", PngsFor(mixed + "/png", "alpha")));
Check("mixed png beta", string.Join(",", PngsFor(mixed + "/png", "beta")) == "beta-32.png,beta-48.png,beta-256.png,beta-512.png,beta-1024.png",
    string.Join(",", PngsFor(mixed + "/png", "beta")));
Check("mixed ico alpha entries", string.Join(",", IcoEntrySizes(mixed + "/ico/alpha.ico")) == "256,48,16",
    string.Join(",", IcoEntrySizes(mixed + "/ico/alpha.ico")));
Check("mixed ico has no 32/512", !IcoEntrySizes(mixed + "/ico/alpha.ico").Contains(32)
    && !IcoEntrySizes(mixed + "/ico/alpha.ico").Contains(512));
Check("mixed per-size ico files",
    File.Exists(mixed + "/ico/alpha-16.ico") &&
    File.Exists(mixed + "/ico/alpha-48.ico") &&
    File.Exists(mixed + "/ico/alpha-256.ico") &&
    !File.Exists(mixed + "/ico/alpha-32.ico"));
Check("mixed per-size ico contents",
    string.Join(",", IcoEntrySizes(mixed + "/ico/alpha-16.ico")) == "16" &&
    string.Join(",", IcoEntrySizes(mixed + "/ico/alpha-48.ico")) == "48" &&
    string.Join(",", IcoEntrySizes(mixed + "/ico/alpha-256.ico")) == "256");
Check("mixed has no old per-image folder", !Directory.Exists(mixed + "/alpha"));

// The key regression: all seven ICO sizes must be inside one ICO, as BMP payloads.
var allIco = root + "/all-ico";
var allIcoSummary = BatchExportService.Export(
    new[] { root + "/src/alpha.png" },
    new BatchExportOptions(allIco, new[] { 16, 24, 32, 48, 64, 128, 256 }, [], true));
var allIcoOutcome = allIcoSummary.Items.Single();
Check("all-ico success", allIcoOutcome.Success, allIcoOutcome.Error);
Check("all-ico source copy", File.Exists(allIco + "/source/alpha.png"));
Check("all-ico file name", File.Exists(allIco + "/ico/alpha.ico"));
CheckIcoPng(allIco + "/ico/alpha.ico", new[] { 16, 24, 32, 48, 64, 128, 256 }, "all-ico");
Check("all-ico per-size files", new[] { 16, 24, 32, 48, 64, 128, 256 }
    .All(size => File.Exists($"{allIco}/ico/alpha-{size}.ico")));
Check("report exists", File.Exists(allIco + "/report.txt"));
var report = File.Exists(allIco + "/report.txt") ? File.ReadAllText(allIco + "/report.txt") : "";
Check("report lists multi-size entries", report.Contains("ico/alpha.ico: 16, 24, 32, 48, 64, 128, 256"),
    report.Split('\n').FirstOrDefault(line => line.Contains("ico/alpha.ico")) ?? "missing");
CheckIcoPng(allIco + "/ico/alpha-16.ico", new[] { 16 }, "per-size-16");
CheckIcoPng(allIco + "/ico/alpha-256.ico", new[] { 256 }, "per-size-256");
Check("all-ico no png files", Directory.GetFiles(allIco + "/png", "*.png", SearchOption.AllDirectories).Length == 0);
// ICO-only export.
var icoOnly = root + "/ico-only";
Wait(vm.LoadFolderAsync(root + "/src"));
foreach (var choice in vm.IcoSizeChoices)
    choice.IsSelected = choice.Value is 16 or 32;
foreach (var choice in vm.PngSizeChoices)
    choice.IsSelected = false;
Wait(vm.ExportBatchAsync(icoOnly));
Check("ico-only entries", string.Join(",", IcoEntrySizes(icoOnly + "/ico/alpha.ico")) == "32,16",
    string.Join(",", IcoEntrySizes(icoOnly + "/ico/alpha.ico")));
Check("ico-only has no png", Directory.GetFiles(icoOnly + "/png", "*.png", SearchOption.AllDirectories).Length == 0);
Check("ico-only source", File.Exists(icoOnly + "/source/alpha.png"));

// PNG-only export.
var pngOnly = root + "/png-only";
Wait(vm.LoadFolderAsync(root + "/src"));
foreach (var choice in vm.IcoSizeChoices)
    choice.IsSelected = false;
foreach (var choice in vm.PngSizeChoices)
    choice.IsSelected = choice.Value is 32 or 512;
Wait(vm.ExportBatchAsync(pngOnly));
Check("png-only png set", string.Join(",", PngsFor(pngOnly + "/png", "alpha")) == "alpha-32.png,alpha-512.png",
    string.Join(",", PngsFor(pngOnly + "/png", "alpha")));
Check("png-only has no ico", Directory.GetFiles(pngOnly + "/ico", "*.ico", SearchOption.AllDirectories).Length == 0);
Check("png-only source", File.Exists(pngOnly + "/source/alpha.png"));

// Colliding base names get unique ICO/PNG names, while source files keep extensions.
Make(root + "/dup/a/logo.png", 200, 200);
Make(root + "/dup/b/logo.png", 240, 240);
Make(root + "/dup/c/logo.jpg", 260, 260);
var dup = root + "/dup-out";
var dupSummary = BatchExportService.Export(
    new[] { root + "/dup/a/logo.png", root + "/dup/b/logo.png", root + "/dup/c/logo.jpg" },
    new BatchExportOptions(dup, new[] { 16 }, new[] { 32 }, true));
Check("collision all success", dupSummary.Succeeded == 3, dupSummary.Succeeded.ToString());
Check("source keeps extensions",
    File.Exists(dup + "/source/logo.png") &&
    File.Exists(dup + "/source/logo-2.png") &&
    File.Exists(dup + "/source/logo.jpg"));
Check("ico names unique",
    File.Exists(dup + "/ico/logo.ico") &&
    File.Exists(dup + "/ico/logo-2.ico") &&
    File.Exists(dup + "/ico/logo-3.ico"));
Check("png names unique",
    File.Exists(dup + "/png/logo-32.png") &&
    File.Exists(dup + "/png/logo-2-32.png") &&
    File.Exists(dup + "/png/logo-3-32.png") &&
    !Directory.Exists(dup + "/png/logo"));
Check("per-size ico names unique",
    File.Exists(dup + "/ico/logo-16.ico") &&
    File.Exists(dup + "/ico/logo-2-16.ico") &&
    File.Exists(dup + "/ico/logo-3-16.ico"));

// Single-image package follows the same layout.
Check("single ICO only", IconExportService.GetSingleSaveMode(2, 0) == SingleSaveMode.IcoFile);
Check("single PNG one", IconExportService.GetSingleSaveMode(0, 1) == SingleSaveMode.PngFile);
Check("single PNG many", IconExportService.GetSingleSaveMode(0, 3) == SingleSaveMode.Package);
Check("single mixed", IconExportService.GetSingleSaveMode(2, 3) == SingleSaveMode.Package);

var singlePackage = root + "/single-package";
var singleSummary = BatchExportService.Export(
    new[] { root + "/src/alpha.png" },
    new BatchExportOptions(singlePackage, new[] { 16, 256 }, new[] { 32, 512 }, true));
var singleOutcome = singleSummary.Items.Single();
Check("single package success", singleOutcome.Success, singleOutcome.Error);
Check("single package source", File.Exists(singlePackage + "/source/alpha.png"));
Check("single package ico", File.Exists(singlePackage + "/ico/alpha.ico"));
Check("single package pngs", string.Join(",", PngsFor(singlePackage + "/png", "alpha")) == "alpha-32.png,alpha-512.png",
    string.Join(",", PngsFor(singlePackage + "/png", "alpha")));

// Direct ICO helper also writes BMP entries for every size.
var singleIco = root + "/single.ico";
IReadOnlyList<int> written = [];
Wait(Task.Run(async () =>
{
    written = await IconExportService.SaveIcoAsync(root + "/src/alpha.png", singleIco, new[] { 16, 24, 32, 48, 64, 128, 256 }, true);
}));
Check("save ico sizes", written.Count == 7, written.Count.ToString());
CheckIcoPng(singleIco, new[] { 16, 24, 32, 48, 64, 128, 256 }, "save-ico");

// Re-export overwrites the same files instead of creating duplicates.
var again = BatchExportService.Export(
    new[] { root + "/src/alpha.png" },
    new BatchExportOptions(allIco, new[] { 16, 24, 32, 48, 64, 128, 256 }, [], true));
Check("overwrite counted", again.Overwritten > 0, again.Overwritten.ToString());
Check("no duplicate source", Directory.GetFiles(allIco + "/source", "*.png").Length == 1,
    string.Join(",", Directory.GetFiles(allIco + "/source", "*.png")));

// Legacy migration: global flags become split lists.
Directory.CreateDirectory(Path.GetDirectoryName(prefsPath)!);

File.WriteAllText(prefsPath, """{"IconSizes":[16,32,512],"ExportIco":true,"ExportPng":true}""");
var migratedBoth = new MainWindowViewModel();
Check("legacy both ICO", string.Join(",", migratedBoth.SelectedIcoSizes) == "16,32", string.Join(",", migratedBoth.SelectedIcoSizes));
Check("legacy both PNG", string.Join(",", migratedBoth.SelectedPngSizes) == "16,32,512", string.Join(",", migratedBoth.SelectedPngSizes));

File.WriteAllText(prefsPath, """{"IconSizes":[16,32],"ExportIco":true,"ExportPng":false}""");
var migratedIco = new MainWindowViewModel();
Check("legacy ICO only", string.Join(",", migratedIco.SelectedIcoSizes) == "16,32", string.Join(",", migratedIco.SelectedIcoSizes));
Check("legacy ICO has no PNG", migratedIco.SelectedPngSizes.Count == 0, string.Join(",", migratedIco.SelectedPngSizes));

File.WriteAllText(prefsPath, """{"IconSizes":[16,512],"ExportIco":false,"ExportPng":true}""");
var migratedPng = new MainWindowViewModel();
Check("legacy PNG only", string.Join(",", migratedPng.SelectedPngSizes) == "16,512", string.Join(",", migratedPng.SelectedPngSizes));
Check("legacy PNG has no ICO", migratedPng.SelectedIcoSizes.Count == 0, string.Join(",", migratedPng.SelectedIcoSizes));

File.WriteAllText(prefsPath, """{"IconSizes":[16,32,48],"SizeFormats":{"16":"Ico","32":"Png","48":"IcoAndPng"}}""");
var migratedFormats = new MainWindowViewModel();
Check("legacy formats ICO", string.Join(",", migratedFormats.SelectedIcoSizes) == "16,48", string.Join(",", migratedFormats.SelectedIcoSizes));
Check("legacy formats PNG", string.Join(",", migratedFormats.SelectedPngSizes) == "32,48", string.Join(",", migratedFormats.SelectedPngSizes));

File.WriteAllText(prefsPath, """{"IcoSizes":[16],"PngSizes":[512]}""");
var migratedSplit = new MainWindowViewModel();
Check("split lists ICO", string.Join(",", migratedSplit.SelectedIcoSizes) == "16", string.Join(",", migratedSplit.SelectedIcoSizes));
Check("split lists PNG", string.Join(",", migratedSplit.SelectedPngSizes) == "512", string.Join(",", migratedSplit.SelectedPngSizes));

File.WriteAllText(prefsPath, """{"IcoSizes":[],"PngSizes":[]}""");
var migratedEmpty = new MainWindowViewModel();
Check("empty lists stay empty", migratedEmpty.SelectedIcoSizes.Count == 0 && migratedEmpty.SelectedPngSizes.Count == 0);

// A pre-cancelled token stops the service.
try
{
    BatchExportService.Export(
        new[] { root + "/src/alpha.png" },
        new BatchExportOptions(root + "/cancelled", new[] { 16 }, new[] { 32 }, true),
        null,
        new CancellationToken(true));
    Check("cancellation throws", false);
}
catch (OperationCanceledException)
{
    Check("cancellation throws", true);
}

Console.WriteLine(failures == 0 ? "ALL PASS" : $"{failures} FAILURES");
return failures == 0 ? 0 : 1;

sealed record IcoEntry(int Width, int Height, bool IsPng, int Length, int Offset, int HeaderWidth, int HeaderHeight, int HeaderBitCount, int SizeImage);

