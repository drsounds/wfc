using System.ComponentModel;

namespace DrSounds.WFC
{
    public partial class WFCFrame
    {
        private bool useThemedFrame;
#if WINDOWS
        private WFCThemedFrame? themedFrame;
#else
        private (Color? Back, Color? Fore, Color Border)? originalFrameColors;
#endif

        /// <summary>
        /// Gets or sets whether the colors of the <see cref="WFCVisualManager"/> extend to the title bar and the borders of the
        /// window, with rounded corners and an outer line, as in Office and Visual Studio. The default is
        /// <see langword="false"/>, for the title bar of Windows.
        /// </summary>
        /// <remarks>
        /// <para>Themes without colors of their own, which are <see cref="WFCVisualManager"/> and
        /// <see cref="WFCVisualManagerWindows"/> without a skin, keep the title bar of Windows. So does high contrast, and a
        /// frame with <see cref="Form.RightToLeftLayout"/>.</para>
        /// <para>Change the colors and the corners with <see cref="WFCColorTable.FrameGradientBegin"/>,
        /// <see cref="WFCColorTable.FrameGradientEnd"/>, <see cref="WFCColorTable.FrameText"/>,
        /// <see cref="WFCColorTable.FrameBorder"/>, and <see cref="WFCColorTable.FrameCornerRadius"/>. On macOS and Linux, only
        /// the colors change, and only if Majorsilence.Forms draws the title bar.</para>
        /// </remarks>
        [Category("WFC")]
        [Description("Whether the colors of the visual manager extend to the title bar and the borders of the window.")]
        [DefaultValue(false)]
        public bool UseThemedFrame
        {
            get => useThemedFrame;
            set
            {
                if (useThemedFrame == value)
                    return;
                useThemedFrame = value;
                UpdateThemedFrame();
            }
        }

#if WINDOWS
        /// <summary>Whether WFC draws the title bar now.</summary>
        internal bool IsFrameThemed => themedFrame?.IsEnabled == true;

        private void UpdateThemedFrame()
        {
            // The designer shows the frame of Windows.
            if (DesignMode)
                return;
            if (useThemedFrame)
                themedFrame ??= new WFCThemedFrame(this);
            themedFrame?.Update();
        }

        /// <inheritdoc/>
        protected override void WndProc(ref Message m)
        {
            if (themedFrame?.BeforeMessage(ref m) == true)
                return;
            base.WndProc(ref m);
            themedFrame?.AfterMessage(ref m);
        }
#else
        private void UpdateThemedFrame()
        {
            WFCVisualManager manager = WFCVisualManager.Current;
            if (useThemedFrame && manager.Renderer is WFCToolStripRenderer)
            {
                originalFrameColors ??= (TitleBar.Style.BackgroundColor, TitleBar.Style.ForegroundColor, FormBorderColor);
                WFCColorTable colors = manager.ColorTable;
                TitleBar.Style.BackgroundColor = colors.FrameGradientBegin;
                TitleBar.Style.ForegroundColor = colors.FrameText;
                FormBorderColor = colors.FrameBorder;
            }
            else if (originalFrameColors is { } original)
            {
                TitleBar.Style.BackgroundColor = original.Back;
                TitleBar.Style.ForegroundColor = original.Fore;
                FormBorderColor = original.Border;
                originalFrameColors = null;
            }
            TitleBar.Invalidate();
        }
#endif
    }
}
