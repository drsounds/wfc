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
        private WFCDocument? document;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [AllowNull]
        public WFCDocument Document
        {
            get => document!;
            set
            {
                if (ReferenceEquals(document, value))
                    return;

                document?.Views.Remove(this);
                document = value;
                if (document is not null && !document.Views.Contains(this))
                    document.Views.Add(this);
            }
        }

        public WFCView()
        {
            InitializeComponent();
        }

        public virtual void OnUpdate(WFCDocument document, object? hint)
        {
        }

        private void WFCView_Load(object sender, EventArgs e) { }
    }
}
