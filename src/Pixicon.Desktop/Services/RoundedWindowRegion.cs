using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace Pixicon.Desktop.Services;

/// <summary>
/// Clips the native Windows window shape as well as the Avalonia visual tree.
/// Avalonia's transparent per-pixel window surface is otherwise still hosted
/// by a rectangular HWND, which can leave a square edge/shadow around the UI.
/// </summary>
internal static class RoundedWindowRegion
{
    private const int Error = 0;

    public static void Apply(Window window, double cornerRadius)
    {
        if (!OperatingSystem.IsWindows() || window.TryGetPlatformHandle() is not { } platformHandle)
            return;

        if (!GetWindowRect(platformHandle.Handle, out var bounds))
            return;

        var width = bounds.Right - bounds.Left;
        var height = bounds.Bottom - bounds.Top;
        if (width <= 0 || height <= 0)
            return;

        var diameter = (int)Math.Round(cornerRadius * 2 * window.RenderScaling);
        diameter = Math.Clamp(diameter, 1, Math.Min(width, height));

        var region = CreateRoundRectRgn(0, 0, width + 1, height + 1, diameter, diameter);
        if (region == IntPtr.Zero)
            return;

        // Windows owns the region after a successful call.
        if (SetWindowRgn(platformHandle.Handle, region, true) == Error)
            DeleteObject(region);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, [MarshalAs(UnmanagedType.Bool)] bool redraw);

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr hObject);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
