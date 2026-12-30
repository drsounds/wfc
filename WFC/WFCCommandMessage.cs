namespace DrSounds.WFC
{
    /// <summary>Specifies what a <see cref="WFCCommandMessage"/> asks for, like the notification codes of MFC.</summary>
    public enum WFCCommandMessageKind
    {
        /// <summary>Execute the command (<c>CN_COMMAND</c>).</summary>
        Command,
        /// <summary>Update the state of an item (<c>CN_UPDATE_COMMAND_UI</c>).</summary>
        UpdateCommandUI,
        /// <summary>Find out whether something handles the command, without executing it (<c>AFX_CMDHANDLERINFO</c>).</summary>
        QueryHandler
    }

    /// <summary>A message on the command route: the active view, its document, the frame, and the application.</summary>
    public sealed class WFCCommandMessage
    {
        internal WFCCommandMessage(WFCCommandMessageKind kind, int commandId, ToolStripItem? item = null, WFCCmdUI? cmdUI = null)
        {
            Kind = kind;
            CommandId = commandId;
            Item = item;
            CmdUI = cmdUI;
        }

        /// <summary>Gets what the message asks for.</summary>
        public WFCCommandMessageKind Kind { get; }

        /// <summary>Gets the command identifier.</summary>
        public int CommandId { get; }

        /// <summary>Gets the menu item or toolbar button of the command, or null if it has none.</summary>
        public ToolStripItem? Item { get; }

        /// <summary>Gets the state to update for <see cref="WFCCommandMessageKind.UpdateCommandUI"/>; otherwise null.</summary>
        public WFCCmdUI? CmdUI { get; }

        /// <summary>Gets whether this is a certain command.</summary>
        /// <param name="command">The command to compare with.</param>
        /// <returns>Whether the identifiers are equal.</returns>
        public bool Is(Enum command) => WFCCommandId.From(command) == CommandId;
    }
}
