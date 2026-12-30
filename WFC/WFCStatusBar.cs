using System.ComponentModel;
#if WINDOWS
using System.Windows.Forms.Design;
#endif

namespace DrSounds.WFC
{
    /// <summary>
    /// A status bar that describes the menu item or toolbar button under the mouse, and has panes with commands, like the
    /// MFC <c>CStatusBar</c> class.
    /// </summary>
    /// <remarks>
    /// Add it to the <see cref="Control.Controls"/> of a <see cref="WFCFrame"/>, in code or in the Windows Forms designer. The
    /// frame shows its messages in the first item, if that is a label without a command. Set the text of the
    /// messages with <see cref="WFCFrame.SetMessageString"/>.
    /// </remarks>
    [Description("A status bar that describes the commands of a WFC frame.")]
    public class WFCStatusBar : StatusStrip
    {
        private readonly Dictionary<ToolStripItem, Enum> commands = new();

        /// <summary>
        /// Whether the bar is to be shown, unlike <see cref="Control.Visible"/>, which is false until the window is.
        /// </summary>
        internal bool VisibleRequested { get; private set; } = true;

        /// <inheritdoc/>
        protected override void SetVisibleCore(bool visible)
        {
            VisibleRequested = visible;
            base.SetVisibleCore(visible);
        }

#if WINDOWS
        /// <summary>Whether a visual manager has replaced the system look, which is the default of a status bar.</summary>
        private bool usesManagerRenderer;

        /// <inheritdoc/>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyVisualManager();
        }
#endif

        /// <summary>Uses the renderer of the visual manager, unless the application has chosen another one.</summary>
        internal void ApplyVisualManager()
        {
#if WINDOWS
            bool themed = WFCVisualManager.Current.Renderer is not null;
            if (themed && RenderMode == ToolStripRenderMode.System)
            {
                RenderMode = ToolStripRenderMode.ManagerRenderMode;
                usesManagerRenderer = true;
            }
            else if (!themed && usesManagerRenderer)
            {
                if (RenderMode == ToolStripRenderMode.ManagerRenderMode)
                    RenderMode = ToolStripRenderMode.System;
                usesManagerRenderer = false;
            }
#else
            WFCVisualManager.ApplyColors(this);
#endif
        }

        /// <summary>Replaces all panes, like <c>CStatusBar::SetIndicators</c>.</summary>
        /// <param name="indicators">
        /// The command of each pane, or null for a pane without a command (<c>ID_SEPARATOR</c>). The first pane normally is
        /// null: it is as wide as possible and shows the messages. Set the text of other panes in an update handler of the
        /// command, or with <see cref="SetPaneText"/>.
        /// </param>
        public void SetIndicators(params Enum?[] indicators)
        {
            ArgumentNullException.ThrowIfNull(indicators);
            SuspendLayout();
            try
            {
                ToolStripItem[] previous = Items.Cast<ToolStripItem>().ToArray();
                Items.Clear();
                commands.Clear();
                foreach (ToolStripItem item in previous)
                    item.Dispose();
                foreach (Enum? indicator in indicators)
                {
                    WFCStatusBarPane pane = new();
                    if (indicator is null || WFCCommandId.From(indicator) == 0)
                    {
                        pane.Spring = Items.Count == 0;
                        pane.TextAlign = ContentAlignment.MiddleLeft;
                    }
                    else
                    {
                        pane.Text = GetDefaultText(WFCCommandId.From(indicator));
                        commands.Add(pane, indicator);
                    }
                    Items.Add(pane);
                }
            }
            finally
            {
                ResumeLayout();
            }
            if (FindForm() is WFCFrame frame)
                frame.AttachStatusBar(this);
        }

#if !WINDOWS
        private WFCFrame? frame;

        /// <inheritdoc/>
        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            // Majorsilence.Forms does not tell a form when it gets or loses a control.
            ApplyVisualManager();
            WFCFrame? previous = frame;
            frame = FindForm() as WFCFrame;
            if (frame == previous)
                return;
            previous?.OnStatusBarRemoved();
            frame?.OnStatusBarAdded(this);
        }
#endif

        /// <summary>Finds the pane that <see cref="SetIndicators"/> created for a command.</summary>
        /// <param name="command">The command.</param>
        /// <returns>The zero-based index of the pane, or -1.</returns>
        public int CommandToIndex(Enum command)
        {
            int commandId = WFCCommandId.From(command);
            return commands.FirstOrDefault(entry => WFCCommandId.From(entry.Value) == commandId).Key is { } pane
                ? Items.IndexOf(pane)
                : -1;
        }

        /// <summary>Gets the text of a pane.</summary>
        /// <param name="index">The zero-based index of the pane.</param>
        /// <returns>The text, also if it is hidden because the pane is disabled.</returns>
        public string GetPaneText(int index) => Items[index].Text ?? string.Empty;

        /// <summary>Sets the text of a pane.</summary>
        /// <param name="index">The zero-based index of the pane.</param>
        /// <param name="text">The new text.</param>
        public void SetPaneText(int index, string text) => Items[index].Text = text;

        /// <summary>Sets the width of a pane, which otherwise depends on its text.</summary>
        /// <param name="index">The zero-based index of the pane.</param>
        /// <param name="width">The width in pixels.</param>
        public void SetPaneWidth(int index, int width)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(width);
            ToolStripItem pane = (ToolStripItem)Items[index];
            pane.AutoSize = false;
            pane.Width = width;
        }

        internal void Attach(WFCFrame frame)
        {
            foreach ((ToolStripItem pane, Enum command) in commands)
                frame.BindCommand(pane, command);
        }

        private static string GetDefaultText(int commandId) => commandId switch
        {
            WFCCommandId.IndicatorCaps => "CAP",
            WFCCommandId.IndicatorNum => "NUM",
            WFCCommandId.IndicatorScroll => "SCRL",
            WFCCommandId.IndicatorOverwrite => "OVR",
            _ => string.Empty
        };
    }

    /// <summary>
    /// A label in a status bar that hides its text while it is disabled, like a pane of the MFC <c>CStatusBar</c> class.
    /// </summary>
    /// <remarks>
    /// Give it a command such as <see cref="WFCCommand.IndicatorCaps"/>, and the frame enables it while the key is on.
    /// </remarks>
#if WINDOWS
    [ToolStripItemDesignerAvailability(ToolStripItemDesignerAvailability.StatusStrip)]
#endif
    public class WFCStatusBarPane : ToolStripStatusLabel
    {
#if WINDOWS // Majorsilence.Forms does not call OnPaint for items, and shows the text in gray.
        /// <inheritdoc/>
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Enabled || Owner is not { } owner)
                base.OnPaint(e);
            else
                owner.Renderer!.DrawToolStripStatusLabelBackground(new ToolStripItemRenderEventArgs(e.Graphics, this));
        }
#endif
    }
}
