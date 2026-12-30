using System.Buffers.Binary;
using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;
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
using System.Text.Json;
using Avalonia.Media.Imaging;

var root = Path.Combine(Path.GetTempPath(), "pixicon-desktop-tests");
if (Directory.Exists(root)) Directory.Delete(root, true);
Directory.CreateDirectory(Path.Combine(root, "src"));
Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", Path.Combine(root, "config"));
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

string[] PngsFor(string dir, string prefix) => Directory.Exists(dir)
    ? Directory.GetFiles(dir, prefix + "-*.png")
        .Select(path => Path.GetFileName(path)!)
        .OrderBy(name => int.Parse(Path.GetFileNameWithoutExtension(name)!.Split('-').Last()))
        .ToArray()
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


SKBitmap DecodeBitmap(Bitmap bitmap)
{
    using var stream = new MemoryStream();
    bitmap.Save(stream, PngBitmapEncoderOptions.Default);
    return SKBitmap.Decode(stream.ToArray());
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

Check("summary ICO text", vm.SelectedIcoSizesText == "16, 48, 256 px", vm.SelectedIcoSizesText);
Check("summary PNG text", vm.SelectedPngSizesText == "32, 48, 256, 512, 1024 px", vm.SelectedPngSizesText);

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
Check("mixed has no report", !File.Exists(mixed + "/report.txt"));

// The key regression: all seven ICO sizes must be inside one ICO, as PNG payloads.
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
CheckIcoPng(allIco + "/ico/alpha-16.ico", new[] { 16 }, "per-size-16");
CheckIcoPng(allIco + "/ico/alpha-256.ico", new[] { 256 }, "per-size-256");
Check("all-ico no png folder", !Directory.Exists(allIco + "/png"));
Check("all-ico no report", !File.Exists(allIco + "/report.txt"));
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
Check("ico-only has no png folder", !Directory.Exists(icoOnly + "/png"));
Check("ico-only has no report", !File.Exists(icoOnly + "/report.txt"));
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
Check("png-only has no ico folder", !Directory.Exists(pngOnly + "/ico"));
Check("png-only has no report", !File.Exists(pngOnly + "/report.txt"));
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
Check("single package no report", !File.Exists(singlePackage + "/report.txt"));

var singlePngPackage = root + "/single-png-package";
var singlePngSummary = BatchExportService.Export(
    new[] { root + "/src/alpha.png" },
    new BatchExportOptions(singlePngPackage, [], new[] { 32, 512 }, true));
Check("single PNG package success", singlePngSummary.Items.Single().Success, singlePngSummary.Items.Single().Error);
Check("single PNG package source", File.Exists(singlePngPackage + "/source/alpha.png"));
Check("single PNG package no ico folder", !Directory.Exists(singlePngPackage + "/ico"));
Check("single PNG package pngs", string.Join(",", PngsFor(singlePngPackage + "/png", "alpha")) == "alpha-32.png,alpha-512.png",
    string.Join(",", PngsFor(singlePngPackage + "/png", "alpha")));
Check("single PNG package no report", !File.Exists(singlePngPackage + "/report.txt"));

// Direct ICO helper also writes PNG payload entries for every size.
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


// ---------------------------------------------------------------------------
// Quick wins: size presets.
// ---------------------------------------------------------------------------
var presetVm = new MainWindowViewModel();
presetVm.ApplyPreset("windows-app");
Check("preset windows ICO", string.Join(",", presetVm.SelectedIcoSizes) == "16,24,32,48,64,128,256",
    string.Join(",", presetVm.SelectedIcoSizes));
Check("preset windows PNG", string.Join(",", presetVm.SelectedPngSizes) == "16,24,32,48,64,128,256,512",
    string.Join(",", presetVm.SelectedPngSizes));
Check("preset windows selected", presetVm.SelectedPresetOption.Value == "windows-app", presetVm.SelectedPresetOption.Value);

presetVm.SelectedPresetOption = presetVm.PresetOptions.First(option => option.Value == "web-favicon");
Check("preset web ICO", string.Join(",", presetVm.SelectedIcoSizes) == "16,32,48",
    string.Join(",", presetVm.SelectedIcoSizes));
Check("preset web PNG", string.Join(",", presetVm.SelectedPngSizes) == "16,32,48,64,128,256,512",
    string.Join(",", presetVm.SelectedPngSizes));
Check("preset web selected", presetVm.SelectedPresetOption.Value == "web-favicon", presetVm.SelectedPresetOption.Value);

presetVm.ApplyPreset("ico-only");
Check("preset ico-only ICO", string.Join(",", presetVm.SelectedIcoSizes) == "16,24,32,48,64,128,256",
    string.Join(",", presetVm.SelectedIcoSizes));
Check("preset ico-only PNG", presetVm.SelectedPngSizes.Count == 0, string.Join(",", presetVm.SelectedPngSizes));

presetVm.ApplyPreset("png-only");
Check("preset png-only ICO", presetVm.SelectedIcoSizes.Count == 0, string.Join(",", presetVm.SelectedIcoSizes));
Check("preset png-only PNG", string.Join(",", presetVm.SelectedPngSizes) == "16,24,32,48,64,128,256,512,1024",
    string.Join(",", presetVm.SelectedPngSizes));
Check("preset png-only selected", presetVm.SelectedPresetOption.Value == "png-only", presetVm.SelectedPresetOption.Value);

presetVm.ApplyPreset("all-sizes");
Check("preset all ICO", string.Join(",", presetVm.SelectedIcoSizes) == "16,24,32,48,64,128,256",
    string.Join(",", presetVm.SelectedIcoSizes));
Check("preset all PNG", string.Join(",", presetVm.SelectedPngSizes) == "16,24,32,48,64,128,256,512,1024",
    string.Join(",", presetVm.SelectedPngSizes));

var beforeCustomIco = string.Join(",", presetVm.SelectedIcoSizes);
var beforeCustomPng = string.Join(",", presetVm.SelectedPngSizes);
presetVm.SelectedPresetOption = presetVm.PresetOptions.First(option => option.Value == "custom");
Check("choosing custom changes nothing",
    string.Join(",", presetVm.SelectedIcoSizes) == beforeCustomIco &&
    string.Join(",", presetVm.SelectedPngSizes) == beforeCustomPng);
Check("custom selected", presetVm.SelectedPresetOption.Value == "custom", presetVm.SelectedPresetOption.Value);

presetVm.ApplyPreset("windows-app");
presetVm.IcoSizeChoices.First(choice => choice.Value == 16).IsSelected = false;
Check("manual chip change selects custom", presetVm.SelectedPresetOption.Value == "custom",
    presetVm.SelectedPresetOption.Value);
presetVm.IcoSizeChoices.First(choice => choice.Value == 16).IsSelected = true;
Check("restoring sizes selects built-in preset", presetVm.SelectedPresetOption.Value == "windows-app",
    presetVm.SelectedPresetOption.Value);

File.WriteAllText(prefsPath,
    """{"IcoSizes":[16,32,48],"PngSizes":[16,32,48,64,128,256,512]}""");
var startupPresetVm = new MainWindowViewModel();
Check("preset resolved on startup", startupPresetVm.SelectedPresetOption.Value == "web-favicon",
    startupPresetVm.SelectedPresetOption.Value);

// ---------------------------------------------------------------------------
// Size editor: draft selections, tabs and applying custom sizes.
// ---------------------------------------------------------------------------
var editorVm = new SizeEditorViewModel(new[] { 16, 48, 256 }, new[] { 32, 48, 256, 512, 1024 });
Check("editor starts on ICO tab", editorVm.IsIcoTab && !editorVm.IsPngTab);
Check("editor has 7 ICO size items", editorVm.Items.Count == 7 &&
    string.Join(",", editorVm.Items.Select(item => item.Value)) == "16,24,32,48,64,128,256",
    string.Join(",", editorVm.Items.Select(item => item.Value)));
Check("editor ICO tab hides 512/1024", !editorVm.Items.Any(item => item.Value >= 512));
Check("editor tab counts", editorVm.TabIcoText == "ICO · 3" && editorVm.TabPngText == "PNG · 5",
    $"{editorVm.TabIcoText} / {editorVm.TabPngText}");
var editor16 = editorVm.Items.First(item => item.Value == 16);
var editor32 = editorVm.Items.First(item => item.Value == 32);
var editor48 = editorVm.Items.First(item => item.Value == 48);
Check("editor 16 active ICO", editor16.IsActiveSelected && !editor16.IsSoftSelected && editor16.FormatLabel == "ICO",
    editor16.FormatLabel);
Check("editor 32 soft PNG", editor32.IsSoftSelected && !editor32.IsActiveSelected && editor32.FormatLabel == "PNG",
    editor32.FormatLabel);
Check("editor 48 both formats", editor48.IsActiveSelected && editor48.FormatLabel == "ICO + PNG",
    editor48.FormatLabel);
editor16.ToggleCommand.Execute(null);
Check("editor removes ICO 16", string.Join(",", editorVm.SelectedIcoSizes) == "48,256" &&
    !editor16.IsActiveSelected && editor16.FormatLabel == "", editor16.FormatLabel);
editor48.ToggleCommand.Execute(null);
Check("editor softens shared size to PNG", string.Join(",", editorVm.SelectedIcoSizes) == "256" &&
    editorVm.SelectedPngSizes.Contains(48) && editor48.IsSoftSelected && editor48.FormatLabel == "PNG",
    editor48.FormatLabel);
editorVm.SelectPngTab();
Check("editor switches to PNG tab", editorVm.IsPngTab && editorVm.Items.Count == 9 &&
    string.Join(",", editorVm.Items.Select(item => item.Value)) == "16,24,32,48,64,128,256,512,1024",
    string.Join(",", editorVm.Items.Select(item => item.Value)));
var editor512 = editorVm.Items.First(item => item.Value == 512);
Check("editor 512 selected in PNG tab", editor512.IsActiveSelected && !editor512.IsSoftSelected &&
    editor512.FormatLabel == "PNG", editor512.FormatLabel);
editor512.ToggleCommand.Execute(null);
Check("editor toggles PNG 512 off", !editorVm.SelectedPngSizes.Contains(512));
editor512.ToggleCommand.Execute(null);
editorVm.SelectIcoTab();
Check("editor ICO tab hides 512/1024 again", editorVm.Items.Count == 7 &&
    !editorVm.Items.Any(item => item.Value >= 512));
Check("editor hidden PNG selection kept", editorVm.SelectedPngSizes.Contains(512));
editorVm.SelectPngTab();
Check("editor returns with PNG 512 selected", editorVm.Items.Count == 9 &&
    editorVm.Items.First(item => item.Value == 512).IsActiveSelected);
var editor24 = editorVm.Items.First(item => item.Value == 24);
editor24.ToggleCommand.Execute(null);
Check("editor adds PNG 24", editorVm.SelectedPngSizes.Contains(24) && editor24.IsActiveSelected &&
    editorVm.TabPngText == "PNG · 6", editorVm.TabPngText);
editorVm.SelectAllCommand.Execute(null);
Check("editor All PNG selects every PNG size",
    string.Join(",", editorVm.SelectedPngSizes) == "16,24,32,48,64,128,256,512,1024",
    string.Join(",", editorVm.SelectedPngSizes));
Check("editor All PNG keeps ICO sizes", string.Join(",", editorVm.SelectedIcoSizes) == "256",
    string.Join(",", editorVm.SelectedIcoSizes));
editorVm.SelectIcoTab();
editorVm.SelectAllCommand.Execute(null);
Check("editor All ICO selects only ICO sizes",
    string.Join(",", editorVm.SelectedIcoSizes) == "16,24,32,48,64,128,256" &&
    editorVm.Items.Count == 7 && editorVm.Items.All(item => item.Value <= 256),
    string.Join(",", editorVm.SelectedIcoSizes));
Check("editor All ICO keeps PNG sizes", editorVm.SelectedPngSizes.Count == 9,
    editorVm.SelectedPngSizes.Count.ToString());

var applyVm = new MainWindowViewModel();
applyVm.ApplySelectedSizes(new[] { 16, 32, 48 }, new[] { 16, 32, 48, 64, 128, 256, 512 });
Check("apply sizes updates ICO", string.Join(",", applyVm.SelectedIcoSizes) == "16,32,48",
    string.Join(",", applyVm.SelectedIcoSizes));
Check("apply sizes summary", applyVm.SelectedIcoSizesText == "16, 32, 48 px" &&
    applyVm.SelectedPngSizesText == "16, 32, 48, 64, 128, 256, 512 px",
    $"{applyVm.SelectedIcoSizesText} / {applyVm.SelectedPngSizesText}");
Check("apply sizes resolves built-in preset", applyVm.SelectedPresetOption.Value == "web-favicon",
    applyVm.SelectedPresetOption.Value);
applyVm.ApplySelectedSizes(Array.Empty<int>(), new[] { 16, 24, 32, 48, 64, 128, 256, 512, 1024 });
Check("apply PNG-only resolves preset", applyVm.SelectedPresetOption.Value == "png-only" &&
    applyVm.SelectedIcoSizesText == "None", $"{applyVm.SelectedPresetOption.Value}/{applyVm.SelectedIcoSizesText}");
applyVm.ApplySelectedSizes(Array.Empty<int>(), Array.Empty<int>());
Check("empty sizes summary", applyVm.SelectedIcoSizesText == "None" &&
    applyVm.SelectedPngSizesText == "None" && applyVm.SelectedPresetOption.Value == "custom",
    $"{applyVm.SelectedIcoSizesText}/{applyVm.SelectedPngSizesText}/{applyVm.SelectedPresetOption.Value}");
applyVm.Dispose();

File.WriteAllText(prefsPath,
    """{"IcoSizes":[16,32,48],"PngSizes":[16,32,48,64,128,256,512]}""");

// ---------------------------------------------------------------------------
// Quick wins: trimming transparent margins.
// ---------------------------------------------------------------------------
void MakePadded(string path, int canvas, int x, int y, int w, int h, bool opaque = false)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    using var bmp = new SKBitmap(new SKImageInfo(canvas, canvas, SKColorType.Rgba8888, SKAlphaType.Premul));
    using (var canvasDraw = new SKCanvas(bmp))
    {
        canvasDraw.Clear(opaque ? SKColors.White : SKColors.Transparent);
        using var paint = new SKPaint { Color = new SKColor(109, 79, 208, 255) };
        canvasDraw.DrawRect(new SKRect(x, y, x + w, y + h), paint);
    }
    using var image = SKImage.FromBitmap(bmp);
    using var data = image.Encode(SKEncodedImageFormat.Png, 100);
    using var stream = File.Create(path);
    data.SaveTo(stream);
}

var paddedPath = root + "/trim/padded.png";
MakePadded(paddedPath, 200, 70, 85, 60, 30);
using (var padded = SKBitmap.Decode(paddedPath))
{
    var bounds = IconExportService.GetContentBounds(padded);
    Check("content bounds", bounds == new SKRectI(70, 85, 130, 115), bounds?.ToString() ?? "null");

    using var untrimmed = IconExportService.Render(padded, 100, true);
    using var trimmed = IconExportService.Render(padded, 100, true, bounds);
    Check("render without trim keeps padding", untrimmed.GetPixel(50, 30).Alpha == 0,
        untrimmed.GetPixel(50, 30).Alpha.ToString());
    Check("render with trim fills width", trimmed.GetPixel(16, 50).Alpha == 255,
        trimmed.GetPixel(16, 50).Alpha.ToString());
    Check("render with trim keeps 2:1 aspect", trimmed.GetPixel(50, 20).Alpha == 0 && trimmed.GetPixel(50, 30).Alpha == 255,
        $"{trimmed.GetPixel(50, 20).Alpha},{trimmed.GetPixel(50, 30).Alpha}");

    using var trimmedWhite = IconExportService.Render(padded, 100, false, bounds);
    var corner = trimmedWhite.GetPixel(2, 2);
    Check("trim + no alpha renders on white", corner.Alpha == 255 && corner.Red == 255 && corner.Green == 255 && corner.Blue == 255,
        corner.ToString());
}

var opaquePath = root + "/trim/opaque.png";
MakePadded(opaquePath, 120, 20, 20, 60, 60, opaque: true);
using (var opaque = SKBitmap.Decode(opaquePath))
    Check("opaque image has no trim bounds", IconExportService.GetContentBounds(opaque) is null);
var blankPath = root + "/trim/blank.png";
MakePadded(blankPath, 80, 0, 0, 0, 0);
using (var blank = SKBitmap.Decode(blankPath))
    Check("transparent image has no trim bounds", IconExportService.GetContentBounds(blank) is null);

var trimmedIco = root + "/trim/trimmed.ico";
Wait(Task.Run(async () =>
{
    await IconExportService.SaveIcoAsync(paddedPath, trimmedIco, new[] { 64 }, true, trimTransparentMargins: true);
}));
var trimmedEntries = ReadIco(trimmedIco);
using (var trimmedIcoBitmap = SKBitmap.Decode(File.ReadAllBytes(trimmedIco).AsSpan(trimmedEntries[0].Offset, trimmedEntries[0].Length).ToArray()))
{
    Check("save ico trim applied", trimmedIcoBitmap.GetPixel(16, 32).Alpha == 255,
        trimmedIcoBitmap.GetPixel(16, 32).Alpha.ToString());
    Check("save ico trim leaves transparency", trimmedIcoBitmap.GetPixel(2, 2).Alpha == 0,
        trimmedIcoBitmap.GetPixel(2, 2).Alpha.ToString());
}

var trimmedPng = root + "/trim/trimmed.png";
Wait(Task.Run(async () =>
{
    await IconExportService.SavePngAsync(paddedPath, trimmedPng, 64, true, trimTransparentMargins: true);
}));
using (var trimmedPngBitmap = SKBitmap.Decode(trimmedPng))
    Check("save png trim applied", trimmedPngBitmap.GetPixel(16, 32).Alpha == 255,
        trimmedPngBitmap.GetPixel(16, 32).Alpha.ToString());

var trimmedBatch = root + "/trim/batch";
var trimSummary = BatchExportService.Export(
    new[] { paddedPath },
    new BatchExportOptions(trimmedBatch, new[] { 64 }, new[] { 64 }, true, TrimTransparentMargins: true));
Check("batch trim success", trimSummary.Items.Single().Success, trimSummary.Items.Single().Error);
using (var batchPng = SKBitmap.Decode(trimmedBatch + "/png/padded-64.png"))
    Check("batch png trim applied", batchPng.GetPixel(16, 32).Alpha == 255,
        batchPng.GetPixel(16, 32).Alpha.ToString());
var batchIcoEntry = ReadIco(trimmedBatch + "/ico/padded.ico")[0];
using (var batchIcoBitmap = SKBitmap.Decode(File.ReadAllBytes(trimmedBatch + "/ico/padded.ico").AsSpan(batchIcoEntry.Offset, batchIcoEntry.Length).ToArray()))
    Check("batch ico trim applied", batchIcoBitmap.GetPixel(16, 32).Alpha == 255,
        batchIcoBitmap.GetPixel(16, 32).Alpha.ToString());

Check("trim preference default false", new UserPreferences().TrimTransparentMargins == false);
var trimPrefVm = new MainWindowViewModel();
trimPrefVm.TrimTransparentMargins = true;
Check("trim preference persisted", PreferencesStore.Load().TrimTransparentMargins);
trimPrefVm.TrimTransparentMargins = false;

// ---------------------------------------------------------------------------
// Quick wins: generated-size preview.
// ---------------------------------------------------------------------------
var previewVm = new SizePreviewViewModel(paddedPath, new[] { 16, 32 }, new[] { 32, 64 }, true, true);
Check("preview items union", string.Join(",", previewVm.Items.Select(item => item.Size)) == "16,32,64",
    string.Join(",", previewVm.Items.Select(item => item.Size)));
Check("preview format labels",
    string.Join("|", previewVm.Items.Select(item => item.FormatLabel)) == "ICO|ICO + PNG|PNG",
    string.Join("|", previewVm.Items.Select(item => item.FormatLabel)));
var initialBrush = previewVm.Items[0].BackgroundBrush;
previewVm.SelectedBackgroundOption = previewVm.BackgroundOptions.First(option => option.Value == SizePreviewBackgrounds.Dark);
Check("preview background shared",
    previewVm.Items.All(item => ReferenceEquals(item.BackgroundBrush, SizePreviewBackgrounds.GetBrush(SizePreviewBackgrounds.Dark))) &&
    !ReferenceEquals(initialBrush, previewVm.Items[0].BackgroundBrush));
var firstPreviewItem = previewVm.Items[0];
Wait(previewVm.LoadAsync());
Check("preview rendered images", previewVm.Items.All(item => item.Image is not null));
Check("preview shows items", previewVm.ShowItems && !previewVm.ShowLoading && !previewVm.ShowError);
using (var previewBitmap = DecodeBitmap(previewVm.Items.First(item => item.Size == 32).Image!))
{
    Check("preview trim applied", previewBitmap.GetPixel(8, 16).Alpha == 255 && previewBitmap.GetPixel(2, 2).Alpha == 0,
        $"{previewBitmap.GetPixel(8, 16).Alpha},{previewBitmap.GetPixel(2, 2).Alpha}");
}
previewVm.Dispose();
Check("preview disposes bitmaps", firstPreviewItem.Image is null);

var emptyPreviewVm = new SizePreviewViewModel(paddedPath, Array.Empty<int>(), Array.Empty<int>(), true, false);
Wait(emptyPreviewVm.LoadAsync());
Check("preview empty state", emptyPreviewVm.ShowEmpty && emptyPreviewVm.Items.Count == 0);
emptyPreviewVm.Dispose();

var errorPreviewVm = new SizePreviewViewModel(root + "/trim/missing.png", new[] { 16 }, Array.Empty<int>(), true, false);
Wait(errorPreviewVm.LoadAsync());
Check("preview error state", errorPreviewVm.HasError && errorPreviewVm.ShowError, errorPreviewVm.ErrorMessage);
errorPreviewVm.Dispose();

// ---------------------------------------------------------------------------
// Quick wins: clipboard temporary files and paste flow.
// ---------------------------------------------------------------------------
var fakeTime = new DateTime(2026, 12, 25, 13, 14, 15);
var clipboardPath = ClipboardFileService.CreateTempPath(fakeTime);
Check("clipboard temp naming",
    Path.GetFileName(clipboardPath) == "pasted-20261225-131415.png" ||
    Path.GetFileName(clipboardPath).StartsWith("pasted-20261225-131415-") &&
    Path.GetFileName(clipboardPath).EndsWith(".png"),
    Path.GetFileName(clipboardPath));
File.WriteAllBytes(clipboardPath, [1]);
var clipboardPath2 = ClipboardFileService.CreateTempPath(fakeTime);
Check("clipboard temp unique", clipboardPath2 != clipboardPath, Path.GetFileName(clipboardPath2));
File.Delete(clipboardPath);
File.Delete(clipboardPath2);

void CopyTemp(string destination)
{
    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    File.Copy(root + "/src/alpha.png", destination, overwrite: true);
}

var tempQueuePath = root + "/clipboard/queue-temp.png";
CopyTemp(tempQueuePath);
var tempQueueItem = new BatchItemViewModel(tempQueuePath, isTemporary: true);
tempQueueItem.Dispose();
Check("temporary batch item deletes file", !File.Exists(tempQueuePath));
var realQueueItem = new BatchItemViewModel(root + "/src/alpha.png");
realQueueItem.Dispose();
Check("normal batch item keeps file", File.Exists(root + "/src/alpha.png"));

var pasteSingleVm = new MainWindowViewModel();
var pasteSinglePath = root + "/clipboard/single-temp.png";
CopyTemp(pasteSinglePath);
Wait(pasteSingleVm.LoadPastedImageAsync(pasteSinglePath));
Check("single paste loaded", pasteSingleVm.SourcePath == pasteSinglePath && pasteSingleVm.HasImage);
Check("single paste file exists until replaced", File.Exists(pasteSinglePath));
var replaceTempPath = root + "/clipboard/replace-temp.png";
CopyTemp(replaceTempPath);
Wait(pasteSingleVm.LoadPastedImageAsync(replaceTempPath));
Check("replacing pasted image deletes previous temp", !File.Exists(pasteSinglePath) && File.Exists(replaceTempPath));
Wait(pasteSingleVm.LoadImageAsync(root + "/src/alpha.png"));
Check("loading real image deletes pasted temp", !File.Exists(replaceTempPath));

var removeTempPath = root + "/clipboard/remove-temp.png";
CopyTemp(removeTempPath);
Wait(pasteSingleVm.LoadPastedImageAsync(removeTempPath));
pasteSingleVm.RemoveImage();
Check("removing pasted image deletes temp", !File.Exists(removeTempPath));

var disposeTempPath = root + "/clipboard/dispose-temp.png";
CopyTemp(disposeTempPath);
Wait(pasteSingleVm.LoadPastedImageAsync(disposeTempPath));
pasteSingleVm.Dispose();
Check("closing window deletes pasted temp", !File.Exists(disposeTempPath));

var pasteBatchVm = new MainWindowViewModel();
Wait(pasteBatchVm.LoadFolderAsync(root + "/src"));
var queueCountBeforePaste = pasteBatchVm.BatchItems.Count;
var pasteQueuePath = root + "/clipboard/batch-temp.png";
CopyTemp(pasteQueuePath);
Wait(pasteBatchVm.LoadPastedImageAsync(pasteQueuePath));
Check("batch paste adds queue item", pasteBatchVm.BatchItems.Count == queueCountBeforePaste + 1 &&
    pasteBatchVm.BatchItems.Any(item => item.SourcePath == pasteQueuePath && item.IsTemporary));
Check("batch paste selects item", pasteBatchVm.SelectedBatchItem?.SourcePath == pasteQueuePath);
Check("batch paste status", pasteBatchVm.StatusMessage.Length > 0, pasteBatchVm.StatusMessage);
pasteBatchVm.ClearBatch();
Check("clearing queue deletes pasted temp", !File.Exists(pasteQueuePath));
pasteBatchVm.Dispose();

// ---------------------------------------------------------------------------
// Build metadata, display and Build ID allocation.
// ---------------------------------------------------------------------------
var appAssembly = typeof(MainWindowViewModel).Assembly;
var informational = appAssembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
Check("informational version format", Regex.IsMatch(informational, @"^RC Build \d{9}$"), informational);
Check("assembly version fixed", appAssembly.GetName().Version?.ToString() == "1.0.0.0",
    appAssembly.GetName().Version?.ToString() ?? "null");
var technicalFileVersion = FileVersionInfo.GetVersionInfo(appAssembly.Location).FileVersion ?? "";
Check("file version fixed", technicalFileVersion == "1.0.0.0", technicalFileVersion);
var buildIdFromInfo = informational.Split(' ').Last();
var metadataVm = new MainWindowViewModel();
Check("about display phase and build id", metadataVm.BuildVersionText == $"RC · Build {buildIdFromInfo}",
    metadataVm.BuildVersionText);
Check("about version field is separate phase", metadataVm.AboutVersionLabel == "VERSION" &&
    metadataVm.AboutVersionValue == "RC", $"{metadataVm.AboutVersionLabel}/{metadataVm.AboutVersionValue}");
Check("about build field is separate build id", metadataVm.AboutBuildLabel == "BUILD" &&
    metadataVm.AboutBuildValue == buildIdFromInfo, $"{metadataVm.AboutBuildLabel}/{metadataVm.AboutBuildValue}");
Check("about creator is BARTKU.EU", metadataVm.AboutCreatorLabel == "CREATOR" &&
    metadataVm.AboutCreatorName == "BARTKU.EU", $"{metadataVm.AboutCreatorLabel}/{metadataVm.AboutCreatorName}");
Check("about links order and labels", metadataVm.AboutWebsiteLabel == "Website" &&
    metadataVm.AboutGitHubLabel == "GitHub" && metadataVm.AboutFacebookLabel == "Facebook" &&
    metadataVm.AboutXLabel == "X", $"{metadataVm.AboutWebsiteLabel}/{metadataVm.AboutGitHubLabel}/{metadataVm.AboutFacebookLabel}/{metadataVm.AboutXLabel}");
Check("about website link", metadataVm.WebsiteUrl == "https://bartku.eu" &&
    metadataVm.AboutWebsiteAccessibleName == "Website: https://bartku.eu",
    metadataVm.AboutWebsiteAccessibleName);
Check("about github link", metadataVm.GitHubUrl == "https://github.bartku.eu" &&
    metadataVm.AboutGitHubAccessibleName == "GitHub: https://github.bartku.eu",
    metadataVm.AboutGitHubAccessibleName);
Check("about inactive socials say coming soon", metadataVm.AboutComingSoon == "Coming soon",
    metadataVm.AboutComingSoon);
Check("about copyright uses BARTKU.EU", metadataVm.CopyrightText == $"© {DateTime.Now.Year} BARTKU.EU" &&
    !metadataVm.CopyrightText.Contains("Bartku Software"), metadataVm.CopyrightText);
metadataVm.Dispose();

var python = OperatingSystem.IsWindows() ? "python" : "python3";
var allocatorScript = Path.Combine(FindRepoRoot(), "tools", "allocate_build_id.py");
var allocatorRoot = Path.Combine(root, "allocator");
Directory.CreateDirectory(allocatorRoot);
var allocatorStatePath = Path.Combine(allocatorRoot, "build-state.json");
var today = DateTime.Now.ToString("yyyy-MM-dd");
var todayPrefix = DateTime.Now.ToString("yyMMdd");

var missingRun = RunProcess(python, allocatorScript, "--root", allocatorRoot, "--phase", "RC");
Check("allocator stops on missing state", missingRun.Code == 2 && missingRun.StdErr.Contains("missing"),
    $"{missingRun.Code}: {missingRun.StdErr}");
Check("allocator does not create missing state", !File.Exists(allocatorStatePath));

File.WriteAllText(allocatorStatePath, "{ broken");
var malformedRun = RunProcess(python, allocatorScript, "--root", allocatorRoot, "--phase", "RC");
Check("allocator stops on malformed state", malformedRun.Code == 2, $"{malformedRun.Code}: {malformedRun.StdErr}");
Check("allocator preserves malformed state", File.ReadAllText(allocatorStatePath) == "{ broken");

File.WriteAllText(allocatorStatePath, "{}");
var emptyStateRun = RunProcess(python, allocatorScript, "--root", allocatorRoot, "--phase", "RC");
Check("allocator stops on empty state object", emptyStateRun.Code == 2, $"{emptyStateRun.Code}: {emptyStateRun.StdErr}");
Check("allocator preserves empty state object", File.ReadAllText(allocatorStatePath) == "{}");

File.WriteAllText(allocatorStatePath, JsonSerializer.Serialize(new
{
    date = today,
    sequence = 5,
    buildId = todayPrefix + "999",
    versionCode = 5,
    phase = "RC",
    versionName = "RC-" + todayPrefix + "999",
    lastResult = "allocated"
}));
var inconsistentRun = RunProcess(python, allocatorScript, "--root", allocatorRoot, "--phase", "RC");
Check("allocator stops on inconsistent state", inconsistentRun.Code == 2 && inconsistentRun.StdErr.Contains("inconsistent"),
    $"{inconsistentRun.Code}: {inconsistentRun.StdErr}");
Check("allocator preserves inconsistent state", File.ReadAllText(allocatorStatePath).Contains(todayPrefix + "999"));

File.WriteAllText(allocatorStatePath, JsonSerializer.Serialize(new
{
    date = today,
    sequence = 5,
    buildId = todayPrefix + "005",
    versionCode = 5,
    phase = "RC",
    versionName = "RC-" + todayPrefix + "005",
    lastResult = "allocated"
}));
var expectedNextId = todayPrefix + "006";
var dryRun = RunProcess(python, allocatorScript, "--root", allocatorRoot, "--phase", "RC", "--json", "--dry-run");
Check("allocator dry-run reports next id", dryRun.Code == 0 && dryRun.StdOut.Contains(expectedNextId),
    $"{dryRun.Code}: {dryRun.StdOut} {dryRun.StdErr}");
Check("allocator dry-run does not modify state", File.ReadAllText(allocatorStatePath).Contains(todayPrefix + "005"));

var allocatedRun = RunProcess(python, allocatorScript, "--root", allocatorRoot, "--phase", "RC");
Check("allocator returns next id", allocatedRun.Code == 0 && allocatedRun.StdOut == expectedNextId,
    $"{allocatedRun.Code}: {allocatedRun.StdOut} {allocatedRun.StdErr}");
using (var stateDoc = JsonDocument.Parse(File.ReadAllText(allocatorStatePath)))
{
    var state = stateDoc.RootElement;
    Check("allocator persists state",
        state.GetProperty("date").GetString() == today &&
        state.GetProperty("sequence").GetInt32() == 6 &&
        state.GetProperty("buildId").GetString() == expectedNextId &&
        state.GetProperty("versionCode").GetInt32() == 6 &&
        state.GetProperty("phase").GetString() == "RC" &&
        state.GetProperty("versionName").GetString() == "RC-" + expectedNextId &&
        state.GetProperty("lastResult").GetString() == "allocated",
        state.GetRawText());
}

// ---------------------------------------------------------------------------
// Local artifact rotation (current build + two previous Build IDs).
// ---------------------------------------------------------------------------
var rotationScript = Path.Combine(FindRepoRoot(), "tools", "rotate_artifacts.py");
var rotationRoot = Path.Combine(root, "rotation");
var rotationArtifacts = Path.Combine(rotationRoot, "artifacts");
Directory.CreateDirectory(rotationArtifacts);
var rotationBuildIds = new[]
{
    "261229001", "261229002", "261229003", "261229004", "261229005"
};
foreach (var buildId in rotationBuildIds)
{
    var folder = Path.Combine(rotationArtifacts, "Pixicon-RC-" + buildId);
    Directory.CreateDirectory(folder);
    File.WriteAllText(Path.Combine(folder, "app.txt"), buildId);
}
var rotationVariant = Path.Combine(rotationArtifacts, "Pixicon-RC-261229003-self-contained");
Directory.CreateDirectory(rotationVariant);
Directory.CreateDirectory(Path.Combine(rotationArtifacts, "milestones", "Pixicon-RC-261229001"));
Directory.CreateDirectory(Path.Combine(rotationArtifacts, "unrelated"));
var rotationLog = Path.Combine(rotationArtifacts, "build-log.txt");
File.WriteAllText(rotationLog, "log");

var rotationDryRun = RunProcess(python, rotationScript, "--root", rotationRoot, "--dry-run");
Check("artifact rotation dry-run succeeds", rotationDryRun.Code == 0,
    $"{rotationDryRun.Code}: {rotationDryRun.StdOut} {rotationDryRun.StdErr}");
Check("artifact rotation dry-run keeps all directories",
    rotationBuildIds.All(id => Directory.Exists(Path.Combine(rotationArtifacts, "Pixicon-RC-" + id))) &&
    Directory.Exists(rotationVariant));
Check("artifact rotation dry-run reports only old builds",
    rotationDryRun.StdOut.Contains("Pixicon-RC-261229001") &&
    rotationDryRun.StdOut.Contains("Pixicon-RC-261229002") &&
    !rotationDryRun.StdOut.Contains("Pixicon-RC-261229003") &&
    !rotationDryRun.StdOut.Contains("Pixicon-RC-261229005"),
    rotationDryRun.StdOut);

var rotationRun = RunProcess(python, rotationScript, "--root", rotationRoot);
Check("artifact rotation succeeds", rotationRun.Code == 0,
    $"{rotationRun.Code}: {rotationRun.StdOut} {rotationRun.StdErr}");
Check("artifact rotation keeps newest three Build IDs",
    Directory.Exists(Path.Combine(rotationArtifacts, "Pixicon-RC-261229003")) &&
    Directory.Exists(Path.Combine(rotationArtifacts, "Pixicon-RC-261229004")) &&
    Directory.Exists(Path.Combine(rotationArtifacts, "Pixicon-RC-261229005")) &&
    !Directory.Exists(Path.Combine(rotationArtifacts, "Pixicon-RC-261229001")) &&
    !Directory.Exists(Path.Combine(rotationArtifacts, "Pixicon-RC-261229002")));
Check("artifact rotation keeps variants of one Build ID together",
    Directory.Exists(rotationVariant) &&
    Directory.Exists(Path.Combine(rotationArtifacts, "Pixicon-RC-261229003")));
Check("artifact rotation ignores logs, milestones and unrelated directories",
    File.Exists(rotationLog) &&
    Directory.Exists(Path.Combine(rotationArtifacts, "milestones", "Pixicon-RC-261229001")) &&
    Directory.Exists(Path.Combine(rotationArtifacts, "unrelated")));

var protectRoot = Path.Combine(root, "rotation-protect");
var protectArtifacts = Path.Combine(protectRoot, "artifacts");
foreach (var buildId in new[] { "261230001", "261230002", "261230003", "261230004", "261230005" })
    Directory.CreateDirectory(Path.Combine(protectArtifacts, "Pixicon-RC-" + buildId));
var protectRun = RunProcess(python, rotationScript, "--root", protectRoot, "--keep", "2", "--protect", "261230001");
Check("artifact rotation protects explicitly published Build ID",
    protectRun.Code == 0 &&
    Directory.Exists(Path.Combine(protectArtifacts, "Pixicon-RC-261230001")) &&
    Directory.Exists(Path.Combine(protectArtifacts, "Pixicon-RC-261230004")) &&
    Directory.Exists(Path.Combine(protectArtifacts, "Pixicon-RC-261230005")) &&
    !Directory.Exists(Path.Combine(protectArtifacts, "Pixicon-RC-261230002")) &&
    !Directory.Exists(Path.Combine(protectArtifacts, "Pixicon-RC-261230003")),
    $"{protectRun.Code}: {protectRun.StdOut} {protectRun.StdErr}");

// ---------------------------------------------------------------------------
// Localization parity.
// ---------------------------------------------------------------------------
static string FindRepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "Pixicon.sln")))
            return dir.FullName;
        dir = dir.Parent;
    }
    return Directory.GetCurrentDirectory();
}

static (int Code, string StdOut, string StdErr) RunProcess(string fileName, params string[] arguments)
{
    var startInfo = new ProcessStartInfo
    {
        FileName = fileName,
        WorkingDirectory = FindRepoRoot(),
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };
    foreach (var argument in arguments)
        startInfo.ArgumentList.Add(argument);
    using var process = Process.Start(startInfo)!;
    var stdout = process.StandardOutput.ReadToEnd();
    var stderr = process.StandardError.ReadToEnd();
    process.WaitForExit();
    return (process.ExitCode, stdout.Trim(), stderr.Trim());
}

var languagesDir = Path.Combine(FindRepoRoot(), "src", "Pixicon.Desktop", "Resources", "Languages");
Dictionary<string, string> ReadLanguage(string name)
{
    using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(languagesDir, name)));
    return doc.RootElement.EnumerateObject().ToDictionary(prop => prop.Name, prop => prop.Value.GetString() ?? "");
}
var en = ReadLanguage("en-US.json");
var pl = ReadLanguage("pl-PL.json");
var missingInPl = en.Keys.Except(pl.Keys).ToArray();
var missingInEn = pl.Keys.Except(en.Keys).ToArray();
Check("localization key parity", missingInPl.Length == 0 && missingInEn.Length == 0,
    $"missing in pl: {string.Join(",", missingInPl)}; missing in en: {string.Join(",", missingInEn)}");
Check("localization values non-empty", en.Values.All(v => !string.IsNullOrWhiteSpace(v)) && pl.Values.All(v => !string.IsNullOrWhiteSpace(v)));
var requiredKeys = new[]
{
    "settings.preset", "preset.windowsApp", "preset.webFavicon", "preset.icoOnly", "preset.pngOnly",
    "preset.allSizes", "preset.custom",
    "settings.selectedSizes", "settings.noSizesSelected", "settings.editSizesHint", "button.editSizes",
    "sizeEditor.title", "sizeEditor.heading", "sizeEditor.subtitle", "sizeEditor.tabIco", "sizeEditor.tabPng",
    "sizeEditor.save",
    "settings.trimMargins", "settings.trimMarginsHint", "button.previewSizes", "preview.title", "preview.subtitle",
    "preview.background", "preview.bg.checker", "preview.bg.light", "preview.bg.dark", "preview.loading",
    "preview.empty", "preview.error", "status.pasted", "status.pastedQueued", "status.clipboardEmpty", "status.clipboardFailed",
    "about.tagline", "about.description", "about.version", "about.build", "about.creator",
    "about.linkWebsite", "about.linkWebsiteAccessible", "about.linkGithub", "about.linkGithubAccessible",
    "about.linkFacebook", "about.linkX", "about.comingSoon", "about.copyright"
};
Check("localization has new keys", requiredKeys.All(key => en.ContainsKey(key) && pl.ContainsKey(key)),
    string.Join(",", requiredKeys.Where(key => !en.ContainsKey(key) || !pl.ContainsKey(key))));
Check("localization about labels are localized",
    pl["about.version"] == "WERSJA" && pl["about.creator"] == "TWÓRCA" &&
    pl["about.comingSoon"] == "wkrótce" && pl["about.linkWebsite"] == "Strona",
    $"{pl["about.version"]}/{pl["about.creator"]}/{pl["about.comingSoon"]}/{pl["about.linkWebsite"]}");
Check("localization has no old placeholder branding",
    en.Values.Concat(pl.Values).All(value =>
        !value.Contains("Bartku Software") && !value.Contains("BARTKU DEV STUDIO") &&
        !value.Contains("no address", StringComparison.OrdinalIgnoreCase) &&
        !value.Contains("brak adresu", StringComparison.OrdinalIgnoreCase)),
    string.Join(" | ", en.Values.Concat(pl.Values).Where(value =>
        value.Contains("Bartku Software") || value.Contains("BARTKU DEV STUDIO") ||
        value.Contains("no address", StringComparison.OrdinalIgnoreCase) ||
        value.Contains("brak adresu", StringComparison.OrdinalIgnoreCase))));

Console.WriteLine(failures == 0 ? "ALL PASS" : $"{failures} FAILURES");
return failures == 0 ? 0 : 1;

sealed record IcoEntry(int Width, int Height, bool IsPng, int Length, int Offset, int HeaderWidth, int HeaderHeight, int HeaderBitCount, int SizeImage);

