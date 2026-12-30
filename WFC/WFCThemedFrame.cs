#if WINDOWS
using System.Runtime.InteropServices;

namespace DrSounds.WFC
{
    /// <summary>
    /// Draws the title bar and the borders of a frame with the colors of the visual manager, for
    /// <see cref="WFCFrame.UseThemedFrame"/>.
    /// </summary>
    /// <remarks>
    /// The title bar and the borders stay as large as those of Windows, so that the client area and the layout do not change.
    /// Windows still moves, sizes, and snaps the window, because it asks here only what is under the mouse.
    /// </remarks>
    internal sealed class WFCThemedFrame
    {
        private const int WM_SETTEXT = 0x000C;
        private const int WM_WINDOWPOSCHANGED = 0x0047;
        private const int WM_STYLECHANGED = 0x007D;
        private const int WM_SETICON = 0x0080;
        private const int WM_NCHITTEST = 0x0084;
        private const int WM_NCPAINT = 0x0085;
        private const int WM_NCACTIVATE = 0x0086;
        private const int WM_NCMOUSEMOVE = 0x00A0;
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int WM_NCLBUTTONDBLCLK = 0x00A3;
        // Undocumented: the theme of Windows draws the title bar or the borders outside WM_NCPAINT.
        private const int WM_NCUAHDRAWCAPTION = 0x00AE;
        private const int WM_NCUAHDRAWFRAME = 0x00AF;
        private const int WM_SYSCOMMAND = 0x0112;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_CAPTURECHANGED = 0x0215;
        private const int WM_NCMOUSELEAVE = 0x02A2;
        private const int WM_PRINT = 0x0317;
        private const int PRF_NONCLIENT = 0x0002;

        private const int HTCAPTION = 2;
        private const int HTSYSMENU = 3;
        private const int HTMINBUTTON = 8;
        private const int HTMAXBUTTON = 9;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;
        private const int HTBORDER = 18;
        private const int HTCLOSE = 20;

        private const int SC_MINIMIZE = 0xF020;
        private const int SC_MAXIMIZE = 0xF030;
        private const int SC_CLOSE = 0xF060;
        private const int SC_RESTORE = 0xF120;

        private const int GWL_STYLE = -16;
        private const int GWL_EXSTYLE = -20;
        private const int WS_CAPTION = 0x00C00000;
        private const int WS_HSCROLL = 0x00100000;
        private const int WS_VSCROLL = 0x00200000;
        private const int WS_SYSMENU = 0x00080000;
        private const int WS_THICKFRAME = 0x00040000;
        private const int WS_MINIMIZEBOX = 0x00020000;
        private const int WS_MAXIMIZEBOX = 0x00010000;
        private const int WS_EX_LAYOUTRTL = 0x00400000;

        private const int DWMWA_NCRENDERING_POLICY = 2;
        private const int DWMNCRP_USEWINDOWSTYLE = 0;
        private const int DWMNCRP_DISABLED = 1;

        private const int SWP_FRAMECHANGED_ONLY = 0x0037; // NOSIZE | NOMOVE | NOZORDER | NOACTIVATE | FRAMECHANGED
        private const int TME_LEAVE_NONCLIENT = 0x0012;

        private readonly WFCFrame form;
        private bool enabled;
        private bool active;
        private bool hasRegion;
        /// <summary>The window that the region was made for.</summary>
        private (Size Size, bool Maximized, int Radius) shape;
        private int hot;
        private int pressed;

        public WFCThemedFrame(WFCFrame form) => this.form = form;

        /// <summary>Whether this class draws the frame now.</summary>
        public bool IsEnabled => enabled;

        private static WFCColorTable Colors => WFCVisualManager.Current.ColorTable;

        /// <summary>Starts or stops to draw the frame after a change of the property, the theme, or the window.</summary>
        public void Update()
        {
            if (!form.IsHandleCreated)
                return;
            int style = GetWindowLongW(form.Handle, GWL_STYLE);
            bool enable = form.UseThemedFrame && form.TopLevel && (style & WS_CAPTION) == WS_CAPTION
                && (GetWindowLongW(form.Handle, GWL_EXSTYLE) & WS_EX_LAYOUTRTL) == 0
                && WFCVisualManager.Current.Renderer is WFCToolStripRenderer;
            if (enable != enabled)
            {
                enabled = enable;
                hot = pressed = 0;
                active = ReferenceEquals(Form.ActiveForm, form);
                int policy = enable ? DWMNCRP_DISABLED : DWMNCRP_USEWINDOWSTYLE;
                _ = DwmSetWindowAttribute(form.Handle, DWMWA_NCRENDERING_POLICY, policy, sizeof(int));
                if (!enable)
                    RemoveRegion();
                SetWindowPos(form.Handle, 0, 0, 0, 0, 0, SWP_FRAMECHANGED_ONLY);
            }
            if (!enabled)
                return;
            UpdateRegion();
            Paint();
        }

        /// <summary>Forgets the window, because it is destroyed or created again.</summary>
        public void Reset()
        {
            enabled = hasRegion = false;
            shape = default;
            hot = pressed = 0;
        }

        #region Messages

        /// <summary>Handles a message before Windows Forms.</summary>
        /// <returns>Whether the message is finished.</returns>
        public bool BeforeMessage(ref Message m)
        {
            if (!enabled)
                return false;
            switch (m.Msg)
            {
                case WM_NCPAINT:
                    // Windows draws the scroll bars, if any.
                    if ((GetWindowLongW(form.Handle, GWL_STYLE) & (WS_HSCROLL | WS_VSCROLL)) != 0)
                        return false;
                    Paint();
                    m.Result = 0;
                    return true;
                case WM_NCUAHDRAWCAPTION:
                case WM_NCUAHDRAWFRAME:
                    Paint();
                    m.Result = 0;
                    return true;
                case WM_NCACTIVATE:
                    active = m.WParam != 0;
                    // Tells Windows not to draw the title bar.
                    m.LParam = -1;
                    return false;
                case WM_NCHITTEST:
                    int hit = HitTest(GetPoint(m.LParam));
                    if (hit == 0)
                        return false;
                    m.Result = hit;
                    return true;
                case WM_NCMOUSEMOVE:
                    SetHot(IsButton((int)m.WParam) ? (int)m.WParam : 0);
                    return hot != 0;
                case WM_NCMOUSELEAVE:
                    if (pressed == 0)
                        SetHot(0);
                    return false;
                case WM_NCLBUTTONDOWN or WM_NCLBUTTONDBLCLK when IsButton((int)m.WParam):
                    pressed = hot = (int)m.WParam;
                    SetCapture(form.Handle);
                    Paint();
                    m.Result = 0;
                    return true;
                case WM_MOUSEMOVE when pressed != 0:
                    int target = HitTest(Cursor.Position);
                    SetHot(target == pressed ? target : 0);
                    return true;
                case WM_LBUTTONUP when pressed != 0:
                    int button = HitTest(Cursor.Position) == pressed ? pressed : 0;
                    hot = pressed = 0;
                    ReleaseCapture();
                    Paint();
                    if (button != 0)
                        PostMessageW(form.Handle, WM_SYSCOMMAND, GetSystemCommand(button), 0);
                    return true;
                case WM_CAPTURECHANGED when pressed != 0:
                    hot = pressed = 0;
                    Paint();
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>Handles a message after Windows Forms.</summary>
        public void AfterMessage(ref Message m)
        {
            if (m.Msg == WM_STYLECHANGED)
                Update();
            if (!enabled || !form.IsHandleCreated)
                return;
            switch (m.Msg)
            {
                case WM_WINDOWPOSCHANGED:
                    UpdateRegion();
                    Paint();
                    break;
                case WM_NCPAINT:
                case WM_NCACTIVATE:
                // Windows draws the title bar when these change it.
                case WM_SETTEXT:
                case WM_SETICON:
                    Paint();
                    break;
                case WM_PRINT when (m.LParam & PRF_NONCLIENT) != 0:
                    using (Graphics graphics = Graphics.FromHdc(m.WParam))
                        Draw(graphics);
                    break;
            }
        }

        private static Point GetPoint(nint value) => new((short)(value & 0xFFFF), (short)(value >> 16 & 0xFFFF));

        private static bool IsButton(int hit) => hit is HTMINBUTTON or HTMAXBUTTON or HTCLOSE;

        private nint GetSystemCommand(int button) => button switch
        {
            HTMINBUTTON => SC_MINIMIZE,
            HTMAXBUTTON => IsZoomed(form.Handle) ? SC_RESTORE : SC_MAXIMIZE,
            _ => SC_CLOSE
        };

        private void SetHot(int button)
        {
            if (hot == button)
                return;
            hot = button;
            if (button != 0 && pressed == 0)
            {
                TRACKMOUSEEVENT track = new()
                {
                    Size = Marshal.SizeOf<TRACKMOUSEEVENT>(),
                    Flags = TME_LEAVE_NONCLIENT,
                    Window = form.Handle
                };
                TrackMouseEvent(ref track);
            }
            Paint();
        }

        #endregion

        #region Layout

        /// <summary>Where the parts are, from the top left corner of the window.</summary>
        private sealed class Layout
        {
            public required Size Size { get; init; }
            /// <summary>What is inside the title bar and the borders.</summary>
            public required Rectangle Inside { get; init; }
            public required bool Maximized { get; init; }
            public required bool Sizable { get; init; }
            public required Rectangle Icon { get; init; }
            public required Rectangle Text { get; init; }
            public required IReadOnlyList<(int Hit, Rectangle Bounds, bool Enabled)> Buttons { get; init; }
        }

        private Layout GetLayout()
        {
            GetWindowRect(form.Handle, out RECT window);
            Size size = new(window.Right - window.Left, window.Bottom - window.Top);
            int style = GetWindowLongW(form.Handle, GWL_STYLE);
            RECT frame = default;
            AdjustWindowRectExForDpi(ref frame, style & ~(WS_HSCROLL | WS_VSCROLL), false,
                GetWindowLongW(form.Handle, GWL_EXSTYLE), form.DeviceDpi);
            Rectangle inside = Rectangle.FromLTRB(-frame.Left, -frame.Top, size.Width - frame.Right, size.Height - frame.Bottom);
            int border = inside.Left;
            bool maximized = IsZoomed(form.Handle);
            Rectangle caption = Rectangle.FromLTRB(border, border, inside.Right, inside.Top);

            List<(int, Rectangle, bool)> buttons = [];
            int right = caption.Right;
            if ((style & WS_SYSMENU) != 0)
            {
                int width = Scale(30);
                int top = maximized ? border : border / 2;
                int height = inside.Top - top - Scale(3);
                Add(HTCLOSE, true);
                if ((style & (WS_MINIMIZEBOX | WS_MAXIMIZEBOX)) != 0)
                {
                    Add(HTMAXBUTTON, (style & WS_MAXIMIZEBOX) != 0);
                    Add(HTMINBUTTON, (style & WS_MINIMIZEBOX) != 0);
                }

                void Add(int hit, bool isEnabled)
                {
                    right -= width;
                    buttons.Add((hit, new Rectangle(right, top, width, height), isEnabled));
                }
            }

            Rectangle icon = Rectangle.Empty;
            int left = caption.Left + Scale(2);
            if (form.ShowIcon && (style & WS_SYSMENU) != 0)
            {
                int length = Scale(16);
                icon = new Rectangle(left, caption.Top + (caption.Height - length) / 2, length, length);
                left = icon.Right + Scale(5);
            }
            return new Layout
            {
                Size = size,
                Inside = inside,
                Maximized = maximized,
                Sizable = (style & WS_THICKFRAME) != 0 && !maximized,
                Icon = icon,
                Text = Rectangle.FromLTRB(left, caption.Top, Math.Max(left, right - Scale(4)), caption.Bottom),
                Buttons = buttons
            };
        }

        private int Scale(int value) => form.LogicalToDeviceUnits(value);

        /// <summary>Finds what is at a point on the screen.</summary>
        /// <returns>A value for <c>WM_NCHITTEST</c>, or 0 inside the frame.</returns>
        private int HitTest(Point screen)
        {
            GetWindowRect(form.Handle, out RECT window);
            Point point = new(screen.X - window.Left, screen.Y - window.Top);
            Layout layout = GetLayout();
            Rectangle inside = layout.Inside;
            if (inside.Contains(point))
                return 0;
            foreach ((int hit, Rectangle bounds, bool isEnabled) in layout.Buttons)
            {
                if (isEnabled && bounds.Contains(point))
                    return hit;
            }
            if (layout.Sizable)
            {
                int border = inside.Left;
                int corner = Math.Max(2 * border, Scale(16));
                bool onLeft = point.X < border;
                bool onRight = point.X >= inside.Right;
                bool onTop = point.Y < border;
                bool onBottom = point.Y >= inside.Bottom;
                if (onLeft || onRight || onTop || onBottom)
                {
                    bool nearLeft = point.X < corner;
                    bool nearRight = point.X >= layout.Size.Width - corner;
                    bool nearTop = point.Y < corner;
                    bool nearBottom = point.Y >= layout.Size.Height - corner;
                    return nearTop && nearLeft ? HTTOPLEFT
                        : nearTop && nearRight ? HTTOPRIGHT
                        : nearBottom && nearLeft ? HTBOTTOMLEFT
                        : nearBottom && nearRight ? HTBOTTOMRIGHT
                        : onLeft ? HTLEFT
                        : onRight ? HTRIGHT
                        : onTop ? HTTOP
                        : HTBOTTOM;
                }
            }
            if (layout.Icon.Contains(point))
                return HTSYSMENU;
            return point.Y < inside.Top ? HTCAPTION : HTBORDER;
        }

        /// <summary>Gives the window its rounded corners, unless the application gave it a shape.</summary>
        private void UpdateRegion()
        {
            if (IsIconic(form.Handle))
                return;
            if (form.Region is not null)
            {
                // The region of the application has replaced ours.
                hasRegion = false;
                shape = default;
                return;
            }
            Layout layout = GetLayout();
            int radius = layout.Maximized ? 0 : Scale(Math.Max(0, Colors.FrameCornerRadius));
            if (hasRegion && shape == (layout.Size, layout.Maximized, radius))
                return;
            // Before the call, which sends WM_WINDOWPOSCHANGED.
            shape = (layout.Size, layout.Maximized, radius);
            hasRegion = true;
            // The window owns the region from now on.
            _ = SetWindowRgn(form.Handle, CreateRegion(layout, radius), IsWindowVisible(form.Handle));
        }

        private void RemoveRegion()
        {
            if (!hasRegion)
                return;
            hasRegion = false;
            shape = default;
            _ = SetWindowRgn(form.Handle, 0, IsWindowVisible(form.Handle));
        }

        private static nint CreateRegion(Layout layout, int radius)
        {
            Size size = layout.Size;
            if (layout.Maximized)
            {
                // The borders of a maximized window are outside the screen, perhaps on the one next to it.
                int border = layout.Inside.Left;
                return CreateRectRgn(border, border, size.Width - border, size.Height - border);
            }
            return radius == 0
                ? CreateRectRgn(0, 0, size.Width, size.Height)
                : CreateRoundRectRgn(0, 0, size.Width + 1, size.Height + 1, 2 * radius, 2 * radius);
        }

        #endregion

        #region Drawing

        private void Paint()
        {
            if (!IsWindowVisible(form.Handle) || IsIconic(form.Handle))
                return;
            nint dc = GetWindowDC(form.Handle);
            if (dc == 0)
                return;
            try
            {
                using Graphics graphics = Graphics.FromHdc(dc);
                Draw(graphics);
            }
            finally
            {
                _ = ReleaseDC(form.Handle, dc);
            }
        }

        private void Draw(Graphics graphics)
        {
            Layout layout = GetLayout();
            Rectangle inside = layout.Inside;
            Size size = layout.Size;
            if (size.Width <= 0 || inside.Top <= 0)
                return;
            WFCColorTable colors = Colors;

            DrawPart(graphics, layout, new Rectangle(0, 0, size.Width, inside.Top), colors, hasCaption: true);
            DrawPart(graphics, layout, Rectangle.FromLTRB(0, inside.Top, inside.Left, inside.Bottom), colors);
            DrawPart(graphics, layout, Rectangle.FromLTRB(inside.Right, inside.Top, size.Width, inside.Bottom), colors);
            DrawPart(graphics, layout, Rectangle.FromLTRB(0, inside.Bottom, size.Width, size.Height), colors);
        }

        /// <summary>Draws the title bar or a border in memory first, so that it does not flicker.</summary>
        private void DrawPart(Graphics graphics, Layout layout, Rectangle bounds, WFCColorTable colors, bool hasCaption = false)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;
            using BufferedGraphics buffer = BufferedGraphicsManager.Current.Allocate(graphics, bounds);
            DrawBackground(buffer.Graphics, layout, bounds, colors);
            if (hasCaption)
                DrawCaption(buffer.Graphics, layout, colors);
            DrawBorder(buffer.Graphics, layout, bounds.Location, colors);
            buffer.Render(graphics);
        }

        /// <summary>Fills a part of the frame, so that its gradient continues that of the menu bar.</summary>
        private static void DrawBackground(Graphics graphics, Layout layout, Rectangle bounds, WFCColorTable colors)
        {
            Rectangle inside = layout.Inside;
            Color begin = colors.FrameGradientBegin;
            Color end = colors.FrameGradientEnd;
            WFCDrawing.Fill(graphics, Rectangle.FromLTRB(bounds.Left, bounds.Top, Math.Min(bounds.Right, inside.Left),
                bounds.Bottom), begin, begin);
            if (bounds.Left < inside.Left && bounds.Right > inside.Right)
                WFCDrawing.Fill(graphics, new Rectangle(inside.Left, bounds.Top, inside.Width, bounds.Height), begin, end,
                    horizontal: true);
            WFCDrawing.Fill(graphics, Rectangle.FromLTRB(Math.Max(bounds.Left, inside.Right), bounds.Top, bounds.Right,
                bounds.Bottom), end, end);
        }

        /// <summary>Draws the outer line with the shape of the window.</summary>
        /// <param name="graphics">The part in memory.</param>
        /// <param name="layout">The layout of the window.</param>
        /// <param name="origin">The top left corner of the part, which GDI does not know.</param>
        /// <param name="colors">The colors.</param>
        private void DrawBorder(Graphics graphics, Layout layout, Point origin, WFCColorTable colors)
        {
            if (layout.Maximized || !hasRegion)
                return;
            nint region = CreateRegion(layout, shape.Radius);
            _ = OffsetRgn(region, -origin.X, -origin.Y);
            nint brush = CreateSolidBrush(ColorTranslator.ToWin32(active ? colors.FrameBorder : colors.InactiveFrameBorder));
            nint dc = graphics.GetHdc();
            try
            {
                int width = Scale(1);
                _ = FrameRgn(dc, region, brush, width, width);
            }
            finally
            {
                graphics.ReleaseHdc(dc);
                DeleteObject(brush);
                DeleteObject(region);
            }
        }

        private void DrawCaption(Graphics graphics, Layout layout, WFCColorTable colors)
        {
            if (!layout.Icon.IsEmpty && form.Icon is { } formIcon)
            {
                using Icon icon = new(formIcon, layout.Icon.Size);
                graphics.DrawIcon(icon, layout.Icon);
            }

            Color color = active ? colors.FrameText : colors.InactiveFrameText;
            if (layout.Text.Width > 0 && SystemFonts.CaptionFont is { } systemFont)
            {
                using (systemFont)
                using (Font font = new(systemFont.FontFamily, systemFont.SizeInPoints * form.DeviceDpi / graphics.DpiY, systemFont.Style))
                {
                    TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                    if (form.RightToLeft == RightToLeft.Yes)
                        flags |= TextFormatFlags.Right | TextFormatFlags.RightToLeft;
                    TextRenderer.DrawText(graphics, form.Text, font, layout.Text, color, flags);
                }
            }

            foreach ((int hit, Rectangle bounds, bool isEnabled) in layout.Buttons)
            {
                Color symbol = !isEnabled ? colors.InactiveFrameText
                    : hit == hot ? WFCVisualManager.Current.OnDrawCaptionButton(graphics, bounds, hit == pressed)
                    : color;
                DrawSymbol(graphics, hit, bounds, symbol, layout.Maximized);
            }
        }

        private void DrawSymbol(Graphics graphics, int hit, Rectangle bounds, Color color, bool maximized)
        {
            int length = Scale(9);
            int x = bounds.X + (bounds.Width - length) / 2;
            int y = bounds.Y + (bounds.Height - length) / 2;
            using Pen pen = new(color, Scale(1));
            switch (hit)
            {
                case HTMINBUTTON:
                    graphics.DrawLine(pen, x, y + length / 2, x + length, y + length / 2);
                    break;
                case HTMAXBUTTON when maximized:
                    int offset = Scale(2);
                    graphics.DrawRectangle(pen, x, y + offset, length - offset, length - offset);
                    graphics.DrawLines(pen, [new Point(x + offset, y + offset), new Point(x + offset, y),
                        new Point(x + length, y), new Point(x + length, y + length - offset),
                        new Point(x + length - offset, y + length - offset)]);
                    break;
                case HTMAXBUTTON:
                    graphics.DrawRectangle(pen, x, y, length, length);
                    break;
                default:
                    SmoothingMode smoothing = graphics.SmoothingMode;
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (Pen cross = new(color, 1.4f * Scale(1)))
                    {
                        graphics.DrawLine(cross, x, y, x + length, y + length);
                        graphics.DrawLine(cross, x + length, y, x, y + length);
                    }
                    graphics.SmoothingMode = smoothing;
                    break;
            }
        }

        #endregion

        #region Windows

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TRACKMOUSEEVENT
        {
            public int Size;
            public int Flags;
            public nint Window;
            public int HoverTime;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(nint window, int attribute, in int value, int size);

        [DllImport("user32.dll")]
        private static extern int GetWindowLongW(nint window, int index);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, int flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(nint window, out RECT bounds);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AdjustWindowRectExForDpi(ref RECT bounds, int style,
            [MarshalAs(UnmanagedType.Bool)] bool menu, int exStyle, int dpi);

        [DllImport("user32.dll")]
        private static extern int SetWindowRgn(nint window, nint region, [MarshalAs(UnmanagedType.Bool)] bool redraw);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(nint window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(nint window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsZoomed(nint window);

        [DllImport("user32.dll")]
        private static extern nint GetWindowDC(nint window);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(nint window, nint dc);

        [DllImport("user32.dll")]
        private static extern nint SetCapture(nint window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PostMessageW(nint window, int message, nint wParam, nint lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT track);

        [DllImport("gdi32.dll")]
        private static extern nint CreateRectRgn(int left, int top, int right, int bottom);

        [DllImport("gdi32.dll")]
        private static extern nint CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);

        [DllImport("gdi32.dll")]
        private static extern int OffsetRgn(nint region, int x, int y);

        [DllImport("gdi32.dll")]
        private static extern nint CreateSolidBrush(int color);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FrameRgn(nint dc, nint region, nint brush, int width, int height);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(nint value);

        #endregion
    }
}
#endif
