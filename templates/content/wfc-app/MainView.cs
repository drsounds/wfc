using DrSounds.WFC;

namespace WfcApp1
{
    /// <summary>Shows a document. Open it in the Windows Forms designer to add controls.</summary>
    public partial class MainView : WFCFormView
    {
        public MainView()
        {
            InitializeComponent();
            CommandMap.OnCommand(AppCommand.InsertDate, () => contentTextBox.SelectedText = DateTime.Now.ToShortDateString());
        }

        // Connects the controls to the document, in both directions.
        protected override void DoDataExchange(WFCDataExchange dx)
        {
            if (Document is MainDocument document)
                dx.Text(contentTextBox, ref document.Content);
        }

        private void contentTextBox_TextChanged(object sender, EventArgs e)
        {
            if (IsUpdatingData || Document is not { } document)
                return;
            UpdateData();
            document.SetModified();
            document.UpdateAllViews(this);
        }
    }
}
