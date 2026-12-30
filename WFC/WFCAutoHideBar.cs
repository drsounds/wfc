// These controls are only created by WFC, never in the designer.
#pragma warning disable WFO1000

namespace DrSounds.WFC
{
    /// <summary>
    /// The tabs at a side of a frame for the panes that hide automatically, like the MFC <c>CMFCAutoHideBar</c>
    /// class. Pointing at a tab opens its pane in a <see cref="WFCPaneFlyout"/>.
    /// </summary>
    internal sealed class WFCAutoHideBar : Control
    {
        private readonly WFCPaneManager manager;
        private readonly WFCPaneSite site;
        private readonly List<(WFCPaneGroup Group, WFCDockablePane Pane, Rectangle Bounds)> items = new();
        private WFCDockablePane? hot;

        public WFCAutoHideBar(WFCPaneManager manager, WFCPaneSite site)
        {
            this.manager = manager;
            this.site = site;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Dock = site.Dock;
            Visible = false;
        }

        public bool IsVertical => Dock is DockStyle.Left or DockStyle.Right;

        /// <summary>Gets the pane of a tab, if a screen point is on one.</summary>
        public (WFCPaneGroup Group, WFCDockablePane Pane)? ItemAt(Point screenPoint)
        {
            if (!Visible)
                return null;
            Point point = PointToClient(screenPoint);
            foreach ((WFCPaneGroup group, WFCDockablePane pane, Rectangle bounds) in items)
            {
                if (bounds.Contains(point))
                    return (group, pane);
            }
            return null;
        }

        /// <summary>Shows a tab for each visible pane of the groups that hide automatically.</summary>
        public void UpdateBar()
        {
            items.Clear();
            int thickness = Font.Height + LogicalToDeviceUnits(10);
            int position = LogicalToDeviceUnits(2);
            foreach (WFCPaneGroup group in site.Groups.Where(group => group.AutoHide && group.HasVisiblePanes))
            {
                foreach (WFCDockablePane pane in group.VisiblePanes)
                {
                    int length = TextRenderer.MeasureText(pane.Text, Font).Width + LogicalToDeviceUnits(16) +
                        (pane.Image is null ? 0 : LogicalToDeviceUnits(19));
                    Rectangle bounds = IsVertical
                        ? new Rectangle(LogicalToDeviceUnits(2), position, thickness - LogicalToDeviceUnits(4), length)
                        : new Rectangle(position, LogicalToDeviceUnits(2), length, thickness - LogicalToDeviceUnits(4));
                    items.Add((group, pane, bounds));
                    position += length + LogicalToDeviceUnits(2);
                }
                position += LogicalToDeviceUnits(8);
            }
            if (IsVertical)
                Width = items.Count > 0 ? thickness : 0;
            else
                Height = items.Count > 0 ? thickness : 0;
            Visible = items.Count > 0;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            using SolidBrush brush = new(SystemColors.Control);
            pevent.Graphics.FillRectangle(brush, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using Pen border = new(SystemColors.ControlDark);
            using StringFormat format = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            if (IsVertical)
                format.FormatFlags |= StringFormatFlags.DirectionVertical;
            format.FormatFlags |= StringFormatFlags.NoWrap;
            foreach ((_, WFCDockablePane pane, Rectangle bounds) in items)
            {
                bool selected = pane == hot || manager.FlyoutPane == pane;
                using (SolidBrush back = new(selected ? SystemColors.ControlLightLight : SystemColors.Control))
                    e.Graphics.FillRectangle(back, bounds);
                e.Graphics.DrawRectangle(border, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
                Rectangle text = bounds;
                if (pane.Image is { } image)
                {
                    int size = LogicalToDeviceUnits(16);
                    int margin = LogicalToDeviceUnits(4);
                    Rectangle imageBounds = IsVertical
                        ? new Rectangle(bounds.X + (bounds.Width - size) / 2, bounds.Y + margin, size, size)
                        : new Rectangle(bounds.X + margin, bounds.Y + (bounds.Height - size) / 2, size, size);
                    e.Graphics.DrawImage(image, imageBounds);
                    text = IsVertical
                        ? Rectangle.FromLTRB(bounds.Left, imageBounds.Bottom, bounds.Right, bounds.Bottom)
                        : Rectangle.FromLTRB(imageBounds.Right, bounds.Top, bounds.Right, bounds.Bottom);
                }
                using SolidBrush fore = new(SystemColors.ControlText);
                e.Graphics.DrawString(pane.Text, Font, fore, text, format);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            WFCDockablePane? pane = ItemAt(PointToScreen(e.Location))?.Pane;
            if (pane != hot)
            {
                hot = pane;
                Invalidate();
            }
            if (ItemAt(PointToScreen(e.Location)) is { } item)
                manager.HoverAutoHide(item.Group, item.Pane);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hot = null;
            Invalidate();
            manager.HoverAutoHide(null, null);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && ItemAt(PointToScreen(e.Location)) is { } item)
                manager.ShowFlyout(item.Group, item.Pane, true);
        }
    }

    /// <summary>Shows a group that hides automatically over the documents, with a divider to resize it.</summary>
    internal sealed class WFCPaneFlyout : Control
    {
        private bool dragging;
        private int dragStart;
        private int startSize;

        public WFCPaneFlyout()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Visible = false;
        }

        public WFCPaneGroup? Group { get; private set; }

        public DockStyle Side { get; private set; }

        private bool IsVertical => Side is DockStyle.Left or DockStyle.Right;

        private int DividerSize => LogicalToDeviceUnits(5);

        public void Open(WFCPaneGroup group, DockStyle side)
        {
            Group = group;
            Side = side;
            group.Dock = DockStyle.None;
            Controls.Add(group);
            group.Visible = true;
            PerformLayout();
        }

        public WFCPaneGroup? Close()
        {
            WFCPaneGroup? group = Group;
            Group = null;
            Visible = false;
            if (group is not null)
                Controls.Remove(group);
            return group;
        }

        /// <summary>Places the window next to the tabs of its side.</summary>
        /// <param name="bar">The tabs, in the coordinates of the parent.</param>
        public void Place(Rectangle bar)
        {
            if (Group is null || Parent is null)
                return;
            Size parent = Parent.ClientSize;
            int size = Math.Max(LogicalToDeviceUnits(40), Group.AutoHideSize) + DividerSize;
            size = Math.Min(size, Math.Max(LogicalToDeviceUnits(40), (IsVertical ? parent.Width : parent.Height) - LogicalToDeviceUnits(40)));
            Bounds = Side switch
            {
                DockStyle.Left => new Rectangle(bar.Right, bar.Top, size, bar.Height),
                DockStyle.Right => new Rectangle(bar.Left - size, bar.Top, size, bar.Height),
                DockStyle.Top => new Rectangle(bar.Left, bar.Bottom, bar.Width, size),
                _ => new Rectangle(bar.Left, bar.Top - size, bar.Width, size)
            };
        }

        private Rectangle GroupArea => Side switch
        {
            DockStyle.Left => new Rectangle(0, 0, Math.Max(0, ClientSize.Width - DividerSize), ClientSize.Height),
            DockStyle.Right => new Rectangle(DividerSize, 0, Math.Max(0, ClientSize.Width - DividerSize), ClientSize.Height),
            DockStyle.Top => new Rectangle(0, 0, ClientSize.Width, Math.Max(0, ClientSize.Height - DividerSize)),
            _ => new Rectangle(0, DividerSize, ClientSize.Width, Math.Max(0, ClientSize.Height - DividerSize))
        };

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (Group is not null)
                Group.Bounds = GroupArea;
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            using SolidBrush brush = new(SystemColors.Control);
            pevent.Graphics.FillRectangle(brush, ClientRectangle);
            using Pen pen = new(SystemColors.ControlDark);
            pevent.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging)
            {
                Cursor = GroupArea.Contains(e.Location) ? Cursors.Default : IsVertical ? Cursors.VSplit : Cursors.HSplit;
                return;
            }
            Point screen = PointToScreen(e.Location);
            int delta = (IsVertical ? screen.X : screen.Y) - dragStart;
            if (Side is DockStyle.Right or DockStyle.Bottom)
                delta = -delta;
            Group!.AutoHideSize = Math.Max(LogicalToDeviceUnits(40), startSize + delta);
            Rectangle bounds = Bounds;
            int size = Group.AutoHideSize + DividerSize;
            Bounds = Side switch
            {
                DockStyle.Left => bounds with { Width = size },
                DockStyle.Right => Rectangle.FromLTRB(bounds.Right - size, bounds.Top, bounds.Right, bounds.Bottom),
                DockStyle.Top => bounds with { Height = size },
                _ => Rectangle.FromLTRB(bounds.Left, bounds.Bottom - size, bounds.Right, bounds.Bottom)
            };
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Group is null || GroupArea.Contains(e.Location))
                return;
            dragging = true;
            Point screen = PointToScreen(e.Location);
            dragStart = IsVertical ? screen.X : screen.Y;
            startSize = Group.AutoHideSize;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
                dragging = false;
        }

        /// <summary>Gets whether the user is resizing the window.</summary>
        public bool IsResizing => dragging;
    }
}
