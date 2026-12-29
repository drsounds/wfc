using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace WFC
{
    public partial class WFCView : UserControl
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public WFCDocument Document { get; set; }
        public WFCView()
        {
            InitializeComponent();
        }

        private void WFCView_Load(object sender, EventArgs e)
        {

        }
    }
}
