using System.ComponentModel;

namespace WFC
{
    public partial class WFCFrame : Form
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public required WFCApp App { get; set; }
        public WFCFrame()
        {
            InitializeComponent();
        }

        private void newToolStripMenuItem_Click(object sender, EventArgs e)
        {
            CreateNew createNewForm = new CreateNew();
            if (createNewForm.ShowDialog() == DialogResult.OK)
            {
                // Handle the case when the user clicks OK
            }
        }
    }
}
