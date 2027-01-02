namespace DrSounds.WFC
{
    /// <summary>Specifies where a bar can be docked, like the MFC <c>CBRS_ALIGN_*</c> styles.</summary>
    [Flags]
    public enum WFCDockSides
    {
        /// <summary>The bar cannot be docked by the user.</summary>
        None = 0x00,
        /// <summary>The bar can be docked at the top.</summary>
        Top = 0x01,
        /// <summary>The bar can be docked at the bottom.</summary>
        Bottom = 0x02,
        /// <summary>The bar can be docked at the left side.</summary>
        Left = 0x04,
        /// <summary>The bar can be docked at the right side.</summary>
        Right = 0x08,
        /// <summary>The bar can be docked at any side.</summary>
        Any = Top | Bottom | Left | Right
    }

    /// <summary>A toolbar or other control in a <see cref="WFCReBar"/>, like the MFC <c>REBARBANDINFO</c> structure.</summary>
    public sealed class WFCReBarBand
    {
        private string text = string.Empty;
        private bool startsRow;
        private bool visible = true;
        private bool showGripper = true;
        private int length;
        private int minChildLength;

        internal WFCReBarBand(Control child, WFCToolBar? toolBar)
        {
            Child = child;
            ToolBar = toolBar;
            InitialChildSize = child.Size;
        }

        /// <summary>Gets the control that the band shows.</summary>
        public Control Child { get; }

        /// <summary>Gets the toolbar that the band shows, or null if it shows another control.</summary>
        public WFCToolBar? ToolBar { get; }

        /// <summary>Gets the rebar that contains the band, or null while the band floats.</summary>
        public WFCReBar? ReBar { get; internal set; }

        /// <summary>Gets whether the band is in a floating window.</summary>
        public bool IsFloating => MiniFrame is not null;

        /// <summary>Gets or sets the label shown before the control when the bar is horizontal.</summary>
        public string Text
        {
            get => text;
            set => Set(ref text, value ?? string.Empty);
        }

        /// <summary>Gets or sets whether the band starts a new row, like the <c>RBBS_BREAK</c> style.</summary>
        public bool Break
        {
            get => startsRow;
            set => Set(ref startsRow, value);
        }

        /// <summary>
        /// Gets or sets whether the band has a gripper to drag it with, like <c>CBRS_GRIPPER</c>. The user can also drag a
        /// toolbar by its empty parts and separators, with or without a gripper.
        /// </summary>
        /// <remarks>Use <see cref="WFCReBar.Locked"/> or <see cref="AllowedSides"/> to restrict moving.</remarks>
        public bool ShowGripper
        {
            get => showGripper;
            set => Set(ref showGripper, value);
        }

        /// <summary>
        /// Gets or sets the length of the band in pixels along the rebar, or zero to fit its control. The last band
        /// of a row also takes the remaining space.
        /// </summary>
        public int Length
        {
            get => length;
            set => Set(ref length, Math.Max(0, value));
        }

        /// <summary>Gets or sets the smallest length of the control in pixels, or zero for the default.</summary>
        public int MinChildLength
        {
            get => minChildLength;
            set => Set(ref minChildLength, Math.Max(0, value));
        }

        /// <summary>Gets or sets whether the band is shown.</summary>
        public bool Visible
        {
            get => Pane?.IsPaneVisible ?? visible;
            set
            {
                if (Visible == value)
                    return;
                visible = value;
                if (Pane is { } pane)
                {
                    pane.ShowPane(value);
                    return;
                }
                Child.Visible = value;
                MiniFrame?.ShowBar(value);
                ReBar?.UpdateBands();
            }
        }

        /// <summary>Gets or sets the sides where the user can dock the band, like the MFC <c>EnableDocking</c> method.</summary>
        public WFCDockSides AllowedSides { get; set; } = WFCDockSides.Any;

        /// <summary>Gets or sets whether the user can drag the band into a floating window.</summary>
        public bool AllowFloating { get; set; } = true;

        internal WFCMiniFrame? MiniFrame { get; set; }

        /// <summary>The pane that shows the toolbar, for a toolbox that is a list.</summary>
        internal WFCToolBoxPane? Pane { get; set; }

        /// <summary>The size that the control had when it was added.</summary>
        internal Size InitialChildSize { get; }

        /// <summary>The bounds in the rebar, valid while the band is docked and visible.</summary>
        internal Rectangle Bounds { get; set; }

        /// <summary>The part of <see cref="Bounds"/> that drags the band.</summary>
        internal Rectangle HeaderBounds { get; set; }

        /// <summary>The preferred child size used by the last layout.</summary>
        internal Size LayoutChildSize { get; set; }

        internal bool CanDockAt(DockStyle side) => AllowedSides.HasFlag(side switch
        {
            DockStyle.Top => WFCDockSides.Top,
            DockStyle.Bottom => WFCDockSides.Bottom,
            DockStyle.Left => WFCDockSides.Left,
            DockStyle.Right => WFCDockSides.Right,
            _ => WFCDockSides.Any
        });

        private void Set<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return;
            field = value;
            ReBar?.UpdateBands();
        }
    }
}
