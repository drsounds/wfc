namespace DrSounds.WFC
{
    /// <summary>
    /// Receives the user interface that a <see cref="WFCFeature"/> adds to a frame. Everything is recorded, and removed
    /// again when the feature is.
    /// </summary>
    public sealed class WFCFrameContext
    {
        private readonly Stack<Action> undo = new();
        private readonly Stack<Action> cleanup = new();

        internal WFCFrameContext(WFCFrame frame) => Frame = frame;

        /// <summary>Gets the frame.</summary>
        public WFCFrame Frame { get; }

        /// <summary>Gets the application.</summary>
        public WFCApp App => Frame.App;

        /// <summary>Adds an item to the menu of the frame and to the menus of its document types.</summary>
        /// <param name="menu">
        /// The text of the menu, such as "View" or "&amp;Tools". It is created before <b>Window</b> and <b>Help</b> if it does
        /// not exist. The ampersand does not matter for finding a menu.
        /// </param>
        /// <param name="command">The command, usually from <see cref="WFCAspect.RegisterCommand"/>.</param>
        /// <param name="text">The text of the item.</param>
        /// <param name="shortcutKeys">The shortcut.</param>
        public void AddMenuCommand(string menu, Enum command, string text, Keys shortcutKeys = Keys.None)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(menu);
            ArgumentNullException.ThrowIfNull(command);
            ArgumentException.ThrowIfNullOrEmpty(text);
            WFCMenuContribution contribution = new(menu, command, text, shortcutKeys);
            Frame.AddMenuContribution(contribution);
            undo.Push(() => Frame.RemoveMenuContribution(contribution));
        }

        /// <summary>Adds a key for a command, like <see cref="WFCFrame.AddAccelerator"/>.</summary>
        /// <param name="keys">The key with its modifiers.</param>
        /// <param name="command">The command.</param>
        /// <exception cref="InvalidOperationException">The key already has a command.</exception>
        public void AddAccelerator(Keys keys, Enum command)
        {
            if (Frame.HasAccelerator(keys))
                throw new InvalidOperationException($"The key {keys} already has a command.");
            Frame.AddAccelerator(keys, command);
            undo.Push(() => Frame.RemoveAccelerator(keys));
        }

        /// <summary>Docks a toolbar in a new row. It is disposed with the frame or when the feature is removed.</summary>
        /// <param name="toolBar">
        /// The toolbar. Create it for each frame. Its <see cref="WFCToolBar.Name"/> identifies it in the user's layout.
        /// </param>
        /// <param name="side">The side to dock to.</param>
        /// <returns>The band of the toolbar.</returns>
        public WFCReBarBand AddToolBar(WFCToolBar toolBar, DockStyle side = DockStyle.Top)
        {
            WFCReBarBand band = Frame.DockControlBar(toolBar, side);
            undo.Push(() => Frame.RemoveControlBar(toolBar));
            return band;
        }

        /// <summary>Docks a pane. It is disposed with the frame or when the feature is removed.</summary>
        /// <param name="pane">
        /// The pane. Create it for each frame. Its <see cref="Control.Name"/> identifies it in the user's layout.
        /// </param>
        /// <param name="side">The side to dock to.</param>
        public void AddPane(WFCDockablePane pane, DockStyle side = DockStyle.Left)
        {
            Frame.DockPane(pane, side);
            undo.Push(() => Frame.RemovePane(pane));
        }

        /// <summary>
        /// Adds an action that releases something, such as an event handler, when the frame closes or the feature is
        /// removed.
        /// </summary>
        /// <param name="action">The action.</param>
        public void OnDetach(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            cleanup.Push(action);
        }

        internal void Undo()
        {
            FrameClosed();
            while (undo.TryPop(out Action? action))
                WFCAspectContext.Try(action);
        }

        /// <summary>Releases what does not belong to the frame.</summary>
        internal void FrameClosed()
        {
            while (cleanup.TryPop(out Action? action))
                WFCAspectContext.Try(action);
        }
    }
}
