namespace DrSounds.WFC
{
    /// <summary>
    /// The standard commands that <see cref="WFCFrame"/> implements, as an enum with the values of MFC's <c>afxres.h</c>.
    /// </summary>
    /// <remarks>
    /// Declare the commands of an application in an enum of its own. All enums share one range of numbers, like the
    /// <c>ID_*</c> constants of MFC, so use values from 1 up to 0xDFFF that are unique in the application.
    /// </remarks>
    [WFCCommands]
    public enum WFCCommand
    {
        /// <summary>No command. Separators have this value.</summary>
        None = 0,
        /// <summary>Creates a document (<c>ID_FILE_NEW</c>).</summary>
        FileNew = WFCCommandId.FileNew,
        /// <summary>Opens a document (<c>ID_FILE_OPEN</c>).</summary>
        FileOpen = WFCCommandId.FileOpen,
        /// <summary>Closes the active document (<c>ID_FILE_CLOSE</c>).</summary>
        FileClose = WFCCommandId.FileClose,
        /// <summary>Saves the active document (<c>ID_FILE_SAVE</c>).</summary>
        FileSave = WFCCommandId.FileSave,
        /// <summary>Saves the active document under another name (<c>ID_FILE_SAVE_AS</c>).</summary>
        FileSaveAs = WFCCommandId.FileSaveAs,
        /// <summary>Lets the user choose the printer, paper, and orientation (<c>ID_FILE_PRINT_SETUP</c>).</summary>
        FilePrintSetup = WFCCommandId.FilePrintSetup,
        /// <summary>Prints the active view (<c>ID_FILE_PRINT</c>).</summary>
        FilePrint = WFCCommandId.FilePrint,
        /// <summary>Previews printing the active view (<c>ID_FILE_PRINT_PREVIEW</c>).</summary>
        FilePrintPreview = WFCCommandId.FilePrintPreview,
        /// <summary>Copies the selection (<c>ID_EDIT_COPY</c>).</summary>
        EditCopy = WFCCommandId.EditCopy,
        /// <summary>Cuts the selection (<c>ID_EDIT_CUT</c>).</summary>
        EditCut = WFCCommandId.EditCut,
        /// <summary>Pastes the clipboard (<c>ID_EDIT_PASTE</c>).</summary>
        EditPaste = WFCCommandId.EditPaste,
        /// <summary>Undoes the last change (<c>ID_EDIT_UNDO</c>).</summary>
        EditUndo = WFCCommandId.EditUndo,
        /// <summary>Redoes the last undone change (<c>ID_EDIT_REDO</c>).</summary>
        EditRedo = WFCCommandId.EditRedo,
        /// <summary>
        /// Shows or hides the main toolbar (<c>ID_VIEW_TOOLBAR</c>). This is the Standard toolbar of the frame, or the first
        /// one that the application has docked if <see cref="WFCFrame.UseStandardBars"/> is false.
        /// </summary>
        ViewToolBar = WFCCommandId.ViewToolBar,
        /// <summary>Lists the toolbars in the submenu of a menu item. This command does not exist in MFC.</summary>
        ViewToolBars = WFCCommandId.ViewToolBars,
        /// <summary>
        /// Lets the user manage plugins and change preferences. This command does not exist in MFC. The frame adds it to a
        /// <b>Tools</b> menu if the application uses plugins or aspects with preferences, and has no item for it.
        /// </summary>
        ToolsPreferences = WFCCommandId.ToolsPreferences,
        /// <summary>
        /// Lets the user choose a tint and an accent for the colors of the application. This command does not exist in MFC,
        /// and the frame has no item for it.
        /// </summary>
        ViewSkin = WFCCommandId.ViewSkin,
        /// <summary>Shows or hides the status bar (<c>ID_VIEW_STATUS_BAR</c>).</summary>
        ViewStatusBar = WFCCommandId.ViewStatusBar,
        /// <summary>Opens another MDI window for the active document (<c>ID_WINDOW_NEW</c>).</summary>
        WindowNew = WFCCommandId.WindowNew,
        /// <summary>Arranges the icons of minimized MDI windows (<c>ID_WINDOW_ARRANGE</c>).</summary>
        WindowArrangeIcons = WFCCommandId.WindowArrangeIcons,
        /// <summary>Cascades the MDI windows (<c>ID_WINDOW_CASCADE</c>).</summary>
        WindowCascade = WFCCommandId.WindowCascade,
        /// <summary>Tiles the MDI windows above each other (<c>ID_WINDOW_TILE_HORZ</c>).</summary>
        WindowTileHorizontal = WFCCommandId.WindowTileHorizontal,
        /// <summary>Tiles the MDI windows side by side (<c>ID_WINDOW_TILE_VERT</c>).</summary>
        WindowTileVertical = WFCCommandId.WindowTileVertical,
        /// <summary>The status bar pane for Caps Lock (<c>ID_INDICATOR_CAPS</c>).</summary>
        IndicatorCaps = WFCCommandId.IndicatorCaps,
        /// <summary>The status bar pane for Num Lock (<c>ID_INDICATOR_NUM</c>).</summary>
        IndicatorNum = WFCCommandId.IndicatorNum,
        /// <summary>The status bar pane for Scroll Lock (<c>ID_INDICATOR_SCRL</c>).</summary>
        IndicatorScroll = WFCCommandId.IndicatorScroll,
        /// <summary>The status bar pane for the Insert key (<c>ID_INDICATOR_OVR</c>).</summary>
        IndicatorOverwrite = WFCCommandId.IndicatorOverwrite,
        /// <summary>
        /// Shows information about the application (<c>ID_APP_ABOUT</c>). The frame has a menu item for it, but the
        /// application must handle it.
        /// </summary>
        AppAbout = WFCCommandId.AppAbout,
        /// <summary>Closes the frame (<c>ID_APP_EXIT</c>).</summary>
        AppExit = WFCCommandId.AppExit
    }
}
