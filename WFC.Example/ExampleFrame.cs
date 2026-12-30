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
            CommandMap.OnCommand(WFCCommand.AppAbout, ShowAbout);
            // Like the ACCELERATORS and STRINGTABLE resources of an MFC project.
            AddAccelerator(Keys.Control | Keys.D1, ExampleCommand.ZoomNormal);
            AddAccelerator(Keys.Control | Keys.D2, ExampleCommand.ZoomLarge);
            SetMessageString(ExampleCommand.WordWrap, "Wrap long lines at the edge of the window\nWord Wrap");
            SetMessageString(ExampleCommand.ZoomNormal, "Show the text in its normal size (Ctrl+1)");
            SetMessageString(ExampleCommand.ZoomLarge, "Show the text in double size (Ctrl+2)");
            DragAcceptFiles();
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
