#if WINDOWS
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DrSounds.WFC
{
    /// <summary>
    /// Fades a picture of a menu that closes, as Windows does with its own menus, so that the menu itself closes at once
    /// and its command does not wait.
    /// </summary>
    /// <remarks>
    /// The window with the picture belongs to a thread of its own. Otherwise it would stay on the screen while the command
    /// of the menu keeps the application busy.
    /// </remarks>
    internal static class WFCMenuFadeOut
    {
        private const string WindowName = "WFC menu fade";
        private const int FrameInterval = 10;
        /// <summary>How long the menu waits at most for its picture, in milliseconds.</summary>
        private const int StartTimeout = 100;

        /// <summary>Shows the picture on top of the menu, and fades it.</summary>
        /// <param name="menu">The menu, which is still visible.</param>
        /// <param name="duration">The milliseconds for a menu that is opaque.</param>
        public static void Start(ToolStripDropDown menu, int duration)
        {
            double opacity = menu.Opacity;
            if (opacity <= 0 || !GetWindowRect(menu.Handle, out RECT bounds))
                return;
            SIZE size = new() { Width = bounds.Right - bounds.Left, Height = bounds.Bottom - bounds.Top };
            if (size.Width <= 0 || size.Height <= 0)
                return;
            menu.Update();
            nint bitmap = Capture(menu.Handle, size);
            if (bitmap == 0)
                return;

            // Not disposed, because the thread may set it after the timeout.
            ManualResetEventSlim shown = new();
            Thread thread = new(() => Run(bitmap, new POINT { X = bounds.Left, Y = bounds.Top }, size, opacity, duration, shown))
            {
                IsBackground = true,
                Name = WindowName
            };
            thread.Start();
            shown.Wait(StartTimeout);
        }

        /// <summary>Copies the content of a window, also where other windows cover it.</summary>
        private static nint Capture(nint window, SIZE size)
        {
            nint source = GetWindowDC(window);
            if (source == 0)
                return 0;
            // A window with right-to-left layout is mirrored, but its picture must not be.
            _ = SetLayout(source, 0);
            nint target = CreateCompatibleDC(source);
            nint bitmap = CreateCompatibleBitmap(source, size.Width, size.Height);
            nint previous = SelectObject(target, bitmap);
            bool copied = BitBlt(target, 0, 0, size.Width, size.Height, source, 0, 0, SRCCOPY);
            _ = SelectObject(target, previous);
            _ = DeleteDC(target);
            _ = ReleaseDC(window, source);
            if (copied)
                return bitmap;
            _ = DeleteObject(bitmap);
            return 0;
        }

        private static void Run(nint bitmap, POINT location, SIZE size, double opacity, int duration, ManualResetEventSlim shown)
        {
            nint source = CreateCompatibleDC(0);
            nint previous = SelectObject(source, bitmap);
            // The mouse goes through a window that is layered and transparent.
            nint window = CreateWindowExW(
                WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST,
                "Static", WindowName, WS_POPUP, location.X, location.Y, size.Width, size.Height, 0, 0, 0, 0);
            try
            {
                if (window == 0 || !SetOpacity(opacity))
                    return;
                _ = ShowWindow(window, SW_SHOWNOACTIVATE);
                shown.Set();

                long started = Stopwatch.GetTimestamp();
                while (true)
                {
                    while (PeekMessageW(out MSG message, 0, 0, 0, PM_REMOVE))
                        _ = DispatchMessageW(message);
                    Thread.Sleep(FrameInterval);
                    double current = opacity - Stopwatch.GetElapsedTime(started).TotalMilliseconds / duration;
                    if (current <= 0 || !SetOpacity(current))
                        return;
                }
            }
            finally
            {
                shown.Set();
                if (window != 0)
                    _ = DestroyWindow(window);
                _ = SelectObject(source, previous);
                _ = DeleteDC(source);
                _ = DeleteObject(bitmap);
            }

            bool SetOpacity(double value)
            {
                BLENDFUNCTION blend = new() { SourceConstantAlpha = (byte)(value * byte.MaxValue) };
                POINT origin = default;
                return UpdateLayeredWindow(window, 0, location, size, source, origin, 0, blend, ULW_ALPHA);
            }
        }

        #region Windows API

        private const int WS_POPUP = unchecked((int)0x80000000);
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int SW_SHOWNOACTIVATE = 4;
        private const int PM_REMOVE = 1;
        private const int ULW_ALPHA = 2;
        private const int SRCCOPY = 0x00CC0020;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X, Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE
        {
            public int Width, Height;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BLENDFUNCTION
        {
            public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSG
        {
            public nint Window;
            public uint Message;
            public nint WParam, LParam;
            public uint Time;
            public POINT Point;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(nint window, out RECT bounds);

        [DllImport("user32.dll")]
        private static extern nint GetWindowDC(nint window);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(nint window, nint dc);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern nint CreateWindowExW(int exStyle, string className, string? name, int style,
            int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyWindow(nint window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ShowWindow(nint window, int command);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UpdateLayeredWindow(nint window, nint screen, in POINT location, in SIZE size,
            nint source, in POINT origin, int colorKey, in BLENDFUNCTION blend, int flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PeekMessageW(out MSG message, nint window, uint first, uint last, uint remove);

        [DllImport("user32.dll")]
        private static extern nint DispatchMessageW(in MSG message);

        [DllImport("gdi32.dll")]
        private static extern nint CreateCompatibleDC(nint dc);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteDC(nint dc);

        [DllImport("gdi32.dll")]
        private static extern nint CreateCompatibleBitmap(nint dc, int width, int height);

        [DllImport("gdi32.dll")]
        private static extern nint SelectObject(nint dc, nint value);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(nint value);

        [DllImport("gdi32.dll")]
        private static extern uint SetLayout(nint dc, uint layout);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool BitBlt(nint target, int x, int y, int width, int height, nint source, int sourceX,
            int sourceY, int operation);

        #endregion
    }
}
#endif
