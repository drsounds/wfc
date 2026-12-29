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
    /// <summary>A Windows Forms control that displays and edits a document.</summary>
    public partial class WFCView : UserControl
    {
        private WFCDocument? document;

        /// <summary>Gets or sets the associated document, updating its view list.</summary>
        /// <remarks>A view may be unattached before a template assigns its document.</remarks>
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

        /// <summary>Initializes a view.</summary>
        public WFCView()
        {
            InitializeComponent();
        }

        /// <summary>Called when a document notifies this view of a change.</summary>
        /// <param name="document">The changed document.</param>
        /// <param name="hint">Optional application-defined information about the change.</param>
        public virtual void OnUpdate(WFCDocument document, object? hint)
        {
        }

        private void WFCView_Load(object sender, EventArgs e) { }
    }
}
