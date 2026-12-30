namespace DrSounds.WFC
{
    /// <summary>Specifies the kind of a toolbar button, like the MFC <c>TBSTYLE_*</c> button styles.</summary>
    [Flags]
    public enum WFCToolBarButtonStyle
    {
        /// <summary>A standard push button.</summary>
        Button = 0x00,
        /// <summary>A gap between groups of buttons. Cannot be combined with other styles.</summary>
        Separator = 0x01,
        /// <summary>A button that toggles between checked and unchecked when clicked.</summary>
        Check = 0x02,
        /// <summary>A member of a run of adjacent buttons. Combine with <see cref="Check"/> for radio behavior.</summary>
        Group = 0x04,
        /// <summary>A check button that unchecks the other buttons of its group when it is checked.</summary>
        CheckGroup = Check | Group,
        /// <summary>A button with a drop-down arrow. Cannot be combined with other styles.</summary>
        DropDown = 0x08
    }

    /// <summary>Specifies the state of a toolbar button, like the MFC <c>TBSTATE_*</c> flags.</summary>
    [Flags]
    public enum WFCToolBarButtonState
    {
        /// <summary>The button is visible but disabled.</summary>
        None = 0x00,
        /// <summary>The button is checked.</summary>
        Checked = 0x01,
        /// <summary>The button is drawn pressed.</summary>
        Pressed = 0x02,
        /// <summary>The button accepts user input.</summary>
        Enabled = 0x04,
        /// <summary>The button is not shown.</summary>
        Hidden = 0x08,
        /// <summary>The button is neither checked nor unchecked.</summary>
        Indeterminate = 0x10
    }

    /// <summary>Describes a toolbar button, like the MFC <c>TBBUTTON</c> structure.</summary>
    public sealed record WFCToolBarButton
    {
        /// <summary>Gets the command identifier. Zero means that the button has no command.</summary>
        public int CommandId { get; init; }

        /// <summary>Gets the index of the button's image in the image list, or -1 for no image.</summary>
        public int ImageIndex { get; init; } = -1;

        /// <summary>Gets the button's image, which takes precedence over <see cref="ImageIndex"/>. The caller keeps ownership.</summary>
        public Image? Image { get; init; }

        /// <summary>Gets the button's style.</summary>
        public WFCToolBarButtonStyle Style { get; init; }

        /// <summary>Gets the button's state. Buttons are enabled by default.</summary>
        public WFCToolBarButtonState State { get; init; } = WFCToolBarButtonState.Enabled;

        /// <summary>Gets the text shown on the button.</summary>
        public string Text { get; init; } = string.Empty;

        /// <summary>Gets the tooltip, or null to use <see cref="Text"/>.</summary>
        public string? ToolTipText { get; init; }

        /// <summary>Creates a separator.</summary>
        /// <returns>A description of a separator.</returns>
        public static WFCToolBarButton Separator() => new() { Style = WFCToolBarButtonStyle.Separator };
    }

    /// <summary>Provides the command identifier of a toolbar event.</summary>
    /// <param name="commandId">The command identifier of the button.</param>
    /// <param name="item">The item that represents the button.</param>
    public class WFCToolBarCommandEventArgs(int commandId, ToolStripItem item) : EventArgs
    {
        /// <summary>Gets the command identifier of the button.</summary>
        public int CommandId { get; } = commandId;

        /// <summary>Gets the item that represents the button.</summary>
        public ToolStripItem Item { get; } = item;

        /// <summary>
        /// Gets or sets whether the event has been handled. Set this for an identifier of <see cref="WFCCommandId"/>
        /// to replace the frame's own implementation.
        /// </summary>
        public bool Handled { get; set; }
    }

    /// <summary>Lets a handler update the state of a toolbar button, like the MFC <c>CCmdUI</c> class.</summary>
    public sealed class WFCToolBarUpdateEventArgs : WFCToolBarCommandEventArgs
    {
        private readonly WFCToolBarCtrl toolBarCtrl;

        internal WFCToolBarUpdateEventArgs(WFCToolBarCtrl toolBarCtrl, int commandId, ToolStripItem item)
            : base(commandId, item)
        {
            this.toolBarCtrl = toolBarCtrl;
        }

        /// <summary>Enables or disables the button.</summary>
        /// <param name="enable">Whether to enable the button.</param>
        public void Enable(bool enable = true)
        {
            if (Item.Enabled != enable)
                Item.Enabled = enable;
        }

        /// <summary>Sets the check state of the button. Has no effect on items that cannot be checked.</summary>
        /// <param name="state">The new check state.</param>
        public void SetCheck(CheckState state = CheckState.Checked) => toolBarCtrl.SetCheckState(Item, state);

        /// <summary>Sets the text of the button.</summary>
        /// <param name="text">The new text.</param>
        public void SetText(string text)
        {
            if (Item.Text != text)
                toolBarCtrl.SetItemText(Item, text);
        }
    }
}
