namespace DrSounds.WFC
{
    /// <summary>The menu that a frame has until the application replaces it.</summary>
    /// <remarks>
    /// This is not a component, and the frame has no fields for the menu items. Otherwise the Windows Forms designer
    /// would show them as locked controls in every derived frame, and their names would collide with those of the
    /// application's own menu.
    /// </remarks>
    internal sealed class WFCStandardMenu
    {
        public MenuStrip Strip { get; } = new() { Name = "menuStrip1", Text = "menuStrip1", Dock = DockStyle.Top };
        public ToolStripMenuItem File { get; } = new("File") { Name = "fileToolStripMenuItem" };
        public ToolStripMenuItem New { get; } = new("New") { Name = "newToolStripMenuItem", ShortcutKeys = Keys.Control | Keys.N };
        public ToolStripMenuItem Open { get; } = new("Open") { Name = "openToolStripMenuItem", ShortcutKeys = Keys.Control | Keys.O };
        public ToolStripMenuItem Close { get; } = new("Close") { ShortcutKeys = Keys.Control | Keys.F4 };
        public ToolStripMenuItem Save { get; } = new("Save") { Name = "saveToolStripMenuItem", ShortcutKeys = Keys.Control | Keys.S };
        public ToolStripMenuItem SaveAs { get; } = new("Save As...") { Name = "saveAsToolStripMenuItem", ShortcutKeys = Keys.Control | Keys.Shift | Keys.S };
        public ToolStripMenuItem Print { get; } = new("Print") { Name = "printToolStripMenuItem", ShortcutKeys = Keys.Control | Keys.P };
        public ToolStripMenuItem PrintPreview { get; } = new("Print Preview");
        public ToolStripMenuItem PrintSetup { get; } = new("Print Setup...");
        public ToolStripMenuItem Exit { get; } = new("Exit") { Name = "exitToolStripMenuItem", ShortcutKeys = Keys.Alt | Keys.F4 };
        public ToolStripMenuItem Edit { get; } = new("Edit") { Name = "editToolStripMenuItem" };
        public ToolStripMenuItem Undo { get; } = new("Undo") { Name = "undoToolStripMenuItem", ShortcutKeys = Keys.Control | Keys.Z };
        public ToolStripMenuItem Redo { get; } = new("Redo") { Name = "readyToolStripMenuItem", ShortcutKeys = Keys.Control | Keys.Shift | Keys.Z };
        public ToolStripMenuItem Cut { get; } = new("Cut") { Name = "cutToolStripMenuItem", ShortcutKeys = Keys.Control | Keys.X };
        public ToolStripMenuItem Copy { get; } = new("Copy") { Name = "copyToolStripMenuItem", ShortcutKeys = Keys.Control | Keys.C };
        public ToolStripMenuItem Paste { get; } = new("Paste") { Name = "pasteToolStripMenuItem1", ShortcutKeys = Keys.Control | Keys.V };
        public ToolStripMenuItem View { get; } = new("View") { Name = "viewToolStripMenuItem" };
        public ToolStripMenuItem ToolBars { get; } = new("Toolbars") { Name = "toolBarsToolStripMenuItem" };
        /// <summary>Only shown if the frame has a <see cref="WFCStatusBar"/>.</summary>
        public ToolStripMenuItem StatusBar { get; } = new("Status Bar") { Name = "statusBarToolStripMenuItem", Available = false };
        public ToolStripMenuItem Window { get; } = new("Window") { Name = "windowToolStripMenuItem" };
        public ToolStripMenuItem Help { get; } = new("Help") { Name = "helpToolStripMenuItem" };
        public ToolStripMenuItem About { get; } = new("About") { Name = "aboutToolStripMenuItem" };
        public ToolStripMenuItem NewWindow { get; } = new("New Window");
        public ToolStripMenuItem Cascade { get; } = new("Cascade");
        public ToolStripMenuItem TileHorizontally { get; } = new("Tile Horizontally");
        public ToolStripMenuItem TileVertically { get; } = new("Tile Vertically");
        public ToolStripMenuItem ArrangeIcons { get; } = new("Arrange Icons");

        public WFCStandardMenu()
        {
            File.DropDownItems.AddRange([New, Open, Close, Save, SaveAs, new ToolStripSeparator(),
                Print, PrintPreview, PrintSetup, new ToolStripSeparator(), Exit]);
            Edit.DropDownItems.AddRange([Undo, Redo, new ToolStripSeparator(), Cut, Copy, Paste]);
            View.DropDownItems.AddRange([ToolBars, StatusBar]);
            Help.DropDownItems.Add(About);
            Strip.Items.AddRange([File, Edit, View, Window, Help]);
        }

        /// <summary>Gets the items with their commands.</summary>
        public IEnumerable<(ToolStripMenuItem Item, WFCCommand Command)> Commands =>
        [
            (New, WFCCommand.FileNew),
            (Open, WFCCommand.FileOpen),
            (Close, WFCCommand.FileClose),
            (Save, WFCCommand.FileSave),
            (SaveAs, WFCCommand.FileSaveAs),
            (Print, WFCCommand.FilePrint),
            (PrintPreview, WFCCommand.FilePrintPreview),
            (PrintSetup, WFCCommand.FilePrintSetup),
            (Exit, WFCCommand.AppExit),
            (Undo, WFCCommand.EditUndo),
            (Redo, WFCCommand.EditRedo),
            (Cut, WFCCommand.EditCut),
            (Copy, WFCCommand.EditCopy),
            (Paste, WFCCommand.EditPaste),
            (ToolBars, WFCCommand.ViewToolBars),
            (StatusBar, WFCCommand.ViewStatusBar),
            (NewWindow, WFCCommand.WindowNew),
            (Cascade, WFCCommand.WindowCascade),
            (TileHorizontally, WFCCommand.WindowTileHorizontal),
            (TileVertically, WFCCommand.WindowTileVertical),
            (ArrangeIcons, WFCCommand.WindowArrangeIcons),
            (About, WFCCommand.AppAbout)
        ];

        /// <summary>Shows the items that make sense for the way the frame shows documents.</summary>
        public void SetMode(WFCDocumentMode mode)
        {
            Close.Visible = mode != WFCDocumentMode.Sdi;
            Window.Visible = mode != WFCDocumentMode.Sdi;
            Strip.MdiWindowListItem = mode == WFCDocumentMode.Mdi ? Window : null;
            if (mode == WFCDocumentMode.Mdi)
                Window.DropDownItems.AddRange([NewWindow, Cascade, TileHorizontally, TileVertically, ArrangeIcons]);
            else
                Window.DropDownItems.Clear();
        }
    }
}
