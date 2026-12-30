namespace DrSounds.WFC.Example
{
    /// <summary>
    /// The main window. Open it in the Windows Forms designer to edit the menu and the toolbars; the <b>CommandId</b>
    /// property connects their items to the handlers in the views, the documents, and this class.
    /// </summary>
    public partial class ExampleFrame : WFCFrame
    {
        public ExampleFrame()
        {
            InitializeComponent();
            CommandMap.OnCommand(WFCCommand.AppAbout, ShowAbout);
            // Like the ACCELERATORS and STRINGTABLE resources of an MFC project.
            AddAccelerator(Keys.Control | Keys.D1, ExampleCommand.ZoomNormal);
            AddAccelerator(Keys.Control | Keys.D2, ExampleCommand.ZoomLarge);
            SetMessageString(ExampleCommand.WordWrap, "Wrap long lines at the edge of the window\nWord Wrap");
            SetMessageString(ExampleCommand.ZoomNormal, "Show the text in its normal size (Ctrl+1)");
            SetMessageString(ExampleCommand.ZoomLarge, "Show the text in double size (Ctrl+2)");
            DragAcceptFiles();
        }

        private void ShowAbout()
        {
            using AboutDialog dialog = new();
            dialog.DoModal(this);
        }
    }
}
