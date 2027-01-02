using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace DrSounds.WFC
{
    public partial class WFCFrame
    {
        private readonly Dictionary<int, (string Description, string? ToolTip)> messageStrings = new();
        private string idleMessage = "Ready";
        /// <summary>The command that the status bar describes, or zero for the idle message.</summary>
        private int describedCommandId;

        /// <summary>
        /// Gets the status bar, or null if no <see cref="WFCStatusBar"/> has been added to the
        /// <see cref="Control.Controls"/> of the frame.
        /// </summary>
        [Browsable(false)]
        public WFCStatusBar? StatusBar => Controls.OfType<WFCStatusBar>().FirstOrDefault();

        /// <summary>
        /// Gets or sets the message while no command is selected (<c>AFX_IDS_IDLEMESSAGE</c>). The frame shows it in a
        /// <see cref="WFCStatusBar"/>.
        /// </summary>
        [Category("WFC")]
        [Description("The message of the status bar while no command is selected.")]
        [DefaultValue("Ready")]
        [Localizable(true)]
        [AllowNull]
        public string IdleMessage
        {
            get => idleMessage;
            set
            {
                idleMessage = value ?? string.Empty;
                if (describedCommandId == 0)
                    SetMessageText(idleMessage);
            }
        }

        /// <summary>
        /// Sets the description of a command for the status bar, and the tooltip for its toolbar buttons, like an entry
        /// of an MFC string table. The commands of <see cref="WFCCommand"/> have descriptions, which this replaces.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="description">
        /// The description. It can contain the tooltip after a line feed, as in MFC: <c>"Open a document\nOpen"</c>.
        /// </param>
        /// <param name="toolTip">
        /// The tooltip, or null for the one in <paramref name="description"/>. A button that has a tooltip of its own keeps it.
        /// </param>
        public void SetMessageString(Enum command, string description, string? toolTip = null)
        {
            ArgumentNullException.ThrowIfNull(description);
            messageStrings[WFCCommandId.From(command)] = Split(description, toolTip);
        }

        /// <summary>
        /// Gets the description of a command for the status bar, like <c>CFrameWnd::GetMessageString</c>. Override this to load
        /// it from a resource.
        /// </summary>
        /// <param name="commandId">The command identifier.</param>
        /// <returns>The description, or null if the command has none.</returns>
        public virtual string? GetMessageString(int commandId) => FindMessageString(commandId)?.Description;

        /// <summary>Gets the tooltip for the toolbar buttons of a command that do not have one of their own.</summary>
        /// <param name="commandId">The command identifier.</param>
        /// <returns>The tooltip, or null if the command has none.</returns>
        public virtual string? GetToolTipString(int commandId) => FindMessageString(commandId)?.ToolTip;

        /// <summary>
        /// Shows a message in the status bar until the user selects a command, like <c>CFrameWnd::SetMessageText</c>.
        /// </summary>
        /// <param name="text">The message.</param>
        public void SetMessageText(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            SetMessageText(StatusBar, text);
        }

        private void SetMessageText(WFCStatusBar? statusBar, string text)
        {
            if (statusBar is { Items: [ToolStripStatusLabel pane, ..] } && !boundItems.ContainsKey(pane))
                pane.Text = text.Replace("&", "&&");
        }

#if WINDOWS
        /// <inheritdoc/>
        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            if (e.Control is WFCStatusBar statusBar)
                OnStatusBarAdded(statusBar);
        }
#endif

        internal void OnStatusBarAdded(WFCStatusBar statusBar)
        {
            standardMenu.StatusBar.Available = true;
            if (!DesignMode)
                AttachStatusBar(statusBar);
        }

        /// <summary>Connects the panes of a status bar to their commands, and shows the idle message.</summary>
        internal void AttachStatusBar(WFCStatusBar statusBar)
        {
            statusBar.Attach(this);
            describedCommandId = 0;
            SetMessageText(statusBar, idleMessage);
        }

#if WINDOWS
        /// <inheritdoc/>
        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);
            if (e.Control is WFCStatusBar)
                OnStatusBarRemoved();
        }
#endif

        internal void OnStatusBarRemoved() => standardMenu.StatusBar.Available = StatusBar is not null;

        private (string Description, string? ToolTip)? FindMessageString(int commandId)
        {
            if (messageStrings.TryGetValue(commandId, out (string, string?) message))
                return message;
            if (ToolBox?.Tools.Find(commandId) is { } tool)
                return (tool.Description ?? tool.Text, tool.Text);
            return GetStandardMessageString(commandId) is { } standard ? Split(standard, null) : null;
        }

        private static (string, string?) Split(string description, string? toolTip)
        {
            string[] parts = description.Split('\n', 3);
            return (parts[0].TrimEnd('\r'), toolTip ?? (parts.Length > 1 ? parts[1].TrimEnd('\r') : null));
        }

        /// <summary>Describes the command that is selected in a menu or toolbar.</summary>
        private void UpdateMessage()
        {
            if (StatusBar is null)
                return;
            int commandId = GetSelectedCommand();
            if (commandId == describedCommandId)
                return;
            describedCommandId = commandId;
            SetMessageText(commandId == 0 ? idleMessage : GetMessageString(commandId) ?? string.Empty);
        }

        private int GetSelectedCommand()
        {
            // In a submenu, the item that opened it is selected too, but that rarely has a command.
            ToolStripItem? menuItem = boundItems.Keys
#if WINDOWS
                .LastOrDefault(item => item.Selected && item.Owner is ToolStripDropDown { Visible: true });
#else
                .LastOrDefault(item => item.Selected && item.OwnerItem is ToolStripDropDownItem { DropDown.Visible: true });
#endif
            if (menuItem is not null)
                return boundItems[menuItem].CommandId;

            foreach (WFCToolBarCtrl toolBarCtrl in dockManager.Entries.Select(entry => entry.ToolBar?.ToolBarCtrl)
                .OfType<WFCToolBarCtrl>().Where(toolBarCtrl => toolBarCtrl.Visible))
            {
                for (int i = 0; i < toolBarCtrl.Items.Count; i++)
                {
                    if (toolBarCtrl.Items[i].Selected)
                        return toolBarCtrl.GetCmdID(i);
                }
            }
            return 0;
        }

        private static string? GetStandardMessageString(int commandId) => commandId switch
        {
            WFCCommandId.FileNew => "Create a new document\nNew",
            WFCCommandId.FileOpen => "Open an existing document\nOpen",
            WFCCommandId.FileClose => "Close the active document\nClose",
            WFCCommandId.FileSave => "Save the active document\nSave",
            WFCCommandId.FileSaveAs => "Save the active document with a new name\nSave As",
            WFCCommandId.FilePrintSetup => "Change the printer and printing options\nPrint Setup",
            WFCCommandId.FilePrint => "Print the active document\nPrint",
            WFCCommandId.FilePrintPreview => "Show how the document will be printed\nPrint Preview",
            WFCCommandId.EditCopy => "Copy the selection to the clipboard\nCopy",
            WFCCommandId.EditCut => "Move the selection to the clipboard\nCut",
            WFCCommandId.EditPaste => "Insert the contents of the clipboard\nPaste",
            WFCCommandId.EditUndo => "Undo the last action\nUndo",
            WFCCommandId.EditRedo => "Redo the last undone action\nRedo",
            WFCCommandId.ViewToolBar => "Show or hide the toolbar\nToolbar",
            WFCCommandId.ViewToolBars => "Show, hide, or customize toolbars\nToolbars",
            WFCCommandId.ViewSkin => "Choose the colors of the application\nColors",
            WFCCommandId.ViewStatusBar => "Show or hide the status bar\nStatus Bar",
            WFCCommandId.WindowNew => "Open another window for the active document\nNew Window",
            WFCCommandId.WindowArrangeIcons => "Arrange the icons at the bottom of the window\nArrange Icons",
            WFCCommandId.WindowCascade => "Arrange the windows so that they overlap\nCascade",
            WFCCommandId.WindowTileHorizontal => "Arrange the windows above each other\nTile Horizontally",
            WFCCommandId.WindowTileVertical => "Arrange the windows side by side\nTile Vertically",
            WFCCommandId.AppAbout => "Show information about the application\nAbout",
            WFCCommandId.AppExit => "Exit the application, after asking to save documents\nExit",
            _ => null
        };
    }
}
