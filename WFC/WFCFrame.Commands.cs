using System.ComponentModel;

namespace DrSounds.WFC
{
    public partial class WFCFrame
    {
        /// <param name="CommandId">The command identifier of the item.</param>
        /// <param name="DisableIfNoHandler">Whether to disable the item while nothing handles its command.</param>
        private readonly record struct CommandBinding(int CommandId, bool DisableIfNoHandler);

        private readonly Dictionary<ToolStripItem, CommandBinding> boundItems = new();
        private readonly HashSet<ToolStripItem> hookedItems = new();
#if WINDOWS
        private readonly HashSet<ToolStripDropDown> trackedMenus = new();
#else
        private readonly HashSet<ToolStripItem> trackedMenus = new();
#endif
        private readonly Dictionary<Keys, int> accelerators = new();

        /// <summary>
        /// Gets the commands that this frame handles, like the message map of an MFC class. Fill it in the constructor.
        /// </summary>
        [Browsable(false)]
        protected WFCCommandMap CommandMap { get; } = new();

        /// <summary>
        /// Offers a command to the active view, its document, this frame, and the application, in this order, like the
        /// MFC <c>CFrameWnd::OnCmdMsg</c> method. While a <see cref="WFCDockablePane"/> has the focus, it is offered the
        /// command first. The first handler ends the route.
        /// </summary>
        /// <param name="message">The command, or a question about it.</param>
        /// <returns>Whether the message was handled.</returns>
        public virtual bool OnCmdMsg(WFCCommandMessage message) =>
            paneManager?.FocusedPane?.OnCmdMsg(message) == true ||
            ActiveView?.OnCmdMsg(message) == true || CommandMap.Dispatch(message) || App?.OnCmdMsg(message) == true;

        /// <summary>
        /// Connects a menu item, or an item of a menu or status strip, to a command. Choosing the item executes the
        /// command, and its update handler sets the state of the item.
        /// </summary>
        /// <param name="item">
        /// The item to connect. Do not use this for the buttons of a <see cref="WFCToolBar"/>, which are connected by
        /// their command.
        /// </param>
        /// <param name="command">The command.</param>
        /// <remarks>
        /// As in MFC, the items of a menu are updated when it opens, and other items when the application is idle. An
        /// item is disabled while nothing on the command route handles its command, except for a status label. The command is updated again before
        /// a shortcut key executes it, so shortcuts do not depend on the state that a menu had when it was last open.
        /// </remarks>
        public void BindCommand(ToolStripItem item, Enum command) =>
            BindCommand(item, command, item is not ToolStripStatusLabel);

        /// <summary>Appends a menu item that is connected to a command.</summary>
        /// <param name="menu">The menu to append to.</param>
        /// <param name="command">The command.</param>
        /// <param name="text">The text of the item.</param>
        /// <param name="shortcutKeys">The shortcut, like an entry of an <c>ACCELERATORS</c> resource.</param>
        /// <returns>The new item.</returns>
        /// <exception cref="InvalidEnumArgumentException"><paramref name="shortcutKeys"/> is not a valid shortcut.</exception>
        public ToolStripMenuItem AddMenuCommand(ToolStripDropDownItem menu, Enum command, string text,
            Keys shortcutKeys = Keys.None)
        {
            ArgumentNullException.ThrowIfNull(menu);
            ToolStripMenuItem item = new(text) { ShortcutKeys = shortcutKeys };
            BindCommand(item, command);
            menu.DropDownItems.Add(item);
            return item;
        }

        /// <summary>
        /// Connects a key to a command, like an entry of an MFC <c>ACCELERATORS</c> table. The command does not need a menu
        /// item, and can have several keys.
        /// </summary>
        /// <param name="keys">
        /// The key with its modifiers, such as <c>Keys.Control | Keys.D1</c>. Any key is allowed, also without a modifier. It
        /// replaces an earlier accelerator, and takes precedence over a menu item with the same shortcut.
        /// </param>
        /// <param name="command">The command. As for a menu item, the key does nothing while it is disabled.</param>
        public void AddAccelerator(Keys keys, Enum command)
        {
            ArgumentOutOfRangeException.ThrowIfEqual((int)(keys & Keys.KeyCode), 0, nameof(keys));
            int commandId = WFCCommandId.From(command);
            ArgumentOutOfRangeException.ThrowIfZero(commandId, nameof(command));
            accelerators[keys] = commandId;
        }

        /// <summary>Removes a key that was added with <see cref="AddAccelerator"/>.</summary>
        /// <param name="keys">The key with its modifiers.</param>
        /// <returns>Whether the key was an accelerator.</returns>
        public bool RemoveAccelerator(Keys keys) => accelerators.Remove(keys);

        /// <summary>Executes a command as if the user had chosen it, like sending <c>WM_COMMAND</c> to an MFC frame.</summary>
        /// <param name="command">The command.</param>
        /// <returns>Whether something handled the command. A command that is disabled is not executed.</returns>
        public bool ExecuteCommand(Enum command)
        {
            using ToolStripMenuItem item = new();
            WFCToolBarCommandEventArgs e = new(WFCCommandId.From(command), item);
            OnCommand(e);
            return e.Handled;
        }

        /// <summary>
        /// Handles a command from any menu or toolbar of the frame, after the <see cref="WFCToolBar.Command"/> event.
        /// The base implementation sends it along the command route with <see cref="OnCmdMsg"/>, unless its update
        /// handler disables it, and then executes the commands of <see cref="WFCCommand"/> that nothing handled.
        /// </summary>
        /// <param name="e">The event data.</param>
        protected virtual void OnCommand(WFCToolBarCommandEventArgs e)
        {
            // The state of the item can be out of date.
            WFCCmdUI state = new(e.CommandId, null, null);
            OnCmdMsg(new WFCCommandMessage(WFCCommandMessageKind.UpdateCommandUI, e.CommandId, null, state));
            if (state is { EnableChanged: true, Enabled: false })
                return;

            if (OnCmdMsg(new WFCCommandMessage(WFCCommandMessageKind.Command, e.CommandId, e.Item))
                || ExecuteStandardCommand(e.CommandId))
                e.Handled = true;
        }

        /// <summary>
        /// Updates a menu item when its menu opens, or any other item when the application is idle, before the
        /// <see cref="WFCToolBar.UpdateCommandUI"/> event. The base implementation sends the update along the command
        /// route with <see cref="OnCmdMsg"/>, and then updates the commands of <see cref="WFCCommand"/> that nothing
        /// handled.
        /// </summary>
        /// <param name="e">The event data.</param>
        protected virtual void OnUpdateCommandUI(WFCToolBarUpdateEventArgs e)
        {
            OnCmdMsg(new WFCCommandMessage(WFCCommandMessageKind.UpdateCommandUI, e.CommandId, e.Item, e.CmdUI));
            if (!e.CmdUI.EnableChanged && !HasRoutedHandler(e.CommandId) && IsStandardCommandEnabled(e.CommandId) is { } enabled)
                e.Enable(enabled);
            if (e.CommandId == WFCCommandId.ViewStatusBar && !HasRoutedHandler(e.CommandId))
                e.CmdUI.SetCheck(StatusBar?.VisibleRequested == true);
            if (e.CommandId == WFCCommandId.ViewToolBar && !HasRoutedHandler(e.CommandId))
                e.CmdUI.SetCheck(MainToolBar?.Band.Visible == true);
            if (ToolBox is { } toolBox && toolBox.IsToolEnabled(e.CommandId) is not null && !HasRoutedHandler(e.CommandId))
                e.CmdUI.SetCheck(toolBox.ActiveTool.CommandId == e.CommandId);
        }

        /// <inheritdoc/>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // The event is static, so it may only refer to the frame while its window exists.
            WFCPlatform.Idle += Application_Idle;
#if WINDOWS
            if (!DesignMode)
                WFCPopupMenu.Attach(this);
#endif
            UpdateThemedFrame();
        }

        /// <inheritdoc/>
        protected override void OnHandleDestroyed(EventArgs e)
        {
            WFCPlatform.Idle -= Application_Idle;
#if WINDOWS
            themedFrame?.Reset();
#endif
            base.OnHandleDestroyed(e);
        }

        /// <summary>The toolbar of <c>ID_VIEW_TOOLBAR</c>.</summary>
        private WFCBarEntry? MainToolBar =>
            dockManager.Entries.FirstOrDefault(entry => entry is { ToolBar: not null, IsUserDefined: false, ToolBoxLayout: null });

        private bool HasRoutedHandler(int commandId) =>
            OnCmdMsg(new WFCCommandMessage(WFCCommandMessageKind.QueryHandler, commandId));

        private bool ExecuteStandardCommand(int commandId)
        {
            switch (commandId)
            {
                case WFCCommandId.FileNew: FileNew(); break;
                case WFCCommandId.FileOpen: FileOpen(); break;
                case WFCCommandId.FileClose: CloseActiveDocument(); break;
                case WFCCommandId.FileSave: FileSave(); break;
                case WFCCommandId.FileSaveAs: FileSaveAs(); break;
                case WFCCommandId.FilePrint: PrintActiveView(false); break;
                case WFCCommandId.FilePrintPreview: PrintActiveView(true); break;
                case WFCCommandId.FilePrintSetup: PrintSetup(); break;
                case WFCCommandId.EditUndo: ExecuteEdit(view => view.CanUndo, view => view.Undo()); break;
                case WFCCommandId.EditRedo: ExecuteEdit(view => view.CanRedo, view => view.Redo()); break;
                case WFCCommandId.EditCut: ExecuteEdit(view => view.CanCut, view => view.Cut()); break;
                case WFCCommandId.EditCopy: ExecuteEdit(view => view.CanCopy, view => view.Copy()); break;
                case WFCCommandId.EditPaste: ExecuteEdit(view => view.CanPaste, view => view.Paste()); break;
                case WFCCommandId.ViewToolBar:
                    if (MainToolBar is { } mainToolBar)
                        dockManager.Show(mainToolBar.ToolBar!, !mainToolBar.Band.Visible);
                    break;
                case WFCCommandId.ViewToolBars: break;
                case WFCCommandId.ToolsPreferences: ShowPreferencesDialog(); break;
                case WFCCommandId.ViewSkin: ShowSkinDialog(); break;
                case WFCCommandId.ViewStatusBar:
                    if (StatusBar is { } statusBar)
                        statusBar.Visible = !statusBar.VisibleRequested;
                    break;
                case WFCCommandId.WindowNew: NewWindow(); break;
                case WFCCommandId.WindowCascade: LayoutMdi(MdiLayout.Cascade); break;
                case WFCCommandId.WindowTileHorizontal: LayoutMdi(MdiLayout.TileHorizontal); break;
                case WFCCommandId.WindowTileVertical: LayoutMdi(MdiLayout.TileVertical); break;
                case WFCCommandId.WindowArrangeIcons: LayoutMdi(MdiLayout.ArrangeIcons); break;
                case WFCCommandId.AppExit: Close(); break;
                default: return ToolBox?.Execute(commandId) == true;
            }
            return true;
        }

        /// <summary>Gets whether a standard command is enabled, or null if the frame does not implement the command.</summary>
        private bool? IsStandardCommandEnabled(int commandId) => commandId switch
        {
            WFCCommandId.FileNew or WFCCommandId.FileOpen or WFCCommandId.FilePrintSetup or WFCCommandId.AppExit
                or WFCCommandId.ViewToolBars or WFCCommandId.ViewSkin => true,
            WFCCommandId.ToolsPreferences => App?.HasPreferences == true,
            WFCCommandId.ViewToolBar => MainToolBar is not null,
            WFCCommandId.ViewStatusBar => StatusBar is not null,
            WFCCommandId.IndicatorCaps => Control.IsKeyLocked(Keys.CapsLock),
            WFCCommandId.IndicatorNum => Control.IsKeyLocked(Keys.NumLock),
            WFCCommandId.IndicatorScroll => Control.IsKeyLocked(Keys.Scroll),
            WFCCommandId.IndicatorOverwrite => Control.IsKeyLocked(Keys.Insert),
            WFCCommandId.WindowNew => documentMode == WFCDocumentMode.Mdi && ActiveDocument is not null,
            WFCCommandId.WindowCascade or WFCCommandId.WindowTileHorizontal or WFCCommandId.WindowTileVertical
                or WFCCommandId.WindowArrangeIcons => documentMode == WFCDocumentMode.Mdi,
            WFCCommandId.FileClose or WFCCommandId.FileSave or WFCCommandId.FileSaveAs => ActiveDocument is not null,
            WFCCommandId.FilePrint or WFCCommandId.FilePrintPreview => ActiveView?.CanPrint == true,
            WFCCommandId.EditUndo => ActiveView?.CanUndo == true,
            WFCCommandId.EditRedo => ActiveView?.CanRedo == true,
            WFCCommandId.EditCut => ActiveView?.CanCut == true,
            WFCCommandId.EditCopy => ActiveView?.CanCopy == true,
            WFCCommandId.EditPaste => ActiveView?.CanPaste == true,
            _ => ToolBox?.IsToolEnabled(commandId)
        };

        /// <summary>
        /// Enables or disables an item whose handlers did not do it, depending on whether its command has a handler.
        /// This happens last, so that the state does not flicker.
        /// </summary>
        private void FinishUpdate(WFCToolBarUpdateEventArgs e, bool disableIfNoHandler)
        {
            if (e.Item.Owner is WFCToolBarCtrl toolBarCtrl)
                toolBarCtrl.SetCommandToolTip(e.Item, GetToolTipString(e.CommandId));
            if (e.CmdUI.EnableChanged)
                return;
            if (HasRoutedHandler(e.CommandId))
                e.Enable();
            else if (disableIfNoHandler)
                e.Enable(false);
        }

        private void BindCommand(ToolStripItem item, Enum command, bool disableIfNoHandler)
        {
            ArgumentNullException.ThrowIfNull(item);
            int commandId = WFCCommandId.From(command);
            ArgumentOutOfRangeException.ThrowIfZero(commandId, nameof(command));
            boundItems[item] = new CommandBinding(commandId, disableIfNoHandler);
            FillToolBarsMenu(item);
            if (!hookedItems.Add(item))
                return;

            item.Click += (_, _) =>
            {
                if (boundItems.TryGetValue(item, out CommandBinding binding))
                    OnCommand(new WFCToolBarCommandEventArgs(binding.CommandId, item));
            };
            WFCPlatform.AddDisposed(item, (_, _) =>
            {
                boundItems.Remove(item);
                hookedItems.Remove(item);
            });
#if WINDOWS
            item.OwnerChanged += (_, _) => TrackMenu(item.Owner);
            TrackMenu(item.Owner);
#else
            // In Majorsilence.Forms, the owner of an item in a menu is the menu bar, and the item above it opens the menu.
            item.OwnerChanged += (_, _) => TrackMenu(item.OwnerItem);
            TrackMenu(item.OwnerItem);
#endif
        }

#if WINDOWS
        private void TrackMenu(ToolStrip? owner)
        {
            if (owner is not ToolStripDropDown menu || !trackedMenus.Add(menu))
                return;
            menu.Opening += (_, _) => UpdateBoundItems(item => ReferenceEquals(item.Owner, menu));
            menu.Disposed += (_, _) => trackedMenus.Remove(menu);
        }
#else
        private void TrackMenu(ToolStripItem? owner)
        {
            if (owner is ToolStripDropDownItem menu && trackedMenus.Add(menu))
                menu.DropDownOpening += (_, _) => UpdateBoundItems(item => ReferenceEquals(item.OwnerItem, menu));
        }
#endif

        private void UpdateBoundItems(Func<ToolStripItem, bool> predicate)
        {
            foreach (ToolStripItem item in boundItems.Keys.Where(predicate).ToArray())
                UpdateBoundItem(item);
        }

        private void UpdateBoundItem(ToolStripItem item)
        {
            if (!boundItems.TryGetValue(item, out CommandBinding binding))
                return;
            FillToolBarsMenu(item);
            WFCToolBarUpdateEventArgs e = new(null, binding.CommandId, item);
            OnUpdateCommandUI(e);
            FinishUpdate(e, binding.DisableIfNoHandler);
        }

        /// <summary>Lists the toolbars in a menu item with <see cref="WFCCommand.ViewToolBars"/>.</summary>
        private void FillToolBarsMenu(ToolStripItem item)
        {
            // The arrow of a submenu is only shown if it has items, so this cannot wait until the submenu opens.
            if (item is ToolStripMenuItem menuItem && boundItems[item].CommandId == WFCCommandId.ViewToolBars)
                dockManager.FillMenu(menuItem.DropDownItems);
        }

        private void Application_Idle(object? sender, EventArgs e)
        {
            if (!Visible || DesignMode)
                return;
            UpdateBoundItems(item => item.Owner is not (null or ToolStripDropDown) && item.OwnerItem is null);
            UpdateMessage();
        }

        /// <summary>Executes the command of a shortcut. As in MFC, the shortcut of a disabled command does nothing.</summary>
        private bool ExecuteShortcut(Keys keys)
        {
            bool isAccelerator = accelerators.TryGetValue(keys, out int acceleratorId);
            if (isAccelerator)
            {
                using ToolStripMenuItem accelerator = new();
                WFCToolBarUpdateEventArgs e = new(null, acceleratorId, accelerator);
                OnUpdateCommandUI(e);
                FinishUpdate(e, true);
                if (accelerator.Enabled)
                {
                    OnCommand(new WFCToolBarCommandEventArgs(acceleratorId, accelerator));
                    return true;
                }
            }

            // An item of the application takes precedence over an earlier one of the frame, and the menu of the active
            // document over the menu of the frame.
            ToolStripMenuItem[] items = boundItems.Keys.OfType<ToolStripMenuItem>()
                .Where(item => item.Owner is not null && item.ShortcutKeys != Keys.None && item.ShortcutKeys == keys
                    && !IsInHiddenTemplateMenu(item))
                .Reverse()
                .OrderBy(item => shownTemplateMenu is not null && GetRoot(item) == shownTemplateMenu ? 0 : 1)
                .ToArray();
            if (items.Length == 0 && keys == (Keys.Control | Keys.Y))
            {
                items = boundItems.Where(entry => entry.Value.CommandId == WFCCommandId.EditRedo && entry.Key.Owner is not null)
                    .Select(entry => entry.Key).OfType<ToolStripMenuItem>().Take(1).ToArray();
            }

            foreach (ToolStripMenuItem item in items)
            {
                UpdateBoundItem(item);
                if (item.Enabled && boundItems.TryGetValue(item, out CommandBinding binding))
                {
                    OnCommand(new WFCToolBarCommandEventArgs(binding.CommandId, item));
                    return true;
                }
            }
            // A form can contain controls with shortcuts of their own, such as Ctrl+C in a grid.
            return (isAccelerator || items.Length > 0) && ActiveView is not WFCFormView && paneManager.FocusedPane is null;
        }

        private void BindStandardCommands()
        {
            // The application may have added a Click handler to About instead of handling the command.
            foreach ((ToolStripMenuItem item, WFCCommand command) in standardMenu.Commands)
                BindCommand(item, command, command != WFCCommand.AppAbout);
        }

        /// <summary>Connects the toolbars and commands that were designed in the Windows Forms designer.</summary>
        internal void ConnectDesignedItem(ToolStripItem item, Enum command)
        {
            if (item.Owner is WFCToolBarCtrl { DockManager: not null } toolBarCtrl)
                toolBarCtrl.SetCmdID(toolBarCtrl.Items.IndexOf(item), command);
            else
                BindCommand(item, command);
        }

        internal void DisconnectDesignedItem(ToolStripItem item)
        {
            if (item.Owner is WFCToolBarCtrl { DockManager: not null } toolBarCtrl)
                toolBarCtrl.SetCmdID(toolBarCtrl.Items.IndexOf(item), 0);
            else
                UnbindCommand(item);
        }

        private void UnbindCommand(ToolStripItem item) => boundItems.Remove(item);
    }
}
