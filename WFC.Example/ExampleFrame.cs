namespace DrSounds.WFC.Example
{
    /// <summary>
    /// The main window. Open it in the Windows Forms designer to edit the menu and the toolbars; the <b>CommandId</b>
    /// property connects their items to the handlers in the views, the documents, and this class.
    /// </summary>
    public partial class ExampleFrame : WFCFrame
    {
        private readonly OutputPane output = new();
        private readonly NotesPane notes = new();
        private ExampleCommand theme = ExampleCommand.ThemeDefault;

        public ExampleFrame()
        {
            InitializeComponent();
            // Like the panes that the MFC application wizard creates in CMainFrame::OnCreate.
            DockPane(notes, DockStyle.Right);
            DockPane(output, DockStyle.Bottom);
            AddMenuCommand(viewToolStripMenuItem, ExampleCommand.ViewOutput, "&Output");
            AddMenuCommand(viewToolStripMenuItem, ExampleCommand.ViewNotes, "&Notes");
            BindPaneCommand(ExampleCommand.ViewOutput, output);
            BindPaneCommand(ExampleCommand.ViewNotes, notes);
            AddThemeMenu();
            CommandMap.OnCommand(WFCCommand.AppAbout, ShowAbout);
            // Like the ACCELERATORS and STRINGTABLE resources of an MFC project.
            AddAccelerator(Keys.Control | Keys.D1, ExampleCommand.ZoomNormal);
            AddAccelerator(Keys.Control | Keys.D2, ExampleCommand.ZoomLarge);
            SetMessageString(ExampleCommand.WordWrap, "Wrap long lines at the edge of the window\nWord Wrap");
            SetMessageString(ExampleCommand.ZoomNormal, "Show the text in its normal size (Ctrl+1)");
            SetMessageString(ExampleCommand.ZoomLarge, "Show the text in double size (Ctrl+2)");
            DragAcceptFiles();
        }

        /// <summary>Adds View > Theme, like the Application Look menu of the MFC application wizard.</summary>
        private void AddThemeMenu()
        {
            ToolStripMenuItem menu = new("&Theme");
            viewToolStripMenuItem.DropDownItems.Add(menu);
            AddMenuCommand(menu, ExampleCommand.ThemeDefault, "&Default");
            AddMenuCommand(menu, ExampleCommand.ThemeWindows, "&Windows");
            AddMenuCommand(menu, ExampleCommand.ThemeWindows7, "Windows &7");
            menu.DropDownItems.Add(new ToolStripSeparator());
            AddMenuCommand(menu, ExampleCommand.ThemeOffice2003, "Office 200&3");
            AddMenuCommand(menu, ExampleCommand.ThemeOffice2003Olive, "Office 2003 (Olive)");
            AddMenuCommand(menu, ExampleCommand.ThemeOffice2003Silver, "Office 2003 (Silver)");
            AddMenuCommand(menu, ExampleCommand.ThemeVS2005, "&Visual Studio 2005");
            AddMenuCommand(menu, ExampleCommand.ThemeVS2008, "Visual Studio 2008");
            AddMenuCommand(menu, ExampleCommand.ThemeVS2010, "Visual Studio 2010");
            AddMenuCommand(menu, ExampleCommand.ThemeVS2012, "Visual Studio 2012");
            menu.DropDownItems.Add(new ToolStripSeparator());
            AddMenuCommand(menu, ExampleCommand.ThemeOffice2007, "&Office 2007");
            AddMenuCommand(menu, ExampleCommand.ThemeOffice2007Black, "Office 2007 (Black)");
            AddMenuCommand(menu, ExampleCommand.ThemeOffice2007Silver, "Office 2007 (Silver)");
            AddMenuCommand(menu, ExampleCommand.ThemeOffice2007Aqua, "Office 2007 (Aqua)");
            menu.DropDownItems.Add(new ToolStripSeparator());
            AddMenuCommand(menu, ExampleCommand.ThemeOffice2010, "Office 20&10");
            AddMenuCommand(menu, ExampleCommand.ThemeOffice2010Blue, "Office 2010 (Blue)");
            AddMenuCommand(menu, ExampleCommand.ThemeOffice2010Black, "Office 2010 (Black)");
            menu.DropDownItems.Add(new ToolStripSeparator());
            AddMenuCommand(menu, ExampleCommand.ThemedFrame, "&Title Bar and Borders");
            AddMenuCommand(menu, WFCCommand.ViewSkin, "&Colors...");
            // As in Office and Visual Studio, the theme also colors the frame of the window.
            CommandMap.OnCommand(ExampleCommand.ThemedFrame, () => UseThemedFrame = !UseThemedFrame);
            CommandMap.OnUpdateCommandUI(ExampleCommand.ThemedFrame, cmdUI => cmdUI.SetCheck(UseThemedFrame));
            SetMessageString(ExampleCommand.ThemedFrame, "Extend the theme to the title bar and the borders of the window");

            CommandMap.OnCommandRange(ExampleCommand.ThemeDefault, ExampleCommand.ThemeVS2012, ChangeTheme);
            CommandMap.OnUpdateCommandUIRange(ExampleCommand.ThemeDefault, ExampleCommand.ThemeVS2012,
                (command, cmdUI) => cmdUI.SetRadio(command == theme));
        }

        private void ChangeTheme(ExampleCommand command)
        {
            theme = command;
            WFCVisualManager.SetDefaultManager(command switch
            {
                ExampleCommand.ThemeWindows => new WFCVisualManagerWindows(),
                ExampleCommand.ThemeWindows7 => new WFCVisualManagerWindows7(),
                ExampleCommand.ThemeOffice2003 => new WFCVisualManagerOffice2003(),
                ExampleCommand.ThemeOffice2003Olive => new WFCVisualManagerOffice2003(WFCOffice2003Style.Olive),
                ExampleCommand.ThemeOffice2003Silver => new WFCVisualManagerOffice2003(WFCOffice2003Style.Silver),
                ExampleCommand.ThemeVS2005 => new WFCVisualManagerVS2005(),
                ExampleCommand.ThemeVS2008 => new WFCVisualManagerVS2008(),
                ExampleCommand.ThemeVS2010 => new WFCVisualManagerVS2010(),
                ExampleCommand.ThemeVS2012 => new WFCVisualManagerVS2012(),
                ExampleCommand.ThemeOffice2007 => new WFCVisualManagerOffice2007(),
                ExampleCommand.ThemeOffice2007Black => new WFCVisualManagerOffice2007(WFCOffice2007Style.ObsidianBlack),
                ExampleCommand.ThemeOffice2007Silver => new WFCVisualManagerOffice2007(WFCOffice2007Style.Silver),
                ExampleCommand.ThemeOffice2007Aqua => new WFCVisualManagerOffice2007(WFCOffice2007Style.Aqua),
                ExampleCommand.ThemeOffice2010 => new WFCVisualManagerOffice2010(),
                ExampleCommand.ThemeOffice2010Blue => new WFCVisualManagerOffice2010(WFCOffice2010Style.Blue),
                ExampleCommand.ThemeOffice2010Black => new WFCVisualManagerOffice2010(WFCOffice2010Style.Black),
                _ => null
            });
        }

        /// <summary>Shows and hides a pane with a command, like ON_COMMAND(ID_VIEW_OUTPUTWND, OnViewOutputWindow).</summary>
        private void BindPaneCommand(ExampleCommand command, WFCDockablePane pane)
        {
            CommandMap.OnCommand(command, () => pane.ShowPane(!pane.IsPaneVisible, activate: !pane.IsPaneVisible));
            CommandMap.OnUpdateCommandUI(command, cmdUI => cmdUI.SetCheck(pane.IsPaneVisible));
        }

        /// <inheritdoc/>
        protected override void OnCommand(WFCToolBarCommandEventArgs e)
        {
            base.OnCommand(e);
            string name = Enum.IsDefined(typeof(WFCCommand), e.CommandId) ? ((WFCCommand)e.CommandId).ToString()
                : ToolBox?.ActiveTool is { } tool && tool.CommandId == e.CommandId ? $"Tool {tool.Id}"
                : Enum.IsDefined(typeof(ExampleCommand), e.CommandId) ? ((ExampleCommand)e.CommandId).ToString()
                : e.CommandId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (!IsDisposed)
                output.Write($"{DateTime.Now:T}  {name}{(e.Handled ? "" : " (not handled)")}");
        }

        private void ShowAbout()
        {
            using AboutDialog dialog = new();
            dialog.DoModal(this);
        }
    }
}
