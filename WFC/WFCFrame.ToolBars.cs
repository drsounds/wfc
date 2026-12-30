namespace DrSounds.WFC
{
    public partial class WFCFrame
    {
        private readonly Dictionary<DockStyle, ToolStripPanel> mdiToolBarPanels = new();

        /// <summary>Gets the view of the active document.</summary>
        /// <returns>The active view, or null if no document is open.</returns>
        public WFCView? GetActiveView() => ActiveView;

        /// <summary>Docks a toolbar in a new row at a side of the frame. The frame disposes it when it closes.</summary>
        /// <param name="toolBar">The toolbar to dock.</param>
        /// <param name="side">The side to dock to.</param>
        /// <exception cref="ArgumentException"><paramref name="side"/> is not a single side.</exception>
        public void DockControlBar(WFCToolBar toolBar, DockStyle side = DockStyle.Top)
        {
            ArgumentNullException.ThrowIfNull(toolBar);
            if (IsMdiContainer)
                toolBar.DockTo(GetMdiToolBarPanel(side));
            else
                toolBar.DockTo(toolStripContainer1, side);
        }

        /// <summary>Shows or hides a toolbar.</summary>
        /// <param name="toolBar">The toolbar to show or hide.</param>
        /// <param name="show">Whether to show the toolbar.</param>
        public void ShowControlBar(WFCToolBar toolBar, bool show)
        {
            ArgumentNullException.ThrowIfNull(toolBar);
            toolBar.ToolBarCtrl.Visible = show;
        }

        // The client area of an MDI frame cannot be inside a ToolStripContainer, so its sides are separate panels.
        private ToolStripPanel GetMdiToolBarPanel(DockStyle side)
        {
            if (side is not (DockStyle.Top or DockStyle.Bottom or DockStyle.Left or DockStyle.Right))
                throw new ArgumentException("A toolbar can only be docked to a single side.", nameof(side));
            if (mdiToolBarPanels.TryGetValue(side, out ToolStripPanel? panel))
                return panel;

            // Controls with a higher index are laid out first: the menu, then the top and bottom panels, then the sides.
            int index = side is DockStyle.Left or DockStyle.Right
                ? 0
                : mdiToolBarPanels.Keys.Count(key => key is DockStyle.Left or DockStyle.Right);
            panel = new ToolStripPanel { Dock = side };
            Controls.Add(panel);
            Controls.SetChildIndex(panel, index);
            mdiToolBarPanels.Add(side, panel);
            return panel;
        }
    }
}
