namespace DrSounds.WFC
{
    /// <summary>
    /// Standard command identifiers that <see cref="WFCFrame"/> implements, with the values of MFC's <c>afxres.h</c>.
    /// <see cref="WFCCommand"/> has the same commands as an enum.
    /// </summary>
    public static class WFCCommandId
    {
        /// <summary>Creates a document (<c>ID_FILE_NEW</c>).</summary>
        public const int FileNew = 0xE100;
        /// <summary>Opens a document (<c>ID_FILE_OPEN</c>).</summary>
        public const int FileOpen = 0xE101;
        /// <summary>Closes the active document (<c>ID_FILE_CLOSE</c>).</summary>
        public const int FileClose = 0xE102;
        /// <summary>Saves the active document (<c>ID_FILE_SAVE</c>).</summary>
        public const int FileSave = 0xE103;
        /// <summary>Saves the active document under another name (<c>ID_FILE_SAVE_AS</c>).</summary>
        public const int FileSaveAs = 0xE104;
        /// <summary>Lets the user choose the printer, paper, and orientation (<c>ID_FILE_PRINT_SETUP</c>).</summary>
        public const int FilePrintSetup = 0xE106;
        /// <summary>Prints the active view (<c>ID_FILE_PRINT</c>).</summary>
        public const int FilePrint = 0xE107;
        /// <summary>Previews printing the active view (<c>ID_FILE_PRINT_PREVIEW</c>).</summary>
        public const int FilePrintPreview = 0xE109;
        /// <summary>Copies the selection (<c>ID_EDIT_COPY</c>).</summary>
        public const int EditCopy = 0xE122;
        /// <summary>Cuts the selection (<c>ID_EDIT_CUT</c>).</summary>
        public const int EditCut = 0xE123;
        /// <summary>Pastes the clipboard (<c>ID_EDIT_PASTE</c>).</summary>
        public const int EditPaste = 0xE125;
        /// <summary>Undoes the last change (<c>ID_EDIT_UNDO</c>).</summary>
        public const int EditUndo = 0xE12B;
        /// <summary>Redoes the last undone change (<c>ID_EDIT_REDO</c>).</summary>
        public const int EditRedo = 0xE12C;
        /// <summary>Shows or hides the main toolbar (<c>ID_VIEW_TOOLBAR</c>).</summary>
        public const int ViewToolBar = 0xE800;
        /// <summary>Lists the toolbars in the submenu of a menu item. This command does not exist in MFC.</summary>
        public const int ViewToolBars = 0xE8FF;
        /// <summary>Shows or hides the status bar (<c>ID_VIEW_STATUS_BAR</c>).</summary>
        public const int ViewStatusBar = 0xE801;
        /// <summary>Opens another MDI window for the active document (<c>ID_WINDOW_NEW</c>).</summary>
        public const int WindowNew = 0xE130;
        /// <summary>Arranges the icons of minimized MDI windows (<c>ID_WINDOW_ARRANGE</c>).</summary>
        public const int WindowArrangeIcons = 0xE131;
        /// <summary>Cascades the MDI windows (<c>ID_WINDOW_CASCADE</c>).</summary>
        public const int WindowCascade = 0xE132;
        /// <summary>Tiles the MDI windows above each other (<c>ID_WINDOW_TILE_HORZ</c>).</summary>
        public const int WindowTileHorizontal = 0xE133;
        /// <summary>Tiles the MDI windows side by side (<c>ID_WINDOW_TILE_VERT</c>).</summary>
        public const int WindowTileVertical = 0xE134;
        /// <summary>The status bar pane for Caps Lock (<c>ID_INDICATOR_CAPS</c>).</summary>
        public const int IndicatorCaps = 0xE701;
        /// <summary>The status bar pane for Num Lock (<c>ID_INDICATOR_NUM</c>).</summary>
        public const int IndicatorNum = 0xE702;
        /// <summary>The status bar pane for Scroll Lock (<c>ID_INDICATOR_SCRL</c>).</summary>
        public const int IndicatorScroll = 0xE703;
        /// <summary>The status bar pane for the Insert key (<c>ID_INDICATOR_OVR</c>).</summary>
        public const int IndicatorOverwrite = 0xE704;
        /// <summary>Shows information about the application (<c>ID_APP_ABOUT</c>). The application must handle it.</summary>
        public const int AppAbout = 0xE140;
        /// <summary>Closes the frame (<c>ID_APP_EXIT</c>).</summary>
        public const int AppExit = 0xE141;

        /// <summary>Lets the user manage plugins and change preferences. This command does not exist in MFC.</summary>
        public const int ToolsPreferences = 0xE8FE;
        /// <summary>The user chooses the colors of the application.</summary>
        public const int ViewSkin = 0xE8FD;

        private static readonly Dictionary<string, int> registered = new();
        private static readonly HashSet<int> registeredIds = new();

        /// <summary>
        /// Gets a command identifier for a name, like the Windows function <c>RegisterWindowMessage</c> does for messages. It
        /// is outside the range for enums of the application, and the same every time the application runs.
        /// </summary>
        /// <param name="name">A name that is unique in the application, such as one that starts with a namespace.</param>
        /// <returns>The identifier, which can be cast to <see cref="WFCCommand"/> where an enum is needed.</returns>
        public static int Register(string name)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            lock (registered)
            {
                if (registered.TryGetValue(name, out int commandId))
                    return commandId;
                // FNV-1a, because string.GetHashCode is different in every process.
                uint hash = 2166136261;
                foreach (byte value in System.Text.Encoding.UTF8.GetBytes(name))
                    hash = unchecked((hash ^ value) * 16777619);
                commandId = (int)(hash & 0x3FFFFFFF) | 0x40000000;
                while (!registeredIds.Add(commandId))
                    commandId = commandId == int.MaxValue ? 0x40000000 : commandId + 1;
                registered.Add(name, commandId);
                return commandId;
            }
        }

        /// <summary>Gets the command identifier of an enum value.</summary>
        /// <param name="command">A value of <see cref="WFCCommand"/> or of an enum of the application.</param>
        /// <returns>The number of the enum value.</returns>
        /// <exception cref="OverflowException">The value does not fit in an <see cref="int"/>.</exception>
        public static int From(Enum command)
        {
            ArgumentNullException.ThrowIfNull(command);
            return Convert.ToInt32(command, System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Gets the enum value of a command identifier.</summary>
        /// <typeparam name="TCommand">The enum that declares the command.</typeparam>
        /// <param name="commandId">The command identifier.</param>
        /// <returns>The enum value, which is not checked to be declared.</returns>
        public static TCommand To<TCommand>(int commandId) where TCommand : struct, Enum =>
            (TCommand)Enum.ToObject(typeof(TCommand), commandId);
    }
}
