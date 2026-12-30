namespace DrSounds.WFC
{
    /// <summary>
    /// The native look of Windows, like the MFC <c>CMFCVisualManagerWindows</c> class: flat menus, toolbar buttons in the
    /// visual style of Windows, and the system colors.
    /// </summary>
    public class WFCVisualManagerWindows : WFCVisualManager
    {
        private sealed class NativeRenderer : ToolStripSystemRenderer
        {
            /// <summary>Leaves out the line below toolbars, which does not belong in a rebar.</summary>
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                if (e.ToolStrip is ToolStripDropDown)
                    base.OnRenderToolStripBorder(e);
            }
        }

        private sealed class Colors : WFCColorTable
        {
            public Colors() => UseSystemColors = true;

            public override Color ToolStripPanelGradientBegin => SystemColors.Control;
            public override Color ToolStripPanelGradientEnd => SystemColors.Control;
            public override Color GripDark => SystemColors.ControlDark;
            public override Color GripLight => SystemColors.ControlLightLight;
            public override Color ActiveCaptionGradientEnd => SystemColors.GradientActiveCaption;
            public override Color InactiveCaptionGradientEnd => SystemColors.GradientInactiveCaption;
        }

        /// <inheritdoc/>
        protected override WFCColorTable CreateColorTable() => new Colors();

        /// <inheritdoc/>
        protected override ToolStripRenderer? CreateRenderer() =>
            // The visual style of Windows cannot be recolored.
            CurrentSkin is null ? new NativeRenderer() : base.CreateRenderer();
    }
}
