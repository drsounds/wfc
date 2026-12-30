// These controls are only created by WFC, never in the designer.
#pragma warning disable WFO1000

namespace DrSounds.WFC
{
    /// <summary>
    /// The panes at one side of a frame, one after another with dividers between them, like the MFC
    /// <c>CDockSite</c> and <c>CPaneDivider</c> classes. The divider at the inner edge sets the thickness.
    /// </summary>
    internal sealed class WFCPaneSite : Control
    {
        private enum Divider
        {
            None,
            Edge,
            Between
        }

        private readonly List<WFCPaneGroup> groups = new();
        private Divider dragging;
        private int dragStart;
        private int startThickness;
        private WFCPaneGroup? before;
        private WFCPaneGroup? after;
        private int startBefore;
        private int startAfter;

        public WFCPaneSite(DockStyle side)
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Dock = side;
            Visible = false;
        }

        /// <summary>Gets the groups in order, including those that are hidden or hide automatically.</summary>
        public IReadOnlyList<WFCPaneGroup> Groups => groups;

        /// <summary>Gets the groups that take space in the site.</summary>
        public IEnumerable<WFCPaneGroup> DockedGroups => groups.Where(group => !group.AutoHide && group.HasVisiblePanes);

        /// <summary>Gets or sets the thickness of the panes in device pixels, without the divider.</summary>
        public int Thickness { get; set; }

        public bool IsVertical => Dock is DockStyle.Left or DockStyle.Right;

        public int DividerSize => LogicalToDeviceUnits(5);

        /// <summary>Gets the smallest thickness and length of a pane.</summary>
        public int MinimumPaneSize => LogicalToDeviceUnits(40);

        public void Insert(int index, WFCPaneGroup group)
        {
            groups.Insert(Math.Clamp(index, 0, groups.Count), group);
            group.PaneSite = this;
            group.Dock = DockStyle.None;
            Controls.Add(group);
            UpdateSite();
        }

        public void Remove(WFCPaneGroup group)
        {
            if (!groups.Remove(group))
                return;
            if (group.Parent == this)
                Controls.Remove(group);
            group.PaneSite = null;
            UpdateSite();
        }

        /// <summary>Shows the groups that take space, and hides the site while there are none.</summary>
        public void UpdateSite()
        {
            foreach (WFCPaneGroup group in groups.Where(group => group.Parent == this))
                group.Visible = !group.AutoHide && group.HasVisiblePanes;
            bool any = DockedGroups.Any();
            if (any && Thickness <= 0)
                Thickness = LogicalToDeviceUnits(200);
            int size = any ? Thickness + DividerSize : 0;
            if (IsVertical)
                Width = size;
            else
                Height = size;
            Visible = any;
            PerformLayout();
            Invalidate();
        }

        /// <summary>Gets the bounds of the panes without the divider at the inner edge.</summary>
        private Rectangle PaneArea => Dock switch
        {
            DockStyle.Left => new Rectangle(0, 0, Math.Max(0, ClientSize.Width - DividerSize), ClientSize.Height),
            DockStyle.Right => new Rectangle(DividerSize, 0, Math.Max(0, ClientSize.Width - DividerSize), ClientSize.Height),
            DockStyle.Top => new Rectangle(0, 0, ClientSize.Width, Math.Max(0, ClientSize.Height - DividerSize)),
            _ => new Rectangle(0, DividerSize, ClientSize.Width, Math.Max(0, ClientSize.Height - DividerSize))
        };

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            Rectangle area = PaneArea;
            WFCPaneGroup[] docked = DockedGroups.ToArray();
            if (docked.Length == 0)
                return;
            int main = IsVertical ? area.Height : area.Width;
            int available = Math.Max(0, main - (docked.Length - 1) * DividerSize);
            long weights = docked.Sum(group => (long)Math.Max(1, group.Length));
            int position = IsVertical ? area.Top : area.Left;
            for (int i = 0; i < docked.Length; i++)
            {
                int end = IsVertical ? area.Bottom : area.Right;
                int length = i == docked.Length - 1
                    ? end - position
                    : (int)(available * Math.Max(1, docked[i].Length) / weights);
                docked[i].Bounds = IsVertical
                    ? new Rectangle(area.Left, position, area.Width, Math.Max(0, length))
                    : new Rectangle(position, area.Top, Math.Max(0, length), area.Height);
                position += length + DividerSize;
            }
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            using SolidBrush brush = new(SystemColors.Control);
            pevent.Graphics.FillRectangle(brush, ClientRectangle);
        }

        #region Resizing

        private Divider HitTest(Point point, out int index)
        {
            index = -1;
            Rectangle area = PaneArea;
            if (!area.Contains(point))
                return ClientRectangle.Contains(point) ? Divider.Edge : Divider.None;
            WFCPaneGroup[] docked = DockedGroups.ToArray();
            for (int i = 0; i < docked.Length - 1; i++)
            {
                int end = IsVertical ? docked[i].Bottom : docked[i].Right;
                int at = IsVertical ? point.Y : point.X;
                if (at >= end && at < end + DividerSize)
                {
                    index = i;
                    return Divider.Between;
                }
            }
            return Divider.None;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging != Divider.None)
            {
                Drag(e.Location);
                return;
            }
            Cursor = HitTest(e.Location, out _) switch
            {
                Divider.Edge => IsVertical ? Cursors.VSplit : Cursors.HSplit,
                Divider.Between => IsVertical ? Cursors.HSplit : Cursors.VSplit,
                _ => Cursors.Default
            };
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
                return;
            dragging = HitTest(e.Location, out int index);
            // In screen coordinates, because the site moves when the edge at the right or bottom is dragged.
            Point screen = PointToScreen(e.Location);
            dragStart = IsVertical == (dragging == Divider.Edge) ? screen.X : screen.Y;
            startThickness = Thickness;
            if (dragging != Divider.Between)
                return;
            WFCPaneGroup[] docked = DockedGroups.ToArray();
            // The weights become lengths in pixels, so that only the two groups change.
            foreach (WFCPaneGroup group in docked)
                group.Length = IsVertical ? group.Height : group.Width;
            before = docked[index];
            after = docked[index + 1];
            startBefore = before.Length;
            startAfter = after.Length;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = Divider.None;
            before = after = null;
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
                dragging = Divider.None;
        }

        private void Drag(Point location)
        {
            Point point = PointToScreen(location);
            if (dragging == Divider.Edge)
            {
                int delta = (IsVertical ? point.X : point.Y) - dragStart;
                if (Dock is DockStyle.Right or DockStyle.Bottom)
                    delta = -delta;
                // Keep some of the documents visible.
                int limit = Parent is { } parent
                    ? (IsVertical ? parent.ClientSize.Width : parent.ClientSize.Height) - LogicalToDeviceUnits(80)
                    : int.MaxValue;
                Thickness = Math.Max(MinimumPaneSize, Math.Min(startThickness + delta, limit));
                UpdateSite();
            }
            else if (before is not null && after is not null)
            {
                int delta = (IsVertical ? point.Y : point.X) - dragStart;
                int total = startBefore + startAfter;
                before.Length = Math.Clamp(startBefore + delta, Math.Min(MinimumPaneSize, total / 2), Math.Max(total / 2, total - MinimumPaneSize));
                after.Length = total - before.Length;
                PerformLayout();
            }
        }

        #endregion
    }
}
