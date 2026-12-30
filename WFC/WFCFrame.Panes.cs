using System.ComponentModel;

namespace DrSounds.WFC
{
    public partial class WFCFrame
    {
        private WFCPaneManager paneManager = null!;

        /// <summary>Gets the dockable panes of the frame, in the order they were added.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<WFCDockablePane> Panes => paneManager.Panes;

        /// <summary>
        /// Docks a pane at a side of the frame, after the panes that are already there, like the MFC
        /// <c>CFrameWndEx::DockPane</c> method. The frame disposes it when it closes.
        /// </summary>
        /// <param name="pane">
        /// The pane to dock. Its width at the left and right sides, or its height at the top and bottom, becomes the
        /// thickness of the side if no other pane is there. Its <see cref="Control.Name"/> or title identifies it in the
        /// saved layout.
        /// </param>
        /// <param name="side">The side to dock to. The left and right sides span the height of the frame.</param>
        /// <exception cref="ArgumentException"><paramref name="side"/> is not a single side, or the pane belongs to another frame.</exception>
        public void DockPane(WFCDockablePane pane, DockStyle side = DockStyle.Left)
        {
            ArgumentNullException.ThrowIfNull(pane);
            paneManager.Dock(pane, side);
        }

        /// <summary>
        /// Docks a pane at the same side as another pane, after it, like <c>CDockablePane::DockToWindow</c>: below it at
        /// the left and right sides, and to the right of it at the top and bottom. The two panes share the space.
        /// </summary>
        /// <param name="pane">The pane to dock.</param>
        /// <param name="previous">A pane that is docked in this frame.</param>
        /// <exception cref="ArgumentException"><paramref name="previous"/> is not docked in this frame.</exception>
        public void DockPaneAfter(WFCDockablePane pane, WFCDockablePane previous)
        {
            ArgumentNullException.ThrowIfNull(pane);
            ArgumentNullException.ThrowIfNull(previous);
            paneManager.DockAfter(pane, previous);
        }

        /// <summary>
        /// Shows a pane in a tab next to another pane, like <c>CDockablePane::AttachToTabWnd</c>. The tab of the other
        /// pane stays selected.
        /// </summary>
        /// <param name="pane">The pane to add.</param>
        /// <param name="target">A pane that is docked or floats in this frame.</param>
        /// <exception cref="ArgumentException"><paramref name="target"/> is not in this frame.</exception>
        public void AttachPane(WFCDockablePane pane, WFCDockablePane target)
        {
            ArgumentNullException.ThrowIfNull(pane);
            ArgumentNullException.ThrowIfNull(target);
            paneManager.Attach(pane, target);
        }

        /// <summary>Shows a pane in a floating window, like <c>CBasePane::FloatPane</c>.</summary>
        /// <param name="pane">The pane to float.</param>
        /// <param name="bounds">The screen bounds of the window.</param>
        public void FloatPane(WFCDockablePane pane, Rectangle bounds)
        {
            ArgumentNullException.ThrowIfNull(pane);
            paneManager.Float(pane, bounds);
        }

        /// <summary>Shows or hides a pane, like <c>CFrameWndEx::ShowPane</c>.</summary>
        /// <param name="pane">The pane.</param>
        /// <param name="show">Whether to show the pane.</param>
        /// <param name="activate">Whether to select its tab, open it if it hides at the side, and give it the focus.</param>
        public void ShowPane(WFCDockablePane pane, bool show, bool activate = false)
        {
            ArgumentNullException.ThrowIfNull(pane);
            pane.ShowPane(show, activate);
        }

        /// <summary>Docks the panes that were placed on the frame in the Windows Forms designer, at the side of their <c>Dock</c>.</summary>
        internal void DockDesignedPanes()
        {
            // Controls with a higher index are laid out first, so they come first at their side.
            foreach (WFCDockablePane pane in Controls.OfType<WFCDockablePane>().Reverse().ToArray())
            {
                DockStyle side = pane.Dock is DockStyle.None or DockStyle.Fill ? DockStyle.Left : pane.Dock;
                bool visible = pane.VisibleRequested;
                DockPane(pane, side);
                if (!visible)
                    pane.ShowPane(false);
            }
        }

        /// <summary>Gets the area inside the toolbars, where the panes and the documents are.</summary>
        private Rectangle GetPaneArea()
        {
            WFCReBar top = GetReBar(DockStyle.Top);
            WFCReBar bottom = GetReBar(DockStyle.Bottom);
            WFCReBar left = GetReBar(DockStyle.Left);
            WFCReBar right = GetReBar(DockStyle.Right);
            return Rectangle.FromLTRB(left.Right, top.Bottom, Math.Max(left.Right, right.Left), Math.Max(top.Bottom, bottom.Top));
        }

        private void InitializePanes()
        {
            paneManager = new WFCPaneManager(this, GetReBar(DockStyle.Top), GetPaneArea, ExecuteShortcut);
            dockManager.Panes = paneManager;
            foreach (Control control in paneManager.FrameControls)
                Controls.Add(control);
        }
    }
}
