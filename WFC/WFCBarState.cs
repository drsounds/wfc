namespace DrSounds.WFC
{
    /// <summary>The saved layout of a frame's bars.</summary>
    internal sealed class WFCDockState
    {
        public const int CurrentVersion = 1;

        public int Version { get; set; } = CurrentVersion;
        public bool Locked { get; set; }
        public bool ShowToolTips { get; set; } = true;

        /// <summary>Whether the status bar is visible, or null if the frame has none.</summary>
        public bool? StatusBar { get; set; }

        /// <summary>The bars in the order of the bands of their rebars.</summary>
        public List<WFCBarState> Bars { get; set; } = new();

        /// <summary>The groups of dockable panes in the order of their sides, then the floating ones; null in older files.</summary>
        public List<WFCPaneGroupState>? PaneGroups { get; set; }

        /// <summary>The thickness of the panes at each side of the frame.</summary>
        public List<WFCPaneSiteState>? PaneSites { get; set; }
    }

    /// <summary>The saved place of panes that share tabs. Lengths do not depend on the resolution of the screen.</summary>
    internal sealed class WFCPaneGroupState
    {
        public List<WFCPaneState> Panes { get; set; } = new();

        /// <summary>The name of the pane whose tab is selected.</summary>
        public string? Active { get; set; }

        /// <summary>The side where the group is docked, or where it returns to if it floats.</summary>
        public DockStyle Side { get; set; } = DockStyle.Left;

        public bool Floating { get; set; }
        public bool AutoHide { get; set; }

        /// <summary>The length along the side, which is a weight among the groups of the side.</summary>
        public int Length { get; set; }

        public int AutoHideSize { get; set; }
        public int FloatX { get; set; }
        public int FloatY { get; set; }
        public int FloatWidth { get; set; }
        public int FloatHeight { get; set; }
    }

    /// <summary>One pane of a <see cref="WFCPaneGroupState"/>.</summary>
    internal sealed class WFCPaneState
    {
        public string Name { get; set; } = string.Empty;
        public bool Visible { get; set; } = true;
    }

    /// <summary>The thickness of the panes at a side of the frame.</summary>
    internal sealed class WFCPaneSiteState
    {
        public DockStyle Side { get; set; }
        public int Thickness { get; set; }
    }

    /// <summary>The saved position and buttons of one bar. Lengths do not depend on the resolution of the screen.</summary>
    internal sealed class WFCBarState
    {
        public string Name { get; set; } = string.Empty;

        /// <summary>The title of a toolbar that the user created, or null for the application's own bars.</summary>
        public string? UserTitle { get; set; }

        public bool Visible { get; set; } = true;
        public bool Floating { get; set; }

        /// <summary>The side where the bar is docked, or where it returns to if it floats.</summary>
        public DockStyle Side { get; set; } = DockStyle.Top;

        public bool Break { get; set; }
        public int Length { get; set; }
        public int FloatX { get; set; }
        public int FloatY { get; set; }
        public int FloatWidth { get; set; }

        /// <summary>The keys of the buttons, or null if the user has not changed them.</summary>
        public List<string>? Buttons { get; set; }

        /// <summary>The layout of the toolbox, or null for other bars.</summary>
        public WFCToolBoxLayout? ToolBoxLayout { get; set; }

        /// <summary>The keys of the buttons for each set of tools that the user has changed, or null for other bars.</summary>
        public Dictionary<string, List<string>>? ToolSets { get; set; }
    }
}
