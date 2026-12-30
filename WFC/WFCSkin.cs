namespace DrSounds.WFC
{
    /// <summary>
    /// Two colors of the user that recolor any theme: see <see cref="WFCVisualManager.SetSkin"/>. MFC has nothing like it.
    /// </summary>
    /// <remarks>An empty color keeps the colors of the theme.</remarks>
    public sealed record WFCSkin
    {
        private readonly Color tint;
        private readonly Color accent;

        /// <summary>Initializes the skin.</summary>
        /// <param name="tint">The color of the window, or an empty color.</param>
        /// <param name="accent">The color of the selection, or an empty color.</param>
        public WFCSkin(Color tint = default, Color accent = default)
        {
            Tint = tint;
            Accent = accent;
        }

        /// <summary>
        /// Gets the color of the menu bar, the area around toolbars, the status bar, and the area around panes. Toolbars are
        /// lighter if it is dark, so that their images stay visible.
        /// </summary>
        public Color Tint
        {
            get => tint;
            init => tint = Normalize(value);
        }

        /// <summary>
        /// Gets the color of the selected menu item, of the caption of the active pane, and of toolbar buttons that are
        /// checked, pressed, or under the mouse. The buttons are lighter if it is dark.
        /// </summary>
        public Color Accent
        {
            get => accent;
            init => accent = Normalize(value);
        }

        /// <summary>Gets whether the skin changes nothing.</summary>
        public bool IsEmpty => tint.IsEmpty && accent.IsEmpty;

        /// <summary>Removes the name and the transparency, so that equal colors are equal.</summary>
        private static Color Normalize(Color color) => color.IsEmpty ? Color.Empty : Color.FromArgb(color.R, color.G, color.B);
    }
}
