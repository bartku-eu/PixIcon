using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Pixicon.Desktop;
using Pixicon.Desktop.Services;
using Pixicon.Desktop.ViewModels;
using SkiaSharp;
using ShapePath = Avalonia.Controls.Shapes.Path;
using Rectangle = Avalonia.Controls.Shapes.Rectangle;

internal static class Program
{
    private static readonly string RepoRoot = FindRepoRoot();
    private static readonly string OutDir = Path.Combine(RepoRoot, "docs", "screenshots");
    private static readonly string WorkDir = Path.Combine(Path.GetTempPath(), "pixicon-ui-tests");
    private static readonly string SampleFolder = Path.Combine(WorkDir, "batch");
    private static readonly string SingleSample = Path.Combine(WorkDir, "single.png");
    private static int _failures;

    [STAThread]
    private static int Main()
    {
        if (Directory.Exists(WorkDir))
            Directory.Delete(WorkDir, true);
        Directory.CreateDirectory(OutDir);
        Directory.CreateDirectory(SampleFolder);
        Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", Path.Combine(WorkDir, "config"));

        MakeSample(SingleSample, 720, 720, "#6D4FD0", "#9A6BE8", "#FFD24D", ring: true);
        MakeSample(Path.Combine(SampleFolder, "gradient.png"), 800, 800, "#6D4FD0", "#9A6BE8", "#FFD24D", ring: true);
        MakeSample(Path.Combine(SampleFolder, "landscape.png"), 960, 600, "#2F7D6D", "#7CD99A", "#FFD24D", ring: false);
        MakeSample(Path.Combine(SampleFolder, "portrait.png"), 480, 720, "#B94155", "#FF9EAC", "#FFD24D", ring: true);
        MakeSample(Path.Combine(SampleFolder, "yellow.png"), 640, 640, "#DDB733", "#FFD24D", "#6D4FD0", ring: false);

        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();

        CheckLayoutAndBindings();
        CheckSizeEditor();

        CaptureSingle(ThemeVariant.Light, "main-light.png");
        CaptureSingle(ThemeVariant.Dark, "main-dark.png");
        CaptureBatch(ThemeVariant.Light, "batch-light.png");
        CaptureBatch(ThemeVariant.Dark, "batch-dark.png");
        CaptureSettings(ThemeVariant.Light, "settings-light.png");
        CaptureSettings(ThemeVariant.Dark, "settings-dark.png");
        CaptureSizeEditor(ThemeVariant.Light, "size-editor-light.png");
        CaptureSizeEditor(ThemeVariant.Dark, "size-editor-dark.png");
        CapturePreview(ThemeVariant.Light, "preview-light.png");
        CapturePreview(ThemeVariant.Dark, "preview-dark.png");
        CaptureMin(ThemeVariant.Light, "min-single.png", batch: false);
        CaptureMin(ThemeVariant.Dark, "min-batch.png", batch: true);
        Console.WriteLine(_failures == 0 ? "UI ALL PASS" : $"UI FAILURES: {_failures}");
        return _failures == 0 ? 0 : 1;
    }

    private static string FindRepoRoot()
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

    private static void Check(string name, bool ok, string? detail = null)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (detail is null ? "" : " :: " + detail));
        if (!ok) _failures++;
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

    private static void CheckLayoutAndBindings()
    {
        var window = CreateWindow(ThemeVariant.Light);
        var viewModel = (MainWindowViewModel)window.DataContext!;
        SelectSizes(viewModel,
            new[] { 16, 24, 32, 48, 64, 128, 256 },
            new[] { 16, 24, 32, 48, 64, 128, 256, 512, 1024 });
        Thread.Sleep(40);
        Pump();

        var mainChips = window.GetVisualDescendants().OfType<Button>()
            .Where(button => button.Classes.Contains("sizeEditorChip"))
            .ToList();
        Check("sidebar has no inline size chips", mainChips.Count == 0, mainChips.Count.ToString());
        var editSizesButton = window.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => button.Classes.Contains("editSizes"));
        Check("edit sizes button present", editSizesButton is not null);
        var summaryTexts = window.GetVisualDescendants().OfType<TextBlock>()
            .Select(block => block.Text)
            .ToList();
        Check("sidebar summarizes ICO sizes", summaryTexts.Contains(viewModel.SelectedIcoSizesText),
            viewModel.SelectedIcoSizesText);
        Check("sidebar summarizes PNG sizes", summaryTexts.Contains(viewModel.SelectedPngSizesText),
            viewModel.SelectedPngSizesText);

        var previewButton = window.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => button.Classes.Contains("previewSizes"));
        Check("preview button present", previewButton is not null);
        Check("preview disabled without image", previewButton is { IsEnabled: false });
        var saveButton = window.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => button.Classes.Contains("primary"));
        CheckButtonCentered(window, editSizesButton, "edit sizes button");
        CheckButtonCentered(window, previewButton, "preview sizes button");
        CheckButtonCentered(window, saveButton, "sidebar save button");

        var mainFrame = window.FindControl<Border>("MainWindowFrame");
        Check("main window frame corner radius 8", mainFrame?.CornerRadius.TopLeft == 8,
            mainFrame?.CornerRadius.ToString() ?? "missing");
        var windowContent = window.FindControl<Grid>("WindowContent");
        Check("main title bar row is 36 DIP",
            windowContent is not null && Math.Abs(windowContent.RowDefinitions[0].Height.Value - 36) < 0.01,
            windowContent?.RowDefinitions[0].Height.ToString() ?? "missing");
        Check("main window title bar hint is 36 DIP", window.ExtendClientAreaTitleBarHeightHint == 36,
            window.ExtendClientAreaTitleBarHeightHint.ToString());
        var captionButtons = window.GetVisualDescendants().OfType<Button>()
            .Where(button => button.Classes.Contains("caption"))
            .ToList();
        Check("main caption buttons are 36x36",
            captionButtons.Count == 3 && captionButtons.All(button =>
                Math.Abs(button.Bounds.Width - 36) < 0.01 && Math.Abs(button.Bounds.Height - 36) < 0.01),
            string.Join(",", captionButtons.Select(button => $"{button.Bounds.Width:0}x{button.Bounds.Height:0}")));
        var sidebarCard = window.FindControl<Border>("SidebarCard");
        Check("sidebar is a 236 DIP card",
            sidebarCard is not null && sidebarCard.Classes.Contains("card") &&
            Math.Abs(sidebarCard.Bounds.Width - 236) < 0.5 &&
            sidebarCard.CornerRadius.TopLeft == 10 && sidebarCard.Padding.Left == 16 && sidebarCard.Padding.Top == 12,
            sidebarCard is null ? "missing" : $"width={sidebarCard.Bounds.Width:0.0} radius={sidebarCard.CornerRadius.TopLeft:0} padding={sidebarCard.Padding}");
        var titleLogo = window.FindControl<Image>("TitleBarLogo");
        var titleName = window.FindControl<TextBlock>("TitleBarAppName");
        Check("logo and app name are in title bar",
            titleLogo is not null && Math.Abs(titleLogo.Bounds.Width - 24) < 0.01 &&
            Math.Abs(titleLogo.Bounds.Height - 24) < 0.01 &&
            titleName is not null && titleName.Text == "Pixicon",
            titleLogo is null || titleName is null ? "missing" : $"{titleLogo.Bounds.Width:0}x{titleLogo.Bounds.Height:0} / {titleName.Text}");
        var titleActions = window.FindControl<StackPanel>("TitleBarActions");
        var settingsGear = window.FindControl<Button>("TitleBarSettingsButton");
        Check("settings gear is in title bar actions",
            titleActions is not null && settingsGear is not null &&
            titleActions.Children.Contains(settingsGear) &&
            Math.Abs(settingsGear.Bounds.Width - 36) < 0.01 &&
            Math.Abs(settingsGear.Bounds.Height - 36) < 0.01,
            settingsGear is null ? "missing" : $"{settingsGear.Bounds.Width:0}x{settingsGear.Bounds.Height:0}");
        Check("title bar actions contain four buttons",
            titleActions is not null && titleActions.Children.OfType<Button>().Count() == 4,
            titleActions?.Children.Count.ToString() ?? "missing");
        var dropOverlay = window.FindControl<Border>("DropOverlay");
        if (sidebarCard is not null && dropOverlay is { IsVisible: true })
        {
            var sbTopLeft = sidebarCard.TranslatePoint(new Point(0, 0), window);
            var sbBottomRight = sidebarCard.TranslatePoint(new Point(sidebarCard.Bounds.Width, sidebarCard.Bounds.Height), window);
            var dropTopLeft = dropOverlay.TranslatePoint(new Point(0, 0), window);
            var dropBottomRight = dropOverlay.TranslatePoint(new Point(dropOverlay.Bounds.Width, dropOverlay.Bounds.Height), window);
            var ok = sbTopLeft is not null && sbBottomRight is not null &&
                     dropTopLeft is not null && dropBottomRight is not null &&
                     Math.Abs(dropTopLeft.Value.Y - sbTopLeft.Value.Y) <= 0.5 &&
                     Math.Abs(dropBottomRight.Value.Y - sbBottomRight.Value.Y) <= 0.5 &&
                     Math.Abs(dropTopLeft.Value.X - sbBottomRight.Value.X - 10) <= 0.5 &&
                     Math.Abs(sbTopLeft.Value.X - (window.Width - dropBottomRight.Value.X)) <= 1.5 &&
                     Math.Abs(sbTopLeft.Value.X - (window.Height - dropBottomRight.Value.Y)) <= 1.5;
            var detail = sbTopLeft is null || sbBottomRight is null || dropTopLeft is null || dropBottomRight is null
                ? "missing bounds"
                : $"sidebar={sbTopLeft.Value.X:0.0},{sbTopLeft.Value.Y:0.0}-{sbBottomRight.Value.X:0.0},{sbBottomRight.Value.Y:0.0} " +
                  $"drop={dropTopLeft.Value.X:0.0},{dropTopLeft.Value.Y:0.0}-{dropBottomRight.Value.X:0.0},{dropBottomRight.Value.Y:0.0}";
            Check("drop panel uses the same margins and gap as cards", ok, detail);
        }
        else
        {
            Check("drop panel uses the same margins and gap as cards", false, "missing sidebar or drop panel");
        }
        CheckCardBorders(window, "main window");
        var queueCard = window.FindControl<Border>("QueueCard");
        Check("queue card stays 236 DIP wide",
            queueCard is not null && Math.Abs(queueCard.Width - 236) < 0.01 &&
            queueCard.CornerRadius.TopLeft == 10 && queueCard.Padding.Left == 16 && queueCard.Padding.Top == 12,
            queueCard is null ? "missing" : $"width={queueCard.Width:0} radius={queueCard.CornerRadius.TopLeft:0} padding={queueCard.Padding}");
        void CheckResizeZone(string name, double expectedWidth, double expectedHeight)
        {
            var zone = window.FindControl<Border>(name);
            var widthOk = expectedWidth <= 0 || (zone is not null && Math.Abs(zone.Bounds.Width - expectedWidth) < 0.5);
            var heightOk = expectedHeight <= 0 || (zone is not null && Math.Abs(zone.Bounds.Height - expectedHeight) < 0.5);
            Check(name + " resize zone and cursor",
                zone is not null && zone.Cursor is not null && widthOk && heightOk,
                zone is null ? "missing" : $"{zone.Bounds.Width:0.0}x{zone.Bounds.Height:0.0} cursor={zone.Cursor is not null}");
        }
        CheckResizeZone("ResizeWest", 8, 0);
        CheckResizeZone("ResizeEast", 8, 0);
        CheckResizeZone("ResizeNorth", 0, 8);
        CheckResizeZone("ResizeSouth", 0, 8);
        CheckResizeZone("ResizeNorthWest", 14, 14);
        CheckResizeZone("ResizeNorthEast", 14, 14);
        CheckResizeZone("ResizeSouthWest", 14, 14);
        CheckResizeZone("ResizeSouthEast", 14, 14);
        var cornerZone = window.FindControl<Border>("ResizeNorthWest");
        var edgeZone = window.FindControl<Border>("ResizeWest");
        Check("resize corners above edges",
            cornerZone is not null && edgeZone is not null && cornerZone.ZIndex > edgeZone.ZIndex,
            $"{cornerZone?.ZIndex}/{edgeZone?.ZIndex}");

        var sidebar = window.FindControl<ScrollViewer>("SidebarScroll");
        if (sidebar is not null)
            Console.WriteLine($"sidebar {window.Width:0}x{window.Height:0}: extent={sidebar.Extent.Height:0.0} viewport={sidebar.Viewport.Height:0.0}");
        Check("sidebar fits at default size",
            sidebar is not null && sidebar.Extent.Height <= sidebar.Viewport.Height + 0.5,
            sidebar is null ? "missing" : $"extent={sidebar.Extent.Height:0.0} viewport={sidebar.Viewport.Height:0.0}");

        Wait(viewModel.LoadImageAsync(SingleSample));
        Pump();
        Check("preview enabled with image and sizes", viewModel.CanPreviewSizes && previewButton is { IsEnabled: true });
        var previewCanvas = window.FindControl<Border>("PreviewCanvas");
        Check("preview panel corner radius matches window", previewCanvas?.CornerRadius.TopLeft == 9,
            previewCanvas?.CornerRadius.ToString() ?? "missing");
        Check("window default size", window.Width == 1020 && window.Height == 600,
            $"{window.Width}x{window.Height}");
        window.Close();
        Pump();

        var compact = new MainWindow { RequestedThemeVariant = ThemeVariant.Light };
        Check("window minimum size", compact.MinWidth == 800 && compact.MinHeight == 580,
            $"{compact.MinWidth}x{compact.MinHeight}");
        compact.Width = compact.MinWidth;
        compact.Height = compact.MinHeight;
        compact.Show();
        Pump();
        var compactVm = (MainWindowViewModel)compact.DataContext!;
        SelectSizes(compactVm,
            new[] { 16, 24, 32, 48, 64, 128, 256 },
            new[] { 16, 24, 32, 48, 64, 128, 256, 512, 1024 });
        Wait(compactVm.LoadImageAsync(SingleSample));
        Thread.Sleep(40);
        Pump();
        var compactEditButton = compact.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => button.Classes.Contains("editSizes"));
        Check("compact edit sizes button present", compactEditButton is not null);
        Check("compact summary shows selected sizes",
            compact.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text == compactVm.SelectedPngSizesText),
            compactVm.SelectedPngSizesText);

        var compactSidebar = compact.FindControl<ScrollViewer>("SidebarScroll");
        Check("sidebar scrollbar disabled", compactSidebar is not null &&
            compactSidebar.VerticalScrollBarVisibility == ScrollBarVisibility.Disabled,
            compactSidebar?.VerticalScrollBarVisibility.ToString() ?? "missing");
        CheckSidebarFits(compact, compactSidebar, "EN loaded");

        compactVm.PendingLanguageOption = compactVm.LanguageOptions.First(option => option.Value == "pl-PL");
        compactVm.ApplySettings();
        compactVm.SetStatus("status.batchDoneWithErrors",
            "bardzo dluga nazwa folderu ktora na pewno zawinie sie na kilka linii i sprawdzi maksymalna wysokosc", 15, 2);
        Thread.Sleep(40);
        Pump();
        CheckSidebarFits(compact, compactSidebar, "PL long status");
        var presetCombo = compact.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault();
        Check("preset dropdown widened for short label", presetCombo is not null && presetCombo.Bounds.Width >= 150,
            $"{presetCombo?.Bounds.Width:0.0}");
        Check("polish PNG-only preset label",
            compactVm.PresetOptions.Any(option => option.Value == "png-only" && option.Label == "Tylko PNG"));
        compactVm.PendingLanguageOption = compactVm.LanguageOptions.First(option => option.Value == "en-US");
        compactVm.ApplySettings();
        compact.Close();
        Pump();
    }

    private static void Click(Window window, Control control)
    {
        var point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window);
        if (point is null) throw new InvalidOperationException("Control is not attached to the window.");
        window.MouseDown(point.Value, MouseButton.Left);
        window.MouseUp(point.Value, MouseButton.Left);
        Pump();
    }

    private static void CheckSizeEditor()
    {
        var editorVm = new SizeEditorViewModel(
            new[] { 16, 32, 48, 256 },
            new[] { 16, 32, 48, 64, 128, 256, 512, 1024 });
        var editor = new SizeEditorWindow
        {
            DataContext = editorVm,
            RequestedThemeVariant = ThemeVariant.Light
        };
        editor.Show();
        Pump();
        Thread.Sleep(40);
        Pump();

        Check("size editor default size", editor.Width == 500 && editor.Height == 446,
            $"{editor.Width}x{editor.Height}");
        var editorFrame = editor.FindControl<Border>("SizeEditorWindowFrame");
        Check("size editor frame corner radius 8", editorFrame?.CornerRadius.TopLeft == 8,
            editorFrame?.CornerRadius.ToString() ?? "missing");
        var editorCloseButton = editor.GetVisualDescendants().OfType<Button>()
            .FirstOrDefault(button => button.Classes.Contains("caption"));
        Check("dialog close button is 36x36",
            editorCloseButton is not null && Math.Abs(editorCloseButton.Bounds.Width - 36) < 0.01 &&
            Math.Abs(editorCloseButton.Bounds.Height - 36) < 0.01,
            editorCloseButton is null ? "missing" : $"{editorCloseButton.Bounds.Width:0}x{editorCloseButton.Bounds.Height:0}");
        List<Button> Chips() => editor.GetVisualDescendants().OfType<Button>()
            .Where(button => button.Classes.Contains("sizeEditorChip"))
            .ToList();
        Button ChipFor(int size) => Chips().First(button =>
            button.DataContext is SizeEditorItemViewModel item && item.Value == size);

        var icoChips = Chips();
        Check("size editor ICO chip count", icoChips.Count == 7, icoChips.Count.ToString());
        Check("size editor ICO hides 512/1024", icoChips.All(chip =>
            chip.DataContext is SizeEditorItemViewModel item && item.Value <= 256));
        var icoHeights = icoChips.Select(chip => Math.Round(chip.Bounds.Height, 2)).Distinct().ToArray();
        var icoWidths = icoChips.Select(chip => chip.Bounds.Width).ToArray();
        Check("size editor chips uniform height", icoHeights.Length == 1 && Math.Abs(icoHeights[0] - 54) < 0.01,
            string.Join(",", icoHeights));
        Check("size editor chips uniform width", icoWidths.Length == 7 && icoWidths.Max() - icoWidths.Min() < 0.5,
            $"{icoWidths.Min():0.0}..{icoWidths.Max():0.0}");
        var icoPositions = icoChips
            .Select(chip => chip.TranslatePoint(new Point(chip.Bounds.Width / 2, chip.Bounds.Height / 2), editor))
            .Where(point => point is not null)
            .Select(point => point!.Value)
            .ToArray();
        Check("size editor has 3 columns",
            icoPositions.Select(point => Math.Round(point.X, 0)).Distinct().Count() == 3);
        Check("size editor has 3 rows",
            icoPositions.Select(point => Math.Round(point.Y, 0)).Distinct().Count() == 3);

        var icoTab = editor.FindControl<Button>("IcoTabButton");
        var pngTab = editor.FindControl<Button>("PngTabButton");
        var allButton = editor.FindControl<Button>("AllSizesButton");
        var saveButton = editor.FindControl<Button>("SaveSizesButton");
        var cancelButton = editor.FindControl<Button>("CancelButton");
        Check("size editor controls present",
            icoTab is not null && pngTab is not null && allButton is not null &&
            saveButton is not null && cancelButton is not null);
        CheckButtonCentered(editor, allButton, "editor All button");
        CheckButtonCentered(editor, cancelButton, "editor Cancel button", snug: true);
        CheckButtonCentered(editor, saveButton, "editor Save button", snug: true);
        Check("size editor starts on ICO tab",
            icoTab is not null && icoTab.Classes.Contains("active") &&
            pngTab is not null && !pngTab.Classes.Contains("active"));

        var chip16 = ChipFor(16);
        var chip48 = ChipFor(48);
        Check("size editor 16 selected in ICO",
            chip16.Classes.Contains("selected") && !chip16.Classes.Contains("soft"));

        Click(editor, chip16);
        Check("size editor click removes ICO 16",
            !editorVm.SelectedIcoSizes.Contains(16) && !chip16.Classes.Contains("selected"));
        Click(editor, chip48);
        Check("size editor shared chip becomes PNG",
            !editorVm.SelectedIcoSizes.Contains(48) && editorVm.SelectedPngSizes.Contains(48) &&
            chip48.Classes.Contains("soft") && !chip48.Classes.Contains("selected"));

        Click(editor, pngTab!);
        Check("size editor PNG tab active",
            editorVm.IsPngTab && pngTab!.Classes.Contains("active") &&
            icoTab is not null && !icoTab.Classes.Contains("active"));
        var pngChips = Chips();
        Check("size editor PNG chip count", pngChips.Count == 9, pngChips.Count.ToString());
        Check("size editor PNG shows 512/1024", pngChips.Any(chip =>
            chip.DataContext is SizeEditorItemViewModel item && item.Value == 512) &&
            pngChips.Any(chip => chip.DataContext is SizeEditorItemViewModel item && item.Value == 1024));
        var chip512 = ChipFor(512);
        Check("size editor 512 selected in PNG",
            chip512.Classes.Contains("selected") && !chip512.Classes.Contains("soft"));
        Click(editor, chip512);
        Check("size editor toggles PNG 512 off", !editorVm.SelectedPngSizes.Contains(512));
        Click(editor, chip512);
        Check("size editor toggles PNG 512 on", editorVm.SelectedPngSizes.Contains(512));

        Click(editor, allButton!);
        Check("size editor All selects all PNG sizes",
            string.Join(",", editorVm.SelectedPngSizes) == "16,24,32,48,64,128,256,512,1024",
            string.Join(",", editorVm.SelectedPngSizes));

        Click(editor, icoTab!);
        Check("size editor back to ICO tab",
            editorVm.IsIcoTab && icoTab!.Classes.Contains("active") && !pngTab!.Classes.Contains("active"));
        Check("size editor ICO tab stays filtered", Chips().Count == 7 &&
            Chips().All(chip => chip.DataContext is SizeEditorItemViewModel item && item.Value <= 256));
        Check("size editor hidden PNG sizes retained", editorVm.SelectedPngSizes.Count == 9,
            editorVm.SelectedPngSizes.Count.ToString());
        Click(editor, pngTab!);
        var chip512Again = ChipFor(512);
        Check("size editor PNG sizes restored", Chips().Count == 9 && chip512Again.Classes.Contains("selected"));
        Click(editor, icoTab!);

        Click(editor, saveButton!);
        Check("size editor Save confirms and closes", editor.Confirmed && !editor.IsVisible);

        var cancelVm = new SizeEditorViewModel(new[] { 256 }, new[] { 256 });
        var cancelEditor = new SizeEditorWindow
        {
            DataContext = cancelVm,
            RequestedThemeVariant = ThemeVariant.Light
        };
        cancelEditor.Show();
        Pump();
        var cancelDialogButton = cancelEditor.FindControl<Button>("CancelButton");
        Click(cancelEditor, cancelDialogButton!);
        Check("size editor Cancel discards and closes", !cancelEditor.Confirmed && !cancelEditor.IsVisible);
    }

    private static void CheckCardBorders(Window window, string label)
    {
        var cards = window.GetVisualDescendants().OfType<Border>()
            .Where(border => border.Classes.Contains("card") && border.IsVisible)
            .ToList();
        var ok = cards.Count > 0 && cards.All(card =>
            card.CornerRadius.TopLeft == 10 && card.CornerRadius.TopRight == 10 &&
            card.CornerRadius.BottomLeft == 10 && card.CornerRadius.BottomRight == 10 &&
            card.Padding.Left == 16 && card.Padding.Right == 16 &&
            card.Padding.Top == 12 && card.Padding.Bottom == 12);
        Check(label + " cards use radius 10 and padding 16,12", ok,
            string.Join("; ", cards.Select(card => $"{card.CornerRadius.TopLeft:0}/{card.Padding}")));
    }

    private static void CheckButtonCentered(Window window, Button? button, string label, bool snug = false)
    {
        if (button?.Content is not Control content)
        {
            Check(label + " content centered", false, "missing button or custom content");
            return;
        }

        var center = content.TranslatePoint(new Point(content.Bounds.Width / 2, content.Bounds.Height / 2), button);
        var dx = center is null ? double.NaN : Math.Abs(center.Value.X - button.Bounds.Width / 2);
        var dy = center is null ? double.NaN : Math.Abs(center.Value.Y - button.Bounds.Height / 2);

        var icon = content.GetVisualDescendants().OfType<ShapePath>()
            .FirstOrDefault(path => path.Classes.Contains("buttonIcon"));
        var text = content.GetVisualDescendants().OfType<TextBlock>()
            .FirstOrDefault(block => !string.IsNullOrWhiteSpace(block.Text));
        var iconTextDy = 0.0;
        if (icon is not null && text is not null)
        {
            var iconCenter = icon.TranslatePoint(new Point(icon.Bounds.Width / 2, icon.Bounds.Height / 2), button);
            var textCenter = text.TranslatePoint(new Point(text.Bounds.Width / 2, text.Bounds.Height / 2), button);
            if (iconCenter is not null && textCenter is not null)
                iconTextDy = Math.Abs(iconCenter.Value.Y - textCenter.Value.Y);
            else
                iconTextDy = double.NaN;
        }

        var widthExtra = button.Bounds.Width - content.Bounds.Width;
        var ok = dx <= 1.0 && dy <= 1.0 && iconTextDy <= 1.0 && (!snug || widthExtra <= 40.0);
        Check(label + " content centered", ok,
            $"dx={dx:0.0} dy={dy:0.0} iconTextDy={iconTextDy:0.0} widthExtra={widthExtra:0.0}");
    }

    private static void CheckSidebarFits(MainWindow window, ScrollViewer? sidebar, string state)
    {
        if (sidebar?.Content is not StackPanel content || content.Children.Count == 0)
        {
            Check($"sidebar fits at minimum size ({state})", false, sidebar is null ? "missing" : "no content");
            return;
        }

        var contentBottom = content.Children[^1].Bounds.Bottom;
        var visibleScrollBars = sidebar.GetVisualDescendants().OfType<ScrollBar>().Count(bar => bar.IsVisible);
        var ok = sidebar.VerticalScrollBarVisibility == ScrollBarVisibility.Disabled &&
                 visibleScrollBars == 0 &&
                 contentBottom <= sidebar.Bounds.Height + 0.5;
        Check($"sidebar fits at minimum size ({state})", ok,
            $"{window.Width:0}x{window.Height:0} content={contentBottom:0.0} viewport={sidebar.Bounds.Height:0.0} scrollbars={visibleScrollBars}");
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
        var window = new MainWindow { RequestedThemeVariant = variant, Width = 800, Height = 580 };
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
        var path = Path.Combine(WorkDir, file);
        frame?.Save(path, PngBitmapEncoderOptions.Default);
        Console.WriteLine($"{file}: {frame?.PixelSize} -> {path}");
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
        Check("trim checkbox present in settings",
            settings.GetVisualDescendants().OfType<CheckBox>().Any(box =>
                Equals(box.Content, ((MainWindowViewModel)main.DataContext!).TrimTransparentMarginsTitle)));
        if (variant == ThemeVariant.Light)
        {
            var settingsFrame = settings.FindControl<Border>("SettingsWindowFrame");
            Check("settings frame corner radius 8", settingsFrame?.CornerRadius.TopLeft == 8,
                settingsFrame?.CornerRadius.ToString() ?? "missing");
            var settingsCancel = settings.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(button => button.Classes.Contains("secondary"));
            var settingsSave = settings.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(button => button.Classes.Contains("primary"));
            CheckButtonCentered(settings, settingsCancel, "settings Cancel button", snug: true);
            CheckButtonCentered(settings, settingsSave, "settings Save button", snug: true);

            var vm = (MainWindowViewModel)main.DataContext!;
            var aboutPanel = settings.FindControl<Border>("AboutPanel");
            var appPane = settings.FindControl<Border>("AboutApplicationPane");
            var creatorPane = settings.FindControl<Border>("AboutCreatorPane");
            var separator = settings.FindControl<Border>("AboutSeparator");
            Check("settings about panel card style",
                aboutPanel is not null && aboutPanel.CornerRadius.TopLeft == 10 &&
                aboutPanel.BorderThickness == new Thickness(1) &&
                appPane is not null && appPane.Padding == new Thickness(16) &&
                creatorPane is not null && creatorPane.Padding == new Thickness(16),
                aboutPanel is null ? "missing panel" : $"{aboutPanel.CornerRadius} / {appPane?.Padding} / {creatorPane?.Padding}");
            Check("settings about stacked vertical separator",
                separator is not null && separator.Bounds.Height <= 1.01 &&
                separator.Bounds.Width > 200 &&
                aboutPanel is not null && separator.TranslatePoint(new Point(0, 0), aboutPanel) is not null,
                separator is null ? "missing separator" : $"{separator.Bounds.Width:0}x{separator.Bounds.Height:0}");

            var aboutTexts = settings.GetVisualDescendants().OfType<TextBlock>()
                .Select(text => text.Text ?? string.Empty).ToArray();
            Check("settings about separate version and build fields",
                aboutTexts.Contains(vm.AboutVersionLabel) && aboutTexts.Contains(vm.AboutVersionValue) &&
                aboutTexts.Contains(vm.AboutBuildLabel) && aboutTexts.Contains(vm.AboutBuildValue) &&
                !aboutTexts.Any(text => text == vm.BuildVersionText),
                string.Join(" | ", aboutTexts.Where(text => text.Contains("WERSJA") || text.Contains("VERSION") ||
                    text.Contains("BUILD") || text == vm.AboutVersionValue || text == vm.AboutBuildValue)));
            Check("settings about shows creator BARTKU.EU and copyright",
                aboutTexts.Contains(vm.AboutCreatorLabel) && aboutTexts.Contains(vm.AboutCreatorName) &&
                aboutTexts.Contains(vm.CopyrightText) &&
                aboutTexts.Contains(vm.AboutTagline) && aboutTexts.Contains(vm.AboutDescription),
                string.Join(" | ", aboutTexts.Where(text => text.Contains("BARTKU") || text.Contains("TWÓRCA") ||
                    text.Contains("CREATOR") || text.Contains("©"))));

            var websiteButton = settings.FindControl<Button>("AboutWebsiteButton");
            var githubButton = settings.FindControl<Button>("AboutGitHubButton");
            var aboutLinkButtons = settings.GetVisualDescendants().OfType<Button>()
                .Where(button => button.Classes.Contains("aboutLink")).ToList();
            Check("settings about active links present with icons and labels",
                websiteButton is not null && githubButton is not null && aboutLinkButtons.Count == 2 &&
                websiteButton.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == vm.AboutWebsiteLabel) &&
                websiteButton.GetVisualDescendants().OfType<ShapePath>().Count() >= 2 &&
                githubButton.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == vm.AboutGitHubLabel) &&
                githubButton.GetVisualDescendants().OfType<ShapePath>().Count() >= 2,
                string.Join(" | ", aboutLinkButtons.Select(button => button.Name)));
            Check("settings about links have tooltip and accessible name",
                websiteButton is not null && githubButton is not null &&
                Equals(ToolTip.GetTip(websiteButton!), vm.WebsiteUrl) &&
                Equals(ToolTip.GetTip(githubButton!), vm.GitHubUrl) &&
                AutomationProperties.GetName(websiteButton) == vm.AboutWebsiteAccessibleName &&
                AutomationProperties.GetName(githubButton) == vm.AboutGitHubAccessibleName,
                $"{ToolTip.GetTip(websiteButton!)} / {AutomationProperties.GetName(websiteButton!)} / {ToolTip.GetTip(githubButton!)} / {AutomationProperties.GetName(githubButton!)}");
            Check("settings about active links have focus style",
                websiteButton is not null && githubButton is not null &&
                websiteButton.Classes.Contains("aboutLink") && githubButton.Classes.Contains("aboutLink"));

            var facebookSlot = settings.FindControl<Grid>("AboutFacebookSlot");
            var xSlot = settings.FindControl<Grid>("AboutXSlot");
            Check("settings about inactive Facebook and X slots",
                facebookSlot is not null && xSlot is not null &&
                facebookSlot.GetVisualDescendants().OfType<Rectangle>().Any(rect =>
                    rect.StrokeDashArray is { Count: > 0 }) &&
                xSlot.GetVisualDescendants().OfType<Rectangle>().Any(rect =>
                    rect.StrokeDashArray is { Count: > 0 }) &&
                facebookSlot.GetVisualDescendants().OfType<TextBlock>().Any(text =>
                    text.Text == vm.AboutFacebookLabel) &&
                xSlot.GetVisualDescendants().OfType<TextBlock>().Any(text =>
                    text.Text == vm.AboutXLabel) &&
                facebookSlot.GetVisualDescendants().OfType<TextBlock>().Any(text =>
                    text.Text == vm.AboutComingSoon) &&
                xSlot.GetVisualDescendants().OfType<TextBlock>().Any(text =>
                    text.Text == vm.AboutComingSoon),
                $"{facebookSlot is not null}/{xSlot is not null}");

            Check("settings about has no old placeholder branding",
                !aboutTexts.Any(text => text.Contains("Bartku Software") || text.Contains("BARTKU DEV STUDIO")),
                string.Join(" | ", aboutTexts.Where(text => text.Contains("Bartku") || text.Contains("STUDIO"))));
            var scrollViewer = settings.GetVisualDescendants().OfType<ScrollViewer>()
                .FirstOrDefault(viewer => viewer.VerticalScrollBarVisibility == ScrollBarVisibility.Auto);
            Check("settings about panel can scroll instead of clipping",
                scrollViewer is not null && aboutPanel is not null &&
                scrollViewer.Extent.Height >= aboutPanel.Bounds.Height &&
                aboutPanel.Bounds.Height > 300,
                scrollViewer is null ? "missing scroll viewer"
                    : $"extent={scrollViewer.Extent.Height:0} viewport={scrollViewer.Viewport.Height:0} panel={aboutPanel?.Bounds.Height:0}");
        }
        Thread.Sleep(50);
        Pump();

        Save(settings, file);
        settings.Close();
        main.Close();
        Pump();
    }

    private static void CaptureSizeEditor(ThemeVariant variant, string file)
    {
        var editorVm = new SizeEditorViewModel(
            new[] { 16, 32, 48, 256 },
            new[] { 16, 32, 48, 64, 128, 256, 512, 1024 });
        var editor = new SizeEditorWindow
        {
            DataContext = editorVm,
            RequestedThemeVariant = variant
        };
        editor.Show();
        Pump();
        Thread.Sleep(60);
        Pump();

        Save(editor, file);
        editor.Close();
        Pump();
    }

    private static void CapturePreview(ThemeVariant variant, string file)
    {
        var previewViewModel = new SizePreviewViewModel(
            SingleSample,
            new[] { 16, 32, 48, 256 },
            new[] { 32, 64, 256, 512 },
            preserveAlpha: true,
            trimTransparentMargins: false);
        var preview = new SizePreviewWindow
        {
            DataContext = previewViewModel,
            RequestedThemeVariant = variant
        };
        preview.Show();
        Pump();
        Wait(previewViewModel.LoadAsync());
        WaitUntil(() => previewViewModel.ShowItems || previewViewModel.HasError);
        Thread.Sleep(80);
        Pump();

        Check("preview window rendered items", previewViewModel.ShowItems && previewViewModel.Items.All(item => item.Image is not null));
        if (variant == ThemeVariant.Light)
        {
            var previewFrame = preview.FindControl<Border>("PreviewWindowFrame");
            Check("preview window frame corner radius 8", previewFrame?.CornerRadius.TopLeft == 8,
                previewFrame?.CornerRadius.ToString() ?? "missing");
            CheckCardBorders(preview, "preview window");
        }
        Save(preview, file);
        preview.Close();
        Pump();
        previewViewModel.Dispose();
    }

    private static void Save(Window window, string file)
    {
        var path = Path.Combine(OutDir, file);
        var frame = window.CaptureRenderedFrame();
        if (frame is null)
        {
            Console.WriteLine("BRAK KLATKI: " + file);
            _failures++;
            return;
        }

        frame.Save(path, PngBitmapEncoderOptions.Default);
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

    private static void WaitUntil(Func<bool> condition, int timeoutMs = 10000)
    {
        var started = Environment.TickCount64;
        while (!condition() && Environment.TickCount64 - started < timeoutMs)
        {
            Pump();
            Thread.Sleep(10);
        }

        Pump();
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
