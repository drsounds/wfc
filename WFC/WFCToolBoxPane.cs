// These controls are only created by WFC, never in the designer.
#pragma warning disable WFO1000

namespace DrSounds.WFC
{
    /// <summary>The dockable pane that shows the toolbox as a list with names, like the Toolbox of Visual Studio.</summary>
    internal sealed class WFCToolBoxPane : WFCDockablePane
    {
        private WFCToolBarCtrl? toolBarCtrl;
        private bool arranging;

        public WFCToolBoxPane(string name, string title)
        {
            Name = name;
            Text = title;
            Width = 160;
            BackColor = SystemColors.Control;
            AutoScroll = true;
            IsPaneVisible = false;
        }

        /// <summary>Gets or sets the action of the close button.</summary>
        public Action? ClosePressed { get; set; }

        protected internal override void OnPressCloseButton()
        {
            if (ClosePressed is { } close)
                close();
            else
                base.OnPressCloseButton();
        }

        /// <summary>Shows the buttons of the toolbox in the pane.</summary>
        public void Attach(WFCToolBarCtrl toolBarCtrl)
        {
            this.toolBarCtrl = toolBarCtrl;
            toolBarCtrl.PrepareForBand(ToolStripLayoutStyle.VerticalStackWithOverflow);
            Controls.Add(toolBarCtrl);
            toolBarCtrl.Visible = true;
            toolBarCtrl.Layout += ToolBarCtrl_Layout;
            Arrange();
        }

        /// <summary>Removes the buttons without disposing them.</summary>
        public void Detach()
        {
            if (toolBarCtrl is not { } detached)
                return;
            toolBarCtrl = null;
            detached.Layout -= ToolBarCtrl_Layout;
            Controls.Remove(detached);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            Arrange();
            base.OnLayout(e);
            // The scroll bar may have appeared or disappeared, which changes the width of the rows.
            Arrange();
        }

        protected override void OnClientSizeChanged(EventArgs e)
        {
            base.OnClientSizeChanged(e);
            Arrange();
        }

        private void ToolBarCtrl_Layout(object? sender, LayoutEventArgs e) => Arrange();

        private void Arrange()
        {
            if (arranging || toolBarCtrl is null || ClientSize.Width <= 0)
                return;
            arranging = true;
            try
            {
                toolBarCtrl.SetGridWidth(ClientSize.Width);
                Rectangle bounds = new(AutoScrollPosition,
                    new Size(ClientSize.Width, Math.Max(toolBarCtrl.GetBandSize().Height, ClientSize.Height)));
                if (toolBarCtrl.Bounds != bounds)
                    toolBarCtrl.Bounds = bounds;
            }
            finally
            {
                arranging = false;
            }
        }
    }
}
