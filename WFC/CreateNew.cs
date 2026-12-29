namespace WFC
{
    public partial class CreateNew : Form
    {
        public CreateNew() : this(Array.Empty<WFCDocTemplate>())
        {
        }

        public CreateNew(IEnumerable<WFCDocTemplate> templates)
        {
            InitializeComponent();
            foreach (WFCDocTemplate template in templates)
            {
                ListViewItem item = new(template.Title) { Tag = template };
                item.SubItems.Add(template.Description);
                listView1.Items.Add(item);
            }

            if (listView1.Items.Count > 0)
                listView1.Items[0].Selected = true;
        }

        public WFCDocTemplate? SelectedTemplate { get; private set; }

        private void createButton_Click(object? sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count == 0)
            {
                DialogResult = DialogResult.None;
                return;
            }

            SelectedTemplate = (WFCDocTemplate)listView1.SelectedItems[0].Tag!;
            DialogResult = DialogResult.OK;
        }

        private void listView1_DoubleClick(object? sender, EventArgs e)
        {
            createButton_Click(sender, e);
        }
    }
}
