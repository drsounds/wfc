using System.ComponentModel;

namespace DrSounds.WFC
{
    /// <summary>
    /// Arranges toolbars and other controls in rows of bands that the user can drag and resize, like the MFC
    /// <c>CReBar</c> and <c>CReBarCtrl</c> classes.
    /// </summary>
    /// <remarks>
    /// <see cref="Control.Dock"/> determines the direction of the bands: they are vertical at the left and right
    /// sides. The rebar sets its own thickness. <see cref="WFCFrame"/> has a rebar at each side; bands can also be
    /// dragged between those and into floating windows.
    /// </remarks>
    public class WFCReBar : Control
    {
        private sealed class Row
        {
            public readonly List<WFCReBarBand> Bands = new();
            public int Start;
            public int Thickness;
            public int End => Start + Thickness;
        }

        private readonly List<WFCReBarBand> bands = new();
        private readonly List<Row> rows = new();
        private bool arranging;
        private bool locked;

        /// <summary>Initializes an empty rebar at the top of its parent.</summary>
        public WFCReBar()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.ToolBar;
            Dock = DockStyle.Top;
        }

        /// <summary>Occurs when the number of rows or their size changes the thickness, like <c>RBN_HEIGHTCHANGE</c>.</summary>
        public event EventHandler? ThicknessChanged;

        /// <summary>Gets the bands in order, including hidden bands.</summary>
        [Browsable(false)]
        public IReadOnlyList<WFCReBarBand> Bands => bands.AsReadOnly();

        /// <summary>Gets the number of rows that are shown.</summary>
        [Browsable(false)]
        public int RowCount => rows.Count;

        /// <summary>Gets or sets whether the grippers are hidden, so that the user cannot move the bands.</summary>
        [DefaultValue(false)]
        public bool Locked
        {
            get => locked;
            set
            {
                if (locked == value)
                    return;
                locked = value;
                UpdateBands();
            }
        }

        /// <summary>Lets a frame extend dragging to its other rebars and to floating windows.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal Action<WFCReBarBand, Point>? BandDragStarting { get; set; }

        internal bool IsVertical => Dock is DockStyle.Left or DockStyle.Right;

        /// <inheritdoc/>
        protected override Size DefaultSize => new(100, 0);

        /// <summary>Appends a band with a toolbar.</summary>
        /// <param name="toolBar">The toolbar to show. The rebar disposes its control when it is disposed.</param>
        /// <param name="text">A label shown before the toolbar.</param>
        /// <param name="startsRow">Whether to start a new row.</param>
        /// <returns>The new band.</returns>
        public WFCReBarBand AddBar(WFCToolBar toolBar, string text = "", bool startsRow = false)
        {
            ArgumentNullException.ThrowIfNull(toolBar);
            WFCReBarBand band = new(toolBar.ToolBarCtrl, toolBar) { Text = text, Break = startsRow };
            InsertBand(bands.Count, band);
            return band;
        }

        /// <summary>Appends a band with any control, such as a combo box.</summary>
        /// <param name="child">The control to show. It keeps its height, and its width follows the band.</param>
        /// <param name="text">A label shown before the control.</param>
        /// <param name="startsRow">Whether to start a new row.</param>
        /// <returns>The new band.</returns>
        public WFCReBarBand AddBar(Control child, string text = "", bool startsRow = false)
        {
            ArgumentNullException.ThrowIfNull(child);
            WFCReBarBand band = new(child, null) { Text = text, Break = startsRow };
            InsertBand(bands.Count, band);
            return band;
        }

        /// <summary>Removes a band without disposing its control.</summary>
        /// <param name="band">The band to remove.</param>
        /// <returns>Whether the rebar contained the band.</returns>
        public bool RemoveBar(WFCReBarBand band)
        {
            ArgumentNullException.ThrowIfNull(band);
            if (!DetachBand(band))
                return false;
            Controls.Remove(band.Child);
            return true;
        }

        /// <summary>Moves a band to another position.</summary>
        /// <param name="band">The band to move.</param>
        /// <param name="index">The zero-based index of the band after the move.</param>
        /// <param name="startsRow">Whether the band starts a new row.</param>
        public void MoveBand(WFCReBarBand band, int index, bool startsRow = false)
        {
            int oldIndex = IndexOf(band);
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, bands.Count);
            KeepRowOfNext(oldIndex);
            bands.RemoveAt(oldIndex);
            bands.Insert(index, band);
            SetBreak(band, startsRow);
        }

        /// <summary>Shrinks a band to its smallest length, like <c>CReBarCtrl::MinimizeBand</c>.</summary>
        /// <param name="band">The band to shrink.</param>
        public void MinimizeBand(WFCReBarBand band)
        {
            _ = IndexOf(band);
            band.Length = GetMinLength(band);
        }

        /// <summary>Shows as much as possible of a band's control, like <c>CReBarCtrl::MaximizeBand</c>.</summary>
        /// <param name="band">The band to grow. The other bands of its row shrink if necessary.</param>
        public void MaximizeBand(WFCReBarBand band)
        {
            _ = IndexOf(band);
            if (rows.Find(row => row.Bands.Contains(band)) is not { } row)
                return;
            int others = row.Bands.Where(other => other != band).Sum(GetMinLength);
            int target = Math.Min(GetPreferredLength(band), Math.Max(GetMinLength(band), MainLength - others));
            int excess = row.Bands.Where(other => other != band).Sum(other => Main(other.Bounds.Size)) + target - MainLength;
            FreezeLengths(row);
            foreach (WFCReBarBand other in row.Bands.Where(other => other != band).Reverse())
            {
                if (excess <= 0)
                    break;
                int cut = Math.Min(excess, other.Length - GetMinLength(other));
                other.Length -= cut;
                excess -= cut;
            }
            band.Length = target;
        }

        internal void InsertBand(int index, WFCReBarBand band)
        {
            Control child = band.Child;
            band.ReBar = this;
            bands.Insert(index, band);
            arranging = true;
            try
            {
                if (child is WFCToolBarCtrl toolBarCtrl)
                    toolBarCtrl.PrepareForBand(IsVertical
                        ? ToolStripLayoutStyle.VerticalStackWithOverflow
                        : ToolStripLayoutStyle.HorizontalStackWithOverflow);
                else
                    child.Dock = DockStyle.None;
                Controls.Add(child);
                child.Visible = band.Visible;
            }
            finally
            {
                arranging = false;
            }
            child.Layout += Child_Layout;
            UpdateBands();
        }

        /// <summary>Forgets a band but leaves its control where it is, so that it can move without flicker.</summary>
        internal bool DetachBand(WFCReBarBand band)
        {
            int index = bands.IndexOf(band);
            if (index < 0)
                return false;
            KeepRowOfNext(index);
            bands.RemoveAt(index);
            band.ReBar = null;
            band.Child.Layout -= Child_Layout;
            UpdateBands();
            return true;
        }

        internal void UpdateBands()
        {
            if (arranging || Disposing || IsDisposed)
                return;
            Arrange();
            Invalidate();
        }

        /// <summary>Gets the screen area where a dragged band docks to this rebar.</summary>
        internal Rectangle GetDockZone()
        {
            Rectangle zone = RectangleToScreen(ClientRectangle);
            int margin = LogicalToDeviceUnits(20);
            zone.Inflate(IsVertical ? margin : 0, IsVertical ? 0 : margin);
            return zone;
        }

        /// <summary>Moves a dragged band to the row and position under the pointer. The band may come from elsewhere.</summary>
        /// <param name="band">The band to move.</param>
        /// <param name="screenPoint">The position of the pointer.</param>
        /// <param name="grabOffset">The distance along the rebar from the start of the band to the pointer.</param>
        internal void DragBand(WFCReBarBand band, Point screenPoint, int grabOffset)
        {
            Point client = PointToClient(screenPoint);
            int main = IsVertical ? client.Y : client.X;
            int cross = IsVertical ? client.X : client.Y;
            int edge = LogicalToDeviceUnits(4);
            Row? current = rows.Find(row => row.Bands.Contains(band));

            if (rows.Count == 0)
            {
                MoveOrInsert(band, null, true);
                return;
            }

            Row target;
            if (cross < -edge || cross >= rows[^1].End + edge)
            {
                target = cross < -edge ? rows[0] : rows[^1];
                if (current != target || target.Bands.Count > 1)
                    MoveOrInsert(band, cross < -edge ? rows[0].Bands[0] : null, true);
                return;
            }

            target = rows.Find(row => cross < row.End) ?? rows[^1];
            List<WFCReBarBand> others = target.Bands.Where(other => other != band).ToList();
            if (others.Count == 0)
                return;

            int position = others.Count(other => MainStart(other.Bounds) + Main(other.Bounds.Size) / 2 < main);
            if (current != target || target.Bands.IndexOf(band) != position)
            {
                if (position == 0)
                    MoveOrInsert(band, others[0], false);
                else
                    MoveOrInsertAfter(band, others[position - 1]);
                return;
            }

            if (position == 0)
                return;

            // The band stays in place, so the pointer moves the edge between it and the previous band.
            WFCReBarBand previous = others[position - 1];
            int end = MainStart(band.Bounds) + Main(band.Bounds.Size);
            int start = Math.Clamp(main - grabOffset, MainStart(previous.Bounds) + GetMinLength(previous),
                Math.Max(MainStart(previous.Bounds) + GetMinLength(previous), end - GetMinLength(band)));
            if (start == MainStart(band.Bounds))
                return;
            FreezeLengths(target);
            arranging = true;
            previous.Length = start - MainStart(previous.Bounds);
            band.Length = end - start;
            arranging = false;
            UpdateBands();
        }

        /// <inheritdoc/>
        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!arranging)
                Arrange();
        }

        /// <inheritdoc/>
        protected override void OnDockChanged(EventArgs e)
        {
            base.OnDockChanged(e);
            foreach (WFCToolBarCtrl child in bands.Select(band => band.Child).OfType<WFCToolBarCtrl>())
                child.PrepareForBand(IsVertical
                    ? ToolStripLayoutStyle.VerticalStackWithOverflow
                    : ToolStripLayoutStyle.HorizontalStackWithOverflow);
            UpdateBands();
        }

        /// <inheritdoc/>
        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);
            if (bands.Find(band => band.Child == e.Control) is { } band)
                DetachBand(band);
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = HeaderFromPoint(e.Location) is { ShowGripper: true } ? Cursors.SizeAll : Cursors.Default;
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || e.Clicks > 1 || HeaderFromPoint(e.Location) is not { } band)
                return;
            StartDrag(band, PointToScreen(e.Location));
        }

        /// <summary>Starts to drag the band of a control, unless the bands are locked.</summary>
        internal void StartDrag(Control child, Point screenPoint)
        {
            if (!locked && bands.Find(band => band.Child == child) is { } band)
                StartDrag(band, screenPoint);
        }

        private void StartDrag(WFCReBarBand band, Point screenPoint)
        {
            if (BandDragStarting is { } start)
            {
                start(band, screenPoint);
                return;
            }

            Point location = PointToClient(screenPoint);
            int grabOffset = (IsVertical ? location.Y : location.X) - MainStart(band.Bounds);
            (WFCReBarBand Band, bool Break, int Length)[] original =
                bands.Select(item => (item, item.Break, item.Length)).ToArray();
            WFCMouseDrag.Start(this, point => DragBand(band, point, grabOffset), completed =>
            {
                if (completed)
                    return;
                arranging = true;
                bands.Clear();
                foreach ((WFCReBarBand item, bool startsRow, int length) in original)
                {
                    bands.Add(item);
                    item.Break = startsRow;
                    item.Length = length;
                }
                arranging = false;
                UpdateBands();
            });
        }

        /// <inheritdoc/>
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && HeaderFromPoint(e.Location) is { } band)
                MaximizeBand(band);
        }

        /// <inheritdoc/>
        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            using SolidBrush brush = new(Colors.ToolStripPanelGradientEnd);
            pevent.Graphics.FillRectangle(brush, ClientRectangle);
        }

        /// <inheritdoc/>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            foreach (WFCReBarBand band in rows.SelectMany(row => row.Bands))
            {
                Rectangle header = band.HeaderBounds;
                if (HasGripper(band))
                    PaintGripper(e.Graphics, header);
                if (HasLabel(band))
                {
                    header.X += GripperLength(band);
                    header.Width -= GripperLength(band);
                    TextRenderer.DrawText(e.Graphics, band.Text, Font, header, ForeColor,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine);
                }
            }
        }

        private static ProfessionalColorTable Colors =>
            (ToolStripManager.Renderer as ToolStripProfessionalRenderer)?.ColorTable ?? new ProfessionalColorTable();

        private int MainLength => IsVertical ? ClientSize.Height : ClientSize.Width;

        private int Main(Size size) => IsVertical ? size.Height : size.Width;

        private int Cross(Size size) => IsVertical ? size.Width : size.Height;

        private int MainStart(Rectangle bounds) => IsVertical ? bounds.Y : bounds.X;

        private Rectangle ToRectangle(int main, int cross, int length, int thickness) => IsVertical
            ? new Rectangle(cross, main, thickness, length)
            : new Rectangle(main, cross, length, thickness);

        private bool HasGripper(WFCReBarBand band) => band.ShowGripper && !locked;

        private bool HasLabel(WFCReBarBand band) => !IsVertical && band.Text.Length > 0;

        private int GripperLength(WFCReBarBand band) => LogicalToDeviceUnits(HasGripper(band) ? 9 : 3);

        private int GetHeaderLength(WFCReBarBand band) => GripperLength(band) +
            (HasLabel(band) ? TextRenderer.MeasureText(band.Text, Font).Width + LogicalToDeviceUnits(4) : 0);

        private int GetMinLength(WFCReBarBand band)
        {
            int child = band.MinChildLength > 0 ? band.MinChildLength : LogicalToDeviceUnits(40);
            return GetHeaderLength(band) + (band.ToolBar is null ? child : Math.Min(child, Main(GetChildSize(band))));
        }

        private int GetPreferredLength(WFCReBarBand band) =>
            Math.Max(GetMinLength(band), GetHeaderLength(band) + Main(GetChildSize(band)));

        private Size GetChildSize(WFCReBarBand band) => band.ToolBar is { } toolBar
            ? toolBar.ToolBarCtrl.GetBandSize()
            : new Size(Math.Max(band.InitialChildSize.Width, 1), Math.Max(band.InitialChildSize.Height, 1));

        private WFCReBarBand? HeaderFromPoint(Point point) =>
            // Without a gripper, the space around the toolbar drags it, like its empty parts.
            bands.Find(band => band.Visible && !locked && (band.ShowGripper ? band.HeaderBounds.Contains(point)
                : band.ToolBar is not null && band.Bounds.Contains(point)));

        private int IndexOf(WFCReBarBand band)
        {
            ArgumentNullException.ThrowIfNull(band);
            int index = bands.IndexOf(band);
            return index >= 0 ? index : throw new ArgumentException("The band is not in this rebar.", nameof(band));
        }

        /// <summary>Makes the band after a band start the row that the band started, before the band leaves.</summary>
        private void KeepRowOfNext(int index)
        {
            if (bands[index].Break && index + 1 < bands.Count)
                SetBreak(bands[index + 1], true, false);
        }

        private void SetBreak(WFCReBarBand band, bool startsRow, bool update = true)
        {
            bool wasArranging = arranging;
            arranging = true;
            band.Break = startsRow;
            arranging = wasArranging;
            if (update)
                UpdateBands();
        }

        private void MoveOrInsertAfter(WFCReBarBand band, WFCReBarBand previous)
        {
            DetachFromOther(band);
            arranging = true;
            RemoveForMove(band);
            band.Break = false;
            arranging = false;
            Place(bands.IndexOf(previous) + 1, band);
        }

        /// <summary>Places a band before another, or at the end.</summary>
        /// <param name="band">The band to place.</param>
        /// <param name="next">The first band of a row, or null for the end.</param>
        /// <param name="ownRow">Whether the band gets its own row.</param>
        private void MoveOrInsert(WFCReBarBand band, WFCReBarBand? next, bool ownRow)
        {
            DetachFromOther(band);
            arranging = true;
            // The first row's band may be the dragged band itself.
            if (next == band)
                next = rows[0].Bands[1];
            RemoveForMove(band);
            band.Break = true;
            if (next is not null)
                next.Break = ownRow;
            arranging = false;
            Place(next is null ? bands.Count : bands.IndexOf(next), band);
        }

        private void DetachFromOther(WFCReBarBand band)
        {
            if (band.ReBar != this)
                band.ReBar?.DetachBand(band);
        }

        private void RemoveForMove(WFCReBarBand band)
        {
            int index = bands.IndexOf(band);
            if (index < 0)
                return;
            KeepRowOfNext(index);
            bands.RemoveAt(index);
        }

        private void Place(int index, WFCReBarBand band)
        {
            if (band.ReBar == this)
            {
                bands.Insert(index, band);
                UpdateBands();
            }
            else
            {
                InsertBand(index, band);
            }
        }

        private void FreezeLengths(Row row)
        {
            bool wasArranging = arranging;
            arranging = true;
            foreach (WFCReBarBand band in row.Bands)
                band.Length = Main(band.Bounds.Size);
            arranging = wasArranging;
        }

        private void Child_Layout(object? sender, LayoutEventArgs e)
        {
            // Toolbars change their preferred size when their buttons change.
            if (!arranging && bands.Find(band => band.Child == sender) is { ToolBar: not null } band &&
                band.LayoutChildSize != GetChildSize(band))
                UpdateBands();
        }

        private void Arrange()
        {
            int available = MainLength;
            if (available <= 0)
                return;

            arranging = true;
            int thickness;
            try
            {
                BuildRows(available);
                thickness = 0;
                foreach (Row row in rows)
                {
                    row.Start = thickness;
                    ArrangeRow(row, available);
                    thickness = row.End;
                }
            }
            finally
            {
                arranging = false;
            }

            if (Dock == DockStyle.Fill || thickness == Cross(Size))
                return;
            if (IsVertical)
                Width = thickness;
            else
                Height = thickness;
            ThicknessChanged?.Invoke(this, EventArgs.Empty);
        }

        private void BuildRows(int available)
        {
            rows.Clear();
            bool startsRow = true;
            int used = 0;
            foreach (WFCReBarBand band in bands)
            {
                // A hidden band that starts a row passes that on to the next visible band.
                startsRow |= band.Break;
                if (!band.Visible)
                    continue;
                int min = GetMinLength(band);
                if (startsRow || used + min > available)
                {
                    rows.Add(new Row());
                    used = 0;
                }
                startsRow = false;
                rows[^1].Bands.Add(band);
                used += min;
            }
        }

        private void ArrangeRow(Row row, int available)
        {
            int padding = LogicalToDeviceUnits(1);
            int[] lengths = row.Bands
                .Select(band => Math.Max(GetMinLength(band), band.Length > 0 ? band.Length : GetPreferredLength(band)))
                .ToArray();
            int excess = lengths.Sum() - available;
            for (int i = lengths.Length - 1; i >= 0 && excess > 0; i--)
            {
                int cut = Math.Min(excess, lengths[i] - GetMinLength(row.Bands[i]));
                lengths[i] -= cut;
                excess -= cut;
            }
            if (excess < 0)
                lengths[^1] -= excess;

            row.Thickness = row.Bands.Max(band => Cross(GetChildSize(band))) + 2 * padding;
            int start = 0;
            for (int i = 0; i < lengths.Length; i++)
            {
                WFCReBarBand band = row.Bands[i];
                Size childSize = GetChildSize(band);
                int header = GetHeaderLength(band);
                int childLength = Math.Max(1, lengths[i] - header - padding);
                if (band.ToolBar is not null)
                    childLength = Math.Min(childLength, Main(childSize));
                int childThickness = Cross(childSize);
                band.LayoutChildSize = childSize;
                band.Bounds = ToRectangle(start, row.Start, lengths[i], row.Thickness);
                band.HeaderBounds = ToRectangle(start, row.Start, header, row.Thickness);
                band.Child.Bounds = ToRectangle(start + header, row.Start + (row.Thickness - childThickness) / 2,
                    childLength, childThickness);
                start += lengths[i];
            }
        }

        private void PaintGripper(Graphics graphics, Rectangle header)
        {
            int dot = LogicalToDeviceUnits(2);
            int step = LogicalToDeviceUnits(4);
            int margin = LogicalToDeviceUnits(4);
            int length = IsVertical ? header.Width : header.Height;
            using SolidBrush light = new(Colors.GripLight);
            using SolidBrush dark = new(Colors.GripDark);
            for (int offset = margin; offset + dot <= length - margin; offset += step)
            {
                Rectangle bounds = IsVertical
                    ? new Rectangle(header.X + offset, header.Y + margin, dot, dot)
                    : new Rectangle(header.X + margin, header.Y + offset, dot, dot);
                graphics.FillRectangle(light, bounds.X + 1, bounds.Y + 1, dot, dot);
                graphics.FillRectangle(dark, bounds);
            }
        }
    }
}
