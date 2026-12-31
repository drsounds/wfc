namespace DrSounds.WFC
{
    /// <summary>Displays registered document templates for the user to select.</summary>
    public partial class CreateNew : Form
    {
        /// <summary>Initializes an empty template selection dialog.</summary>
        public CreateNew() : this(Array.Empty<WFCDocTemplate>())
        {
        }

        /// <summary>Initializes a template selection dialog.</summary>
        /// <param name="templates">The templates to display.</param>
        public CreateNew(IEnumerable<WFCDocTemplate> templates)
        {
            InitializeComponent();
            components = new System.ComponentModel.Container();
            ImageList icons = new(components)
            {
                ColorDepth = ColorDepth.Depth32Bit,
                ImageSize = SystemInformation.SmallIconSize
            };
            listView1.SmallImageList = icons;
            foreach (WFCDocTemplate template in templates)
            {
                icons.Images.Add(template.Icon);
                ListViewItem item = new(template.Title, icons.Images.Count - 1) { Tag = template };
                item.SubItems.Add(template.Description);
                listView1.Items.Add(item);
            }

            if (listView1.Items.Count > 0)
                listView1.Items[0].Selected = true;
        }

        /// <summary>Gets the selected template after the user confirms the dialog.</summary>
        public WFCDocTemplate? SelectedTemplate { get; private set; }

        /// <inheritdoc/>
        protected override void OnLoad(EventArgs e)
        {
            if (!DesignMode)
                WFCVisualStyle.ApplyToWindow(this);
            base.OnLoad(e);
        }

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
