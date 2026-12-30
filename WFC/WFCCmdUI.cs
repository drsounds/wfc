namespace DrSounds.WFC
{
    /// <summary>
    /// Lets an update handler set the state of a menu item, toolbar button, or status label, like the MFC
    /// <c>CCmdUI</c> class.
    /// </summary>
    /// <remarks>
    /// The frame also calls update handlers without an item, to check that a command is enabled before it executes
    /// it. The methods that change the appearance then have no effect.
    /// </remarks>
    public sealed class WFCCmdUI
    {
        private readonly WFCToolBarCtrl? toolBarCtrl;

        internal WFCCmdUI(int commandId, ToolStripItem? item, WFCToolBarCtrl? toolBarCtrl)
        {
            CommandId = commandId;
            Item = item;
            Enabled = item?.Enabled ?? true;
            this.toolBarCtrl = toolBarCtrl;
        }

        /// <summary>Gets the command identifier.</summary>
        public int CommandId { get; }

        /// <summary>Gets the item to update, or null if the frame only asks whether the command is enabled.</summary>
        public ToolStripItem? Item { get; }

        /// <summary>Gets whether the command is enabled, as far as handlers have decided.</summary>
        public bool Enabled { get; private set; }

        /// <summary>Whether a handler called <see cref="Enable"/>.</summary>
        internal bool EnableChanged { get; private set; }

        /// <summary>Whether the last handler called <see cref="ContinueRouting"/>.</summary>
        internal bool RoutingContinued { get; set; }

        /// <summary>Gets whether this is a certain command.</summary>
        /// <param name="command">The command to compare with.</param>
        /// <returns>Whether the identifiers are equal.</returns>
        public bool Is(Enum command) => WFCCommandId.From(command) == CommandId;

        /// <summary>Enables or disables the item. A disabled command is not executed either.</summary>
        /// <param name="enable">Whether to enable the item.</param>
        public void Enable(bool enable = true)
        {
            Enabled = enable;
            EnableChanged = true;
            if (Item is not null && Item.Enabled != enable)
                Item.Enabled = enable;
        }

        /// <summary>Checks or unchecks the item. Has no effect on items that cannot be checked.</summary>
        /// <param name="check">Whether to check the item.</param>
        public void SetCheck(bool check = true) => SetCheck(check ? CheckState.Checked : CheckState.Unchecked);

        /// <summary>Sets the check state of the item. Has no effect on items that cannot be checked.</summary>
        /// <param name="state">The new check state.</param>
        public void SetCheck(CheckState state)
        {
            if (Item is ToolStripMenuItem menuItem)
                menuItem.CheckState = state;
            else if (Item is not null && toolBarCtrl is not null)
                toolBarCtrl.SetCheckState(Item, state);
            else if (Item is ToolStripButton button)
                button.CheckState = state;
        }

        /// <summary>Checks or unchecks an item that is one of several choices. Menus show a check mark, not a bullet.</summary>
        /// <param name="on">Whether this item is the current choice.</param>
        public void SetRadio(bool on = true) => SetCheck(on);

        /// <summary>Sets the text of the item.</summary>
        /// <param name="text">The new text.</param>
        public void SetText(string text)
        {
            if (Item is null || Item.Text == text)
                return;
            if (toolBarCtrl is not null)
                toolBarCtrl.SetItemText(Item, text);
            else
                Item.Text = text;
        }

        /// <summary>Offers the update to the next object on the command route too.</summary>
        public void ContinueRouting() => RoutingContinued = true;
    }
}
