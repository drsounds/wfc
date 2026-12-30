using DrSounds.WFC;

namespace WfcApp1
{
    /// <summary>
    /// The main window. Open it in the Windows Forms designer to change the menu and toolbars. The CommandId property
    /// connects an item to a command, and items without it can have a Click event as usual.
    /// </summary>
    public partial class MainFrame : WFCFrame
    {
        public MainFrame()
        {
            InitializeComponent();
            CommandMap.OnCommand(WFCCommand.AppAbout, ShowAbout);
            // The status bar shows this description. It can also be set with the Prompt property in the designer.
            SetMessageString(AppCommand.InsertDate, "Insert the current date\nInsert Date");
            DragAcceptFiles();
        }

        private void ShowAbout()
        {
            using AboutDialog dialog = new();
            dialog.DoModal(this);
        }
    }
}
