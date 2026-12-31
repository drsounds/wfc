namespace DrSounds.WFC
{
    /// <summary>
    /// Draws the menus, toolbars, status bars, and dockable panes of the application, like the MFC
    /// <c>CMFCVisualManager</c> class. This class itself is the default look of Windows Forms; the classes that
    /// derive from it look like versions of Office, Visual Studio, and Windows.
    /// </summary>
    /// <remarks>
    /// <para>Call <see cref="SetDefaultManager{TManager}"/>, usually in <see cref="WFCApp.InitInstance"/>, and again at any time
    /// to change the look. It applies to all windows of the thread, including the ordinary <see cref="MenuStrip"/>,
    /// <see cref="ToolStrip"/>, and <see cref="ContextMenuStrip"/> controls whose <see cref="ToolStrip.RenderMode"/> is
    /// <see cref="ToolStripRenderMode.ManagerRenderMode"/>, which is the default.</para>
    /// <para>For a look of your own, derive from this class and override <see cref="CreateColorTable"/> and
    /// <see cref="CreateRenderer"/>, or the methods that draw a part.</para>
    /// <para>While Windows has a high-contrast theme, the default look is used.</para>
    /// </remarks>
    public class WFCVisualManager
    {
        // ToolStripManager.Renderer belongs to the thread too.
        [ThreadStatic]
        private static WFCVisualManager? instance;
        [ThreadStatic]
        private static WFCVisualManager? standard;
        /// <summary>The renderer that this class has set, and the one that it replaced.</summary>
        [ThreadStatic]
        private static ToolStripRenderer? installed;
        [ThreadStatic]
        private static ToolStripRenderer? replaced;
        [ThreadStatic]
        private static WFCSkin? skin;

        /// <summary>The skin that the color table and the renderer were created for.</summary>
        private WFCSkin? createdSkin;
        private WFCColorTable? colorTable;
        private ToolStripRenderer? renderer;
        private bool rendererCreated;

        /// <summary>Gets the visual manager of the application, like <c>CMFCVisualManager::GetInstance</c>.</summary>
        /// <returns>The manager that was set last, or one with the default look.</returns>
        public static WFCVisualManager GetInstance() => instance ?? Standard;

        /// <summary>Changes the look of the application, like <c>CMFCVisualManager::SetDefaultManager</c>.</summary>
        /// <typeparam name="TManager">The class of the visual manager.</typeparam>
        public static void SetDefaultManager<TManager>() where TManager : WFCVisualManager, new() =>
            SetDefaultManager(new TManager());

        /// <summary>Changes the look of the application, like <c>CMFCVisualManager::SetDefaultManager</c>.</summary>
        /// <param name="manager">The visual manager, or null for the default look.</param>
        public static void SetDefaultManager(WFCVisualManager? manager)
        {
            instance = manager;
            Apply();
            NotifyFrames();
        }

        internal static void NotifyFrames()
        {
            HashSet<Form> styled = [];
            foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (form.InvokeRequired)
                    continue;
                if (styled.Add(form))
                    WFCVisualStyle.ApplyToWindow(form);
                foreach (Form child in form.MdiChildren)
                    if (styled.Add(child))
                        WFCVisualStyle.ApplyToWindow(child);
                if (form is WFCFrame frame)
                    frame.NotifyChangeVisualManager();
            }
        }

        /// <summary>
        /// Recolors the theme with a tint and an accent, and any theme that is set later. This does not exist in MFC.
        /// </summary>
        /// <param name="value">The colors, or null for those of the theme.</param>
        /// <remarks>
        /// <para><see cref="WFCFrame.ShowSkinDialog"/> lets the user choose the colors and saves them.</para>
        /// <para>A theme with a renderer of its own in <see cref="CreateRenderer"/> gets the colors if the renderer uses
        /// <see cref="ColorTable"/>. While Windows has a high-contrast theme, the skin is not used.</para>
        /// </remarks>
        public static void SetSkin(WFCSkin? value)
        {
            if (value is { IsEmpty: true })
                value = null;
            if (value == skin)
                return;
            skin = value;
            Apply();
            NotifyFrames();
        }

        /// <summary>Gets the tint and the accent of the application.</summary>
        /// <returns>The skin, or null for the colors of the theme.</returns>
        public static WFCSkin? GetSkin() => skin;

        /// <summary>Gets the skin that is drawn, which is none with high contrast.</summary>
        internal static WFCSkin? CurrentSkin => SystemInformation.HighContrast ? null : skin;

        /// <summary>Redraws all windows, like <c>CMFCVisualManager::RedrawAll</c>.</summary>
        public static void RedrawAll()
        {
            foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (form.InvokeRequired)
                    continue;
                form.Invalidate(true);
#if !WINDOWS
                Invalidate(form.Controls);
#endif
            }
        }

#if !WINDOWS
        /// <summary>Redraws controls in controls, which Majorsilence.Forms leaves out.</summary>
        private static void Invalidate(Control.ControlCollection controls)
        {
            foreach (Control control in controls)
            {
                control.Invalidate();
                Invalidate(control.Controls);
            }
        }
#endif

        /// <summary>Gets the manager that draws, which is the default one with high contrast.</summary>
        internal static WFCVisualManager Current => SystemInformation.HighContrast ? Standard : GetInstance();

        private static WFCVisualManager Standard => standard ??= new WFCVisualManager();

        /// <summary>Gives the current renderer to all menus and toolbars, and redraws them.</summary>
        internal static void Apply()
        {
            ToolStripRenderer? next = Current.Renderer;
            // The application may have set a renderer of its own since, which then stays.
            bool isOurs = installed is not null && ReferenceEquals(ToolStripManager.Renderer, installed);
            if (next is not null)
            {
                if (!isOurs)
                    replaced = ToolStripManager.Renderer;
                ToolStripManager.Renderer = next;
            }
            else if (isOurs)
            {
                ToolStripManager.Renderer = replaced!;
                replaced = null;
            }
            installed = next;
            foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (!form.InvokeRequired)
                    Apply(form.Controls);
            }
            RedrawAll();
        }

        private static void Apply(Control.ControlCollection controls)
        {
            foreach (Control control in controls)
            {
                if (control is WFCStatusBar statusBar)
                    statusBar.ApplyVisualManager();
#if !WINDOWS
                else if (control is MenuStrip menu)
                    ApplyColors(menu);
#endif
                else
                    Apply(control.Controls);
            }
        }

#if !WINDOWS
        private sealed record StripColors(Color? Back, Color? Fore);

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ToolStrip, StripColors> originalColors = new();

        /// <summary>Colors a menu bar or status bar, which Majorsilence.Forms draws without the renderer.</summary>
        internal static void ApplyColors(ToolStrip strip)
        {
            WFCVisualManager manager = Current;
            if (manager.Renderer is WFCToolStripRenderer)
            {
                if (!originalColors.TryGetValue(strip, out _))
                    originalColors.Add(strip, new StripColors(strip.Style.BackgroundColor, strip.Style.ForegroundColor));
                WFCColorTable colors = manager.ColorTable;
                strip.Style.BackgroundColor = strip is StatusStrip ? colors.StatusStripGradientEnd : colors.MenuStripGradientEnd;
                strip.Style.ForegroundColor = strip is StatusStrip ? colors.StatusStripText : colors.MenuStripText;
            }
            else if (originalColors.TryGetValue(strip, out StripColors? original))
            {
                strip.Style.BackgroundColor = original.Back;
                strip.Style.ForegroundColor = original.Fore;
                originalColors.Remove(strip);
            }
            strip.Invalidate();
        }
#endif

        /// <summary>Gets the colors of this look.</summary>
        public WFCColorTable ColorTable
        {
            get
            {
                UpdateSkin();
                return colorTable ??= createdSkin is null
                    ? CreateColorTable()
                    : CreateSkinColorTable(CreateColorTable(), createdSkin);
            }
        }

        /// <summary>Forgets the colors if the skin has changed.</summary>
        private void UpdateSkin()
        {
            if (createdSkin == CurrentSkin)
                return;
            createdSkin = CurrentSkin;
            colorTable = null;
            renderer = null;
            rendererCreated = false;
        }

        /// <summary>Gets what draws menus, toolbars, and status bars, or null for the default of Windows Forms.</summary>
        public ToolStripRenderer? Renderer
        {
            get
            {
                UpdateSkin();
                if (!rendererCreated)
                {
                    renderer = CreateRenderer();
                    rendererCreated = true;
                }
                return renderer;
            }
        }

        /// <summary>Creates the colors of this look. The default is the colors of Windows.</summary>
        /// <returns>The colors.</returns>
        protected virtual WFCColorTable CreateColorTable() => new();

        /// <summary>Creates the colors of this look with the user's tint and accent.</summary>
        /// <param name="colors">The colors of the look without a skin.</param>
        /// <param name="skin">The user's tint and accent.</param>
        /// <returns>The colors with the skin applied.</returns>
        protected virtual WFCColorTable CreateSkinColorTable(WFCColorTable colors, WFCSkin skin) =>
            new WFCSkinColorTable(colors, skin);

        /// <summary>
        /// Creates what draws menus, toolbars, and status bars. The default is a <see cref="WFCToolStripRenderer"/> if
        /// <see cref="CreateColorTable"/> returns a class of its own, and otherwise null, for the renderer of Windows Forms.
        /// </summary>
        /// <returns>The renderer, or null to keep the renderer that the application uses already.</returns>
        protected virtual ToolStripRenderer? CreateRenderer() =>
            ColorTable.GetType() == typeof(WFCColorTable) ? null : new WFCToolStripRenderer(ColorTable);

        /// <summary>Fills the background of a rebar, like <c>CMFCVisualManager::OnFillBarBackground</c>.</summary>
        /// <param name="graphics">Where to draw.</param>
        /// <param name="bar">The rebar.</param>
        /// <param name="bounds">The area to fill.</param>
        public virtual void OnFillBarBackground(Graphics graphics, Control bar, Rectangle bounds)
        {
            ArgumentNullException.ThrowIfNull(graphics);
            ArgumentNullException.ThrowIfNull(bar);
            if (Renderer is WFCToolStripRenderer && bar.Dock is not (DockStyle.Left or DockStyle.Right))
            {
                WFCDrawing.Fill(graphics, bounds, BarColors.ToolStripPanelGradientBegin, BarColors.ToolStripPanelGradientEnd,
                    horizontal: true);
                return;
            }
            Color color = Renderer is WFCToolStripRenderer && bar.Dock == DockStyle.Left
                ? BarColors.ToolStripPanelGradientBegin
                : BarColors.ToolStripPanelGradientEnd;
            WFCDrawing.Fill(graphics, bounds, color, color);
        }

        /// <summary>Draws the grip of a band in a rebar, like <c>CMFCVisualManager::OnDrawBarGripper</c>.</summary>
        /// <param name="graphics">Where to draw.</param>
        /// <param name="bar">The rebar.</param>
        /// <param name="bounds">The area before the toolbar, which can also contain a label.</param>
        /// <param name="horizontal">Whether the band is horizontal, so that the grip is a vertical line of dots.</param>
        public virtual void OnDrawBarGripper(Graphics graphics, Control bar, Rectangle bounds, bool horizontal)
        {
            ArgumentNullException.ThrowIfNull(graphics);
            ArgumentNullException.ThrowIfNull(bar);
            int dot = bar.LogicalToDeviceUnits(2);
            int step = bar.LogicalToDeviceUnits(4);
            int margin = bar.LogicalToDeviceUnits(4);
            int length = horizontal ? bounds.Height : bounds.Width;
            using SolidBrush light = new(BarColors.GripLight);
            using SolidBrush dark = new(BarColors.GripDark);
            for (int offset = margin; offset + dot <= length - margin; offset += step)
            {
                Rectangle mark = horizontal
                    ? new Rectangle(bounds.X + margin, bounds.Y + offset, dot, dot)
                    : new Rectangle(bounds.X + offset, bounds.Y + margin, dot, dot);
                graphics.FillRectangle(light, mark.X + 1, mark.Y + 1, dot, dot);
                graphics.FillRectangle(dark, mark);
            }
        }

        /// <summary>Fills the space around panes, their dividers, and the area behind their tabs.</summary>
        /// <param name="graphics">Where to draw.</param>
        /// <param name="bounds">The area to fill.</param>
        public virtual void OnFillPaneBackground(Graphics graphics, Rectangle bounds)
        {
            ArgumentNullException.ThrowIfNull(graphics);
            WFCDrawing.Fill(graphics, bounds, ColorTable.PaneBackground, ColorTable.PaneBackground);
        }

        /// <summary>Fills the caption of a pane, like <c>CMFCVisualManager::OnDrawPaneCaption</c>.</summary>
        /// <param name="graphics">Where to draw.</param>
        /// <param name="bounds">The bounds of the caption.</param>
        /// <param name="active">Whether the focus is in the pane.</param>
        /// <returns>The color of the text and the buttons, which WFC draws.</returns>
        public virtual Color OnDrawPaneCaption(Graphics graphics, Rectangle bounds, bool active)
        {
            ArgumentNullException.ThrowIfNull(graphics);
            WFCDrawing.Fill(graphics, bounds,
                active ? ColorTable.ActiveCaptionGradientBegin : ColorTable.InactiveCaptionGradientBegin,
                active ? ColorTable.ActiveCaptionGradientEnd : ColorTable.InactiveCaptionGradientEnd);
            return active ? ColorTable.ActiveCaptionText : ColorTable.InactiveCaptionText;
        }

        /// <summary>
        /// Fills a caption button that is pressed or under the mouse, like
        /// <c>CMFCVisualManager::OnDrawCaptionButton</c>.
        /// </summary>
        /// <param name="graphics">Where to draw.</param>
        /// <param name="bounds">The bounds of the button.</param>
        /// <param name="pressed">Whether the button is pressed.</param>
        /// <returns>The color of the symbol, which WFC draws.</returns>
        public virtual Color OnDrawCaptionButton(Graphics graphics, Rectangle bounds, bool pressed)
        {
            ArgumentNullException.ThrowIfNull(graphics);
            Color color = pressed ? ColorTable.CaptionButtonPressed : ColorTable.CaptionButtonSelected;
            if (Renderer is WFCToolStripRenderer)
                WFCDrawing.Button(graphics, bounds, color, color, color,
                    pressed ? ColorTable.ButtonPressedBorder : ColorTable.ButtonSelectedBorder, ColorTable);
            else
                WFCDrawing.Fill(graphics, bounds, color, color);
            return ColorTable.CaptionButtonSelectedText;
        }

        /// <summary>Draws a tab below combined panes, like <c>CMFCVisualManager::OnDrawTab</c>.</summary>
        /// <param name="graphics">Where to draw.</param>
        /// <param name="bounds">The bounds of the tab.</param>
        /// <param name="selected">Whether the pane of the tab is shown.</param>
        /// <returns>The color of the text, which WFC draws.</returns>
        public virtual Color OnDrawTab(Graphics graphics, Rectangle bounds, bool selected)
        {
            ArgumentNullException.ThrowIfNull(graphics);
            if (!selected)
                return ColorTable.PaneTabText;
            using SolidBrush brush = new(ColorTable.PaneTabSelected);
            graphics.FillRectangle(brush, bounds.X, bounds.Y, bounds.Width, bounds.Height - 1);
            using Pen border = new(ColorTable.PaneBorder);
            graphics.DrawLines(border, [new Point(bounds.Left, bounds.Top), new Point(bounds.Left, bounds.Bottom - 1),
                new Point(bounds.Right - 1, bounds.Bottom - 1), new Point(bounds.Right - 1, bounds.Top)]);
            return ColorTable.PaneTabSelectedText;
        }

        /// <summary>
        /// Draws the tab of a pane that hides at the side of the frame, like
        /// <c>CMFCVisualManager::OnFillAutoHideButtonBackground</c> and <c>OnDrawAutoHideButtonBorder</c>.
        /// </summary>
        /// <param name="graphics">Where to draw.</param>
        /// <param name="bounds">The bounds of the tab.</param>
        /// <param name="selected">Whether the mouse is on the tab or its pane is open.</param>
        /// <returns>The color of the text, which WFC draws.</returns>
        public virtual Color OnDrawAutoHideButton(Graphics graphics, Rectangle bounds, bool selected)
        {
            ArgumentNullException.ThrowIfNull(graphics);
            Color back = selected ? ColorTable.AutoHideTabSelected : ColorTable.AutoHideTab;
            WFCDrawing.Fill(graphics, bounds, back, back);
            using Pen border = new(ColorTable.PaneBorder);
            graphics.DrawRectangle(border, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
            return selected ? ColorTable.PaneTabSelectedText
                : ColorTable.AutoHideTab == ColorTable.PaneBackground ? ColorTable.PaneTabText : ColorTable.ToolStripText;
        }

        /// <summary>The colors of rebars, which follow a renderer that the application has set itself.</summary>
        private ProfessionalColorTable BarColors => Renderer is WFCToolStripRenderer
            ? ColorTable
            : (ToolStripManager.Renderer as ToolStripProfessionalRenderer)?.ColorTable ?? new ProfessionalColorTable();
    }
}
