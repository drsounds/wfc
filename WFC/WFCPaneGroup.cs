// These controls are only created by WFC, never in the designer.
#pragma warning disable WFO1000

namespace DrSounds.WFC
{
    /// <summary>
    /// One or more panes with a caption, and tabs if there are several, like the MFC <c>CTabbedPane</c> class. It is
    /// docked in a <see cref="WFCPaneSite"/>, floats in a <see cref="WFCPaneFrame"/>, or opens from a
    /// <see cref="WFCAutoHideBar"/>.
    /// </summary>
    internal sealed class WFCPaneGroup : Control
    {
        private enum Part
        {
            None,
            Caption,
            AutoHideButton,
            CloseButton,
            Tab
        }

        private readonly WFCPaneManager manager;
        private readonly List<WFCDockablePane> panes = new();
        private WFCDockablePane? active;
        private bool showCaption = true;
        private bool autoHide;
        private Part hot;
        private Part pressed;

        public WFCPaneGroup(WFCPaneManager manager)
        {
            this.manager = manager;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        public IReadOnlyList<WFCDockablePane> Panes => panes;

        public IEnumerable<WFCDockablePane> VisiblePanes => panes.Where(pane => pane.IsPaneVisible);

        public bool HasVisiblePanes => panes.Exists(pane => pane.IsPaneVisible);

        /// <summary>Gets the pane of the selected tab.</summary>
        public WFCDockablePane? ActivePane => active is { IsPaneVisible: true } ? active : VisiblePanes.FirstOrDefault();

        /// <summary>Gets the side where the group is docked or hidden, or null while it floats.</summary>
        public WFCPaneSite? PaneSite { get; set; }

        public WFCPaneFrame? FloatingFrame { get; set; }

        /// <summary>Gets or sets whether the group hides at the side of its site.</summary>
        public bool AutoHide
        {
            get => autoHide;
            set
            {
                autoHide = value;
                Invalidate();
            }
        }

        /// <summary>Gets or sets whether the group is open over the documents because it hides automatically.</summary>
        public bool InFlyout { get; set; }

        /// <summary>Gets or sets the length along the site in device pixels, which the site uses as a weight.</summary>
        public int Length { get; set; }

        /// <summary>Gets or sets the thickness in device pixels while the group is open from the side.</summary>
        public int AutoHideSize { get; set; }

        /// <summary>Gets or sets where the group docks when the user double-clicks its caption while it floats.</summary>
        public DockStyle LastSide { get; set; } = DockStyle.Left;

        public int LastIndex { get; set; } = int.MaxValue;

        /// <summary>Gets or sets the size that the group had when it was last docked, or null if it has not been docked.</summary>
        public Size? DockedSize { get; set; }

        /// <summary>Gets or sets the screen bounds of the floating window, or null if the group has not floated.</summary>
        public Rectangle? FloatBounds { get; set; }

        public bool ShowCaption
        {
            get => showCaption;
            set
            {
                showCaption = value;
                PerformLayout();
                Invalidate();
            }
        }

        public bool CanFloat => panes.TrueForAll(pane => pane.CanFloat);

        private bool IsActive => ContainsFocus;

        private int CaptionHeight => showCaption ? Font.Height + LogicalToDeviceUnits(6) : 0;

        private int TabHeight => VisiblePanes.Skip(1).Any() ? Font.Height + LogicalToDeviceUnits(8) : 0;

        private Rectangle CaptionBounds => new(0, 0, ClientSize.Width, CaptionHeight);

        private Rectangle TabBounds => new(0, ClientSize.Height - TabHeight, ClientSize.Width, TabHeight);

        private Rectangle ContentBounds => Rectangle.FromLTRB(0, CaptionHeight, ClientSize.Width,
            Math.Max(CaptionHeight, ClientSize.Height - TabHeight));

        private bool HasCloseButton => ActivePane is { CanClose: true };

        private bool HasAutoHideButton => PaneSite is not null && panes.TrueForAll(pane => pane.CanAutoHide);

        public bool AllowsSide(DockStyle side)
        {
            WFCDockSides flag = side switch
            {
                DockStyle.Top => WFCDockSides.Top,
                DockStyle.Bottom => WFCDockSides.Bottom,
                DockStyle.Left => WFCDockSides.Left,
                DockStyle.Right => WFCDockSides.Right,
                _ => WFCDockSides.None
            };
            return flag != WFCDockSides.None && panes.TrueForAll(pane => pane.AllowedSides.HasFlag(flag));
        }

        public void Add(WFCDockablePane pane, int index = int.MaxValue)
        {
            pane.Group = this;
            pane.Dock = DockStyle.None;
            pane.Visible = false;
            panes.Insert(Math.Clamp(index, 0, panes.Count), pane);
            Controls.Add(pane);
            active ??= pane;
            PaneChanged();
        }

        public void Remove(WFCDockablePane pane)
        {
            if (!panes.Remove(pane))
                return;
            Controls.Remove(pane);
            pane.Group = null;
            pane.Visible = true;
            if (active == pane)
                active = panes.Find(candidate => candidate.IsPaneVisible) ?? panes.FirstOrDefault();
            PaneChanged();
        }

        public void Select(WFCDockablePane pane)
        {
            if (active == pane)
                return;
            active = pane;
            PaneChanged();
        }

        /// <summary>Shows changes of the panes, such as their titles and visibility.</summary>
        public void PaneChanged()
        {
            PerformLayout();
            Invalidate();
            manager.GroupChanged(this);
        }

        /// <summary>Gives the focus to the active pane.</summary>
        public void FocusActivePane()
        {
            if (ActivePane is not { } pane || pane.ContainsFocus)
                return;
            if (!pane.SelectNextControl(null, true, true, true, false))
                pane.Focus();
        }

        /// <summary>Gets whether a point is on the caption or the tabs, where another pane can be dropped as a tab.</summary>
        public bool IsInHeader(Point point) =>
            (showCaption && CaptionBounds.Contains(point)) || (TabHeight > 0 && TabBounds.Contains(point));

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            WFCDockablePane? shown = ActivePane;
            foreach (WFCDockablePane pane in panes)
            {
                if (pane == shown)
                {
                    pane.Bounds = ContentBounds;
                    pane.Visible = true;
                }
                else
                {
                    pane.Visible = false;
                }
            }
        }

        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            Invalidate();
        }

        protected override void OnLeave(EventArgs e)
        {
            base.OnLeave(e);
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            PerformLayout();
        }

        #region Painting

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            using SolidBrush brush = new(SystemColors.Control);
            pevent.Graphics.FillRectangle(brush, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (showCaption)
                PaintCaption(e.Graphics);
            if (TabHeight > 0)
                PaintTabs(e.Graphics);
        }

        private void PaintCaption(Graphics graphics)
        {
            Rectangle caption = CaptionBounds;
            Color back = IsActive ? SystemColors.ActiveCaption : SystemColors.InactiveCaption;
            Color fore = IsActive ? SystemColors.ActiveCaptionText : SystemColors.InactiveCaptionText;
            using (SolidBrush brush = new(back))
                graphics.FillRectangle(brush, caption);

            int padding = LogicalToDeviceUnits(4);
            Rectangle text = Rectangle.FromLTRB(caption.Left + padding, caption.Top,
                ButtonBounds(Part.AutoHideButton) is { } first ? first.Left : caption.Right - padding, caption.Bottom);
            TextRenderer.DrawText(graphics, ActivePane?.Text ?? string.Empty, Font, text, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            foreach (Part part in new[] { Part.AutoHideButton, Part.CloseButton })
            {
                if (ButtonBounds(part) is not { } button)
                    continue;
                if (hot == part || pressed == part)
                {
                    using SolidBrush highlight = new(pressed == part ? SystemColors.ControlDark : SystemColors.ControlLight);
                    graphics.FillRectangle(highlight, button);
                }
                using Pen pen = new(hot == part || pressed == part ? SystemColors.ControlText : fore, LogicalToDeviceUnits(1));
                Rectangle glyph = Rectangle.Inflate(button, -LogicalToDeviceUnits(4), -LogicalToDeviceUnits(4));
                if (part == Part.CloseButton)
                {
                    graphics.DrawLine(pen, glyph.Left, glyph.Top, glyph.Right, glyph.Bottom);
                    graphics.DrawLine(pen, glyph.Left, glyph.Bottom, glyph.Right, glyph.Top);
                }
                else
                {
                    PaintPin(graphics, pen, glyph, pinned: !InFlyout);
                }
            }
        }

        /// <summary>Paints a pin that points down while the group is docked, and to the left while it hides.</summary>
        private static void PaintPin(Graphics graphics, Pen pen, Rectangle glyph, bool pinned)
        {
            int middle = pinned ? glyph.Left + glyph.Width / 2 : glyph.Top + glyph.Height / 2;
            int third = (pinned ? glyph.Width : glyph.Height) / 3;
            if (pinned)
            {
                graphics.DrawRectangle(pen, middle - third / 2 - 1, glyph.Top, third + 1, glyph.Height / 2);
                graphics.DrawLine(pen, glyph.Left, glyph.Top + glyph.Height / 2, glyph.Right, glyph.Top + glyph.Height / 2);
                graphics.DrawLine(pen, middle, glyph.Top + glyph.Height / 2, middle, glyph.Bottom);
            }
            else
            {
                graphics.DrawRectangle(pen, glyph.Left + glyph.Width / 2, middle - third / 2 - 1, glyph.Width / 2, third + 1);
                graphics.DrawLine(pen, glyph.Left + glyph.Width / 2, glyph.Top, glyph.Left + glyph.Width / 2, glyph.Bottom);
                graphics.DrawLine(pen, glyph.Left, middle, glyph.Left + glyph.Width / 2, middle);
            }
        }

        private void PaintTabs(Graphics graphics)
        {
            Rectangle strip = TabBounds;
            using (Pen border = new(SystemColors.ControlDark))
                graphics.DrawLine(border, strip.Left, strip.Top, strip.Right, strip.Top);
            foreach ((WFCDockablePane pane, Rectangle tab) in GetTabs())
            {
                bool selected = pane == ActivePane;
                if (selected)
                {
                    using SolidBrush brush = new(SystemColors.Window);
                    graphics.FillRectangle(brush, tab.X, tab.Y, tab.Width, tab.Height - 1);
                    using Pen border = new(SystemColors.ControlDark);
                    graphics.DrawLines(border, [new Point(tab.Left, tab.Top), new Point(tab.Left, tab.Bottom - 1),
                        new Point(tab.Right - 1, tab.Bottom - 1), new Point(tab.Right - 1, tab.Top)]);
                }
                Rectangle content = Rectangle.Inflate(tab, -LogicalToDeviceUnits(4), 0);
                if (pane.Image is { } image)
                {
                    int size = LogicalToDeviceUnits(16);
                    graphics.DrawImage(image, new Rectangle(content.Left, content.Top + (content.Height - size) / 2, size, size));
                    content = Rectangle.FromLTRB(content.Left + size + LogicalToDeviceUnits(3), content.Top, content.Right, content.Bottom);
                }
                TextRenderer.DrawText(graphics, pane.Text, Font, content, SystemColors.ControlText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        #endregion

        #region Hit testing

        private Rectangle? ButtonBounds(Part part)
        {
            if (!showCaption)
                return null;
            int size = CaptionHeight - LogicalToDeviceUnits(4);
            int right = ClientSize.Width - LogicalToDeviceUnits(2);
            if (HasCloseButton)
            {
                if (part == Part.CloseButton)
                    return new Rectangle(right - size, LogicalToDeviceUnits(2), size, size);
                right -= size + LogicalToDeviceUnits(1);
            }
            if (part == Part.AutoHideButton && HasAutoHideButton)
                return new Rectangle(right - size, LogicalToDeviceUnits(2), size, size);
            return null;
        }

        private List<(WFCDockablePane Pane, Rectangle Bounds)> GetTabs()
        {
            List<(WFCDockablePane, Rectangle)> tabs = new();
            if (TabHeight == 0)
                return tabs;
            Rectangle strip = TabBounds;
            int padding = LogicalToDeviceUnits(8);
            WFCDockablePane[] visible = VisiblePanes.ToArray();
            int[] widths = visible.Select(pane => TextRenderer.MeasureText(pane.Text, Font).Width + padding +
                (pane.Image is null ? 0 : LogicalToDeviceUnits(19))).ToArray();
            int total = widths.Sum();
            int available = Math.Max(0, strip.Width - LogicalToDeviceUnits(4));
            int x = strip.Left + LogicalToDeviceUnits(2);
            for (int i = 0; i < visible.Length; i++)
            {
                // Tabs share the width in proportion when they do not fit.
                int width = total <= available ? widths[i] : widths[i] * available / Math.Max(1, total);
                tabs.Add((visible[i], new Rectangle(x, strip.Top, width, strip.Height - LogicalToDeviceUnits(2))));
                x += width;
            }
            return tabs;
        }

        private Part HitTest(Point point, out WFCDockablePane? tab)
        {
            tab = null;
            foreach (Part part in new[] { Part.CloseButton, Part.AutoHideButton })
            {
                if (ButtonBounds(part) is { } bounds && bounds.Contains(point))
                    return part;
            }
            if (showCaption && CaptionBounds.Contains(point))
                return Part.Caption;
            foreach ((WFCDockablePane pane, Rectangle bounds) in GetTabs())
            {
                if (bounds.Contains(point))
                {
                    tab = pane;
                    return Part.Tab;
                }
            }
            return Part.None;
        }

        #endregion

        #region Mouse

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Part part = HitTest(e.Location, out WFCDockablePane? tab);
            if (e.Button == MouseButtons.Right && part is Part.Caption or Part.Tab)
            {
                if (tab is not null)
                    Select(tab);
                ShowMenu(e.Location);
                return;
            }
            if (e.Button != MouseButtons.Left)
                return;
            switch (part)
            {
                case Part.AutoHideButton or Part.CloseButton:
                    pressed = part;
                    Invalidate();
                    break;
                case Part.Caption when e.Clicks > 1:
                    manager.ToggleDocking(this);
                    break;
                case Part.Caption:
                    FocusActivePane();
                    manager.StartDrag(this, null, PointToScreen(e.Location));
                    break;
                case Part.Tab:
                    Select(tab!);
                    FocusActivePane();
                    manager.StartDrag(this, tab, PointToScreen(e.Location));
                    break;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Part part = pressed;
            pressed = Part.None;
            Invalidate();
            if (part == Part.None || HitTest(e.Location, out _) != part)
                return;
            if (part == Part.CloseButton)
                ActivePane?.OnPressCloseButton();
            else if (PaneSite is not null)
                manager.SetAutoHide(this, !AutoHide);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Part part = HitTest(e.Location, out _);
            if (part is not (Part.AutoHideButton or Part.CloseButton))
                part = Part.None;
            if (part == hot)
                return;
            hot = part;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hot = Part.None;
            Invalidate();
        }

        /// <summary>Shows the commands of the caption, like the menu of an MFC pane.</summary>
        private void ShowMenu(Point point)
        {
            ContextMenuStrip menu = new();
            ToolStripMenuItem floating = new("Floating") { Checked = FloatingFrame is not null, Enabled = CanFloat };
            floating.Click += (_, _) =>
            {
                if (FloatingFrame is null)
                    manager.ToggleDocking(this);
            };
            ToolStripMenuItem docking = new("Docking") { Checked = PaneSite is not null };
            docking.Click += (_, _) =>
            {
                if (FloatingFrame is not null)
                    manager.ToggleDocking(this);
                else if (AutoHide)
                    manager.SetAutoHide(this, false);
            };
            ToolStripMenuItem hide = new("Auto Hide") { Checked = AutoHide, Enabled = HasAutoHideButton };
            hide.Click += (_, _) => manager.SetAutoHide(this, !AutoHide);
            ToolStripMenuItem close = new("Hide") { Enabled = HasCloseButton };
            close.Click += (_, _) => ActivePane?.OnPressCloseButton();
            menu.Items.AddRange([floating, docking, hide, close]);
            // The click is raised after the menu closes, so it cannot be disposed immediately.
            menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
            menu.Show(this, point);
        }

        #endregion
    }
}
