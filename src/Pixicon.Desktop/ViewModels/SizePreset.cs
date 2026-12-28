namespace Pixicon.Desktop.ViewModels;

public sealed record SizePreset(
    string Id,
    string LabelKey,
    IReadOnlyList<int> IcoSizes,
    IReadOnlyList<int> PngSizes);

public static class SizePresets
{
    public const string CustomId = "custom";

    public static readonly IReadOnlyList<SizePreset> BuiltIn =
    [
        new("windows-app", "preset.windowsApp",
            [16, 24, 32, 48, 64, 128, 256],
            [16, 24, 32, 48, 64, 128, 256, 512]),
        new("web-favicon", "preset.webFavicon",
            [16, 32, 48],
            [16, 32, 48, 64, 128, 256, 512]),
        new("ico-only", "preset.icoOnly",
            [16, 24, 32, 48, 64, 128, 256],
            []),
        new("png-only", "preset.pngOnly",
            [],
            [16, 24, 32, 48, 64, 128, 256, 512, 1024]),
        new("all-sizes", "preset.allSizes",
            [16, 24, 32, 48, 64, 128, 256],
            [16, 24, 32, 48, 64, 128, 256, 512, 1024])
    ];

    public static string Resolve(IReadOnlyList<int> icoSizes, IReadOnlyList<int> pngSizes)
    {
        var ico = icoSizes.ToHashSet();
        var png = pngSizes.ToHashSet();
        foreach (var preset in BuiltIn)
        {
            if (ico.SetEquals(preset.IcoSizes) && png.SetEquals(preset.PngSizes))
                return preset.Id;
        }

        return CustomId;
    }
}
