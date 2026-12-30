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
    }
}
