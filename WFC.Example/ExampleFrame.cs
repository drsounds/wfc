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
        }

        private void ShowAbout()
        {
            using AboutDialog dialog = new();
            dialog.DoModal(this);
        }
    }
}
