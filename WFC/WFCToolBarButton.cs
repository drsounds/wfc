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
        private readonly int commandId;
        private readonly Enum? command;

        /// <summary>Gets the command identifier. Zero means that the button has no command.</summary>
        /// <remarks>Set either this or <see cref="Command"/>, which sets both.</remarks>
        public int CommandId
        {
            get => commandId;
            init
            {
                commandId = value;
                if (command is not null && WFCCommandId.From(command) != value)
                    command = null;
            }
        }

        /// <summary>Gets the command as an enum value, or null if the button was created with <see cref="CommandId"/>.</summary>
        /// <remarks>
        /// On a toolbar of a <see cref="WFCFrame"/>, a button that has an enum value follows the rule of MFC: it is
        /// disabled while nothing on the command route handles its command. This does not apply if the toolbar has a
        /// handler for <see cref="WFCToolBar.Command"/>. Other buttons keep their state.
        /// </remarks>
        public Enum? Command
        {
            get => command;
            init
            {
                command = value;
                commandId = value is null ? 0 : WFCCommandId.From(value);
            }
        }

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

    /// <summary>Provides the command identifier of an event of a toolbar button or menu item.</summary>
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

    /// <summary>Lets a handler update the state of a toolbar button or menu item, like the MFC <c>CCmdUI</c> class.</summary>
    public sealed class WFCToolBarUpdateEventArgs : WFCToolBarCommandEventArgs
    {
        internal WFCToolBarUpdateEventArgs(WFCToolBarCtrl? toolBarCtrl, int commandId, ToolStripItem item)
            : base(commandId, item)
        {
            CmdUI = new WFCCmdUI(commandId, item, toolBarCtrl);
        }

        /// <summary>Gets the object that the handlers of a <see cref="WFCCommandMap"/> receive for the same item.</summary>
        public WFCCmdUI CmdUI { get; }

        /// <summary>Enables or disables the item.</summary>
        /// <param name="enable">Whether to enable the item.</param>
        public void Enable(bool enable = true) => CmdUI.Enable(enable);

        /// <summary>Sets the check state of the item. Has no effect on items that cannot be checked.</summary>
        /// <param name="state">The new check state.</param>
        public void SetCheck(CheckState state = CheckState.Checked) => CmdUI.SetCheck(state);

        /// <summary>Sets the text of the item.</summary>
        /// <param name="text">The new text.</param>
        public void SetText(string text) => CmdUI.SetText(text);
    }
}
