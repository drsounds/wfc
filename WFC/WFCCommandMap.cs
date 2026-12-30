namespace DrSounds.WFC
{
    /// <summary>
    /// The commands that a view, document, frame, or application handles, like an MFC message map with
    /// <c>ON_COMMAND</c> and <c>ON_UPDATE_COMMAND_UI</c>.
    /// </summary>
    /// <remarks>
    /// Identify commands with enum values, or with integers. A later handler for the same command replaces an earlier
    /// one, so a derived class can replace the handlers of its base class.
    /// </remarks>
    public sealed class WFCCommandMap
    {
        private readonly record struct HandlerRange<THandler>(int First, int Last, THandler Handler);

        private readonly Dictionary<int, Action<WFCCommandMessage>> commands = new();
        private readonly Dictionary<int, Action<WFCCmdUI>> updates = new();
        private readonly List<HandlerRange<Action<WFCCommandMessage>>> commandRanges = new();
        private readonly List<HandlerRange<Action<WFCCmdUI>>> updateRanges = new();

        /// <summary>Handles a command, like <c>ON_COMMAND</c>.</summary>
        /// <param name="command">The command.</param>
        /// <param name="handler">Executes the command.</param>
        /// <returns>This map.</returns>
        public WFCCommandMap OnCommand(Enum command, Action handler) => OnCommand(WFCCommandId.From(command), handler);

        /// <summary>Handles a command with access to its menu item or toolbar button.</summary>
        /// <param name="command">The command.</param>
        /// <param name="handler">Executes the command.</param>
        /// <returns>This map.</returns>
        public WFCCommandMap OnCommand(Enum command, Action<WFCCommandMessage> handler) =>
            OnCommand(WFCCommandId.From(command), handler);

        /// <summary>Handles a command that has an integer identifier.</summary>
        /// <param name="commandId">The command identifier.</param>
        /// <param name="handler">Executes the command.</param>
        /// <returns>This map.</returns>
        public WFCCommandMap OnCommand(int commandId, Action handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            return OnCommand(commandId, _ => handler());
        }

        /// <summary>Handles a command that has an integer identifier, with access to its menu item or toolbar button.</summary>
        /// <param name="commandId">The command identifier.</param>
        /// <param name="handler">Executes the command.</param>
        /// <returns>This map.</returns>
        public WFCCommandMap OnCommand(int commandId, Action<WFCCommandMessage> handler)
        {
            ArgumentOutOfRangeException.ThrowIfZero(commandId);
            ArgumentNullException.ThrowIfNull(handler);
            commands[commandId] = handler;
            return this;
        }

        /// <summary>Updates the items of a command, like <c>ON_UPDATE_COMMAND_UI</c>.</summary>
        /// <param name="command">The command.</param>
        /// <param name="handler">
        /// Sets the state of an item. It must be fast, because it runs when the application is idle. If it does not call
        /// <see cref="WFCCmdUI.Enable"/>, the item is enabled while something on the route handles the command.
        /// </param>
        /// <returns>This map.</returns>
        public WFCCommandMap OnUpdateCommandUI(Enum command, Action<WFCCmdUI> handler) =>
            OnUpdateCommandUI(WFCCommandId.From(command), handler);

        /// <summary>Updates the items of a command that has an integer identifier.</summary>
        /// <param name="commandId">The command identifier.</param>
        /// <param name="handler">Sets the state of an item.</param>
        /// <returns>This map.</returns>
        public WFCCommandMap OnUpdateCommandUI(int commandId, Action<WFCCmdUI> handler)
        {
            ArgumentOutOfRangeException.ThrowIfZero(commandId);
            ArgumentNullException.ThrowIfNull(handler);
            updates[commandId] = handler;
            return this;
        }

        /// <summary>Handles all commands of a range, like <c>ON_COMMAND_RANGE</c>.</summary>
        /// <typeparam name="TCommand">The enum that declares the commands.</typeparam>
        /// <param name="first">The first command.</param>
        /// <param name="last">The last command, which is included.</param>
        /// <param name="handler">Executes the command that it receives.</param>
        /// <returns>This map.</returns>
        public WFCCommandMap OnCommandRange<TCommand>(TCommand first, TCommand last, Action<TCommand> handler)
            where TCommand : struct, Enum
        {
            ArgumentNullException.ThrowIfNull(handler);
            return OnCommandRange(WFCCommandId.From(first), WFCCommandId.From(last),
                id => handler(WFCCommandId.To<TCommand>(id)));
        }

        /// <summary>Handles all commands of a range of integer identifiers.</summary>
        /// <param name="firstId">The first command identifier.</param>
        /// <param name="lastId">The last command identifier, which is included.</param>
        /// <param name="handler">Executes the command that it receives.</param>
        /// <returns>This map.</returns>
        public WFCCommandMap OnCommandRange(int firstId, int lastId, Action<int> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            Add(commandRanges, firstId, lastId, message => handler(message.CommandId));
            return this;
        }

        /// <summary>Updates the items of all commands of a range, like <c>ON_UPDATE_COMMAND_UI_RANGE</c>.</summary>
        /// <typeparam name="TCommand">The enum that declares the commands.</typeparam>
        /// <param name="first">The first command.</param>
        /// <param name="last">The last command, which is included.</param>
        /// <param name="handler">Sets the state of an item of the command that it receives.</param>
        /// <returns>This map.</returns>
        public WFCCommandMap OnUpdateCommandUIRange<TCommand>(TCommand first, TCommand last, Action<TCommand, WFCCmdUI> handler)
            where TCommand : struct, Enum
        {
            ArgumentNullException.ThrowIfNull(handler);
            return OnUpdateCommandUIRange(WFCCommandId.From(first), WFCCommandId.From(last),
                cmdUI => handler(WFCCommandId.To<TCommand>(cmdUI.CommandId), cmdUI));
        }

        /// <summary>Updates the items of all commands of a range of integer identifiers.</summary>
        /// <param name="firstId">The first command identifier.</param>
        /// <param name="lastId">The last command identifier, which is included.</param>
        /// <param name="handler">Sets the state of an item.</param>
        /// <returns>This map.</returns>
        public WFCCommandMap OnUpdateCommandUIRange(int firstId, int lastId, Action<WFCCmdUI> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            Add(updateRanges, firstId, lastId, handler);
            return this;
        }

        /// <summary>Calls the handler for a message. A handler for a single command takes precedence over a range.</summary>
        /// <param name="message">The message.</param>
        /// <returns>Whether there was a handler that ends the route.</returns>
        public bool Dispatch(WFCCommandMessage message)
        {
            ArgumentNullException.ThrowIfNull(message);
            if (message is { Kind: WFCCommandMessageKind.UpdateCommandUI, CmdUI: { } cmdUI })
            {
                if (Find(updates, updateRanges, message.CommandId) is not { } update)
                    return false;
                cmdUI.RoutingContinued = false;
                update(cmdUI);
                return !cmdUI.RoutingContinued;
            }

            if (Find(commands, commandRanges, message.CommandId) is not { } command)
                return false;
            if (message.Kind == WFCCommandMessageKind.Command)
                command(message);
            return true;
        }

        private static void Add<THandler>(List<HandlerRange<THandler>> ranges, int firstId, int lastId, THandler handler)
        {
            ArgumentOutOfRangeException.ThrowIfZero(firstId);
            ArgumentOutOfRangeException.ThrowIfLessThan(lastId, firstId);
            ranges.Add(new HandlerRange<THandler>(firstId, lastId, handler));
        }

        private static THandler? Find<THandler>(Dictionary<int, THandler> single, List<HandlerRange<THandler>> ranges,
            int commandId) where THandler : class =>
            single.GetValueOrDefault(commandId)
            ?? ranges.FindLast(range => commandId >= range.First && commandId <= range.Last).Handler;
    }
}
