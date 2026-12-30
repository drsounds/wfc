using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Printing;
using System.Text;
using System.Windows.Forms;

namespace DrSounds.WFC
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

        /// <summary>
        /// Gets the commands that this view handles, like the message map of an MFC class. Fill it in the constructor.
        /// </summary>
        [System.ComponentModel.Browsable(false)]
        protected WFCCommandMap CommandMap { get; } = new();

        /// <summary>
        /// Offers a command to this view and then to its document, like the MFC <c>CView::OnCmdMsg</c> method. Override
        /// this to offer commands to other objects, such as the focused pane of a splitter.
        /// </summary>
        /// <param name="message">The command, or a question about it.</param>
        /// <returns>Whether the message was handled, which ends the route.</returns>
        public virtual bool OnCmdMsg(WFCCommandMessage message) => CommandMap.Dispatch(message) || document?.OnCmdMsg(message) == true;

        /// <summary>Called when a document notifies this view of a change.</summary>
        /// <param name="document">The changed document.</param>
        /// <param name="hint">Optional application-defined information about the change.</param>
        public virtual void OnUpdate(WFCDocument document, object? hint)
        {
        }

        /// <summary>Gets whether this view can undo an edit.</summary>
        public virtual bool CanUndo => false;
        /// <summary>Gets whether this view can redo an edit.</summary>
        public virtual bool CanRedo => false;
        /// <summary>Gets whether this view can cut its selection.</summary>
        public virtual bool CanCut => false;
        /// <summary>Gets whether this view can copy its selection.</summary>
        public virtual bool CanCopy => false;
        /// <summary>Gets whether this view can paste.</summary>
        public virtual bool CanPaste => false;
        /// <summary>Gets whether this view supports printing and print preview.</summary>
        public virtual bool CanPrint => false;

        /// <summary>Undoes an edit in this view.</summary>
        public virtual void Undo() { }
        /// <summary>Redoes an edit in this view.</summary>
        public virtual void Redo() { }
        /// <summary>Cuts this view's selection.</summary>
        public virtual void Cut() { }
        /// <summary>Copies this view's selection.</summary>
        public virtual void Copy() { }
        /// <summary>Pastes into this view.</summary>
        public virtual void Paste() { }

        /// <summary>Creates a print document configured to render this view.</summary>
        /// <returns>A new print document, or null if printing is unavailable. The caller disposes it.</returns>
        /// <remarks>Override this and <see cref="CanPrint"/> to support printing and preview.</remarks>
        public virtual PrintDocument? CreatePrintDocument() => null;

        private void WFCView_Load(object sender, EventArgs e) { }
    }
}
