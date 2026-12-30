using System.ComponentModel;
using System.Runtime.InteropServices;

namespace DrSounds.WFC
{
    /// <summary>
    /// A view whose controls are designed like those of a form, like the MFC <c>CFormView</c> class. It shows scroll bars
    /// when the window is smaller than the design.
    /// </summary>
    /// <remarks>
    /// Derive from this class and open the view in the Windows Forms designer. To show an existing <see cref="Form"/>
    /// instead, use <see cref="WFCFormView{TForm}"/>. The edit commands of the frame act on the text box that has the focus.
    /// </remarks>
    public class WFCFormView : WFCScrollView
    {
        /// <summary>Initializes the view.</summary>
        public WFCFormView()
        {
            BackColor = SystemColors.Control;
        }

        /// <summary>
        /// Gets whether <see cref="UpdateData"/> is running. Check this in events such as
        /// <see cref="Control.TextChanged"/>, so that showing a document does not count as an edit.
        /// </summary>
        [Browsable(false)]
        protected bool IsUpdatingData { get; private set; }

        /// <summary>Transfers data between the controls and variables, like <c>CWnd::UpdateData</c>.</summary>
        /// <param name="saveAndValidate">Whether to read and validate the controls; otherwise the controls are set.</param>
        /// <returns>Whether all data is valid.</returns>
        public bool UpdateData(bool saveAndValidate = true)
        {
            bool wasUpdating = IsUpdatingData;
            IsUpdatingData = true;
            try
            {
                return WFCDataExchange.Run(saveAndValidate, DoDataExchange, OnDataExchangeFailed);
            }
            finally
            {
                IsUpdatingData = wasUpdating;
            }
        }

        /// <summary>
        /// Override this to connect controls to variables, like <c>CWnd::DoDataExchange</c>. Call it with
        /// <see cref="UpdateData"/>.
        /// </summary>
        /// <param name="dx">Transfers and validates values.</param>
        protected virtual void DoDataExchange(WFCDataExchange dx)
        {
        }

        /// <summary>Called when the user entered invalid data. Shows a message and selects the control.</summary>
        /// <param name="control">The control with the invalid data.</param>
        /// <param name="message">An explanation for the user.</param>
        protected virtual void OnDataExchangeFailed(Control? control, string message) =>
            WFCDataExchange.ShowFailure(this, control, message);

        /// <summary>Shows the changed document by calling <see cref="UpdateData"/> with <see langword="false"/>.</summary>
        /// <param name="document">The changed document.</param>
        /// <param name="hint">Optional application-defined information about the change.</param>
        public override void OnUpdate(WFCDocument document, object? hint)
        {
            UpdateData(false);
            base.OnUpdate(document, hint);
        }

#if WINDOWS
        private const uint CF_UNICODETEXT = 13;

        // Unlike the Clipboard class, this does not open the clipboard, so it cannot fail while the application is idle.
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsClipboardFormatAvailable(uint format);

        internal static bool ClipboardHasText => IsClipboardFormatAvailable(CF_UNICODETEXT);
#else
        internal static bool ClipboardHasText => Clipboard.ContainsText();
#endif

        private TextBoxBase? FocusedTextBox
        {
            get
            {
                Control? control = ActiveControl;
                while (control is ContainerControl { ActiveControl: { } inner })
                    control = inner;
                return control as TextBoxBase;
            }
        }

        /// <inheritdoc/>
        public override bool CanUndo => FocusedTextBox?.CanUndo == true;
        /// <inheritdoc/>
        public override bool CanRedo => FocusedTextBox is RichTextBox { CanRedo: true };
        /// <inheritdoc/>
        public override bool CanCut => FocusedTextBox is { ReadOnly: false, SelectionLength: > 0 } and not TextBox { UseSystemPasswordChar: true };
        /// <inheritdoc/>
        public override bool CanCopy => FocusedTextBox is { SelectionLength: > 0 } and not TextBox { UseSystemPasswordChar: true };
        /// <inheritdoc/>
        public override bool CanPaste => FocusedTextBox is { ReadOnly: false } && ClipboardHasText;
        /// <inheritdoc/>
        public override void Undo() => FocusedTextBox?.Undo();
        /// <inheritdoc/>
        public override void Redo() => (FocusedTextBox as RichTextBox)?.Redo();
        /// <inheritdoc/>
        public override void Cut() => FocusedTextBox?.Cut();
        /// <inheritdoc/>
        public override void Copy() => FocusedTextBox?.Copy();
        /// <inheritdoc/>
        public override void Paste() => FocusedTextBox?.Paste();

        /// <summary>Keeps the designed size as the smallest size without scroll bars, like a dialog template.</summary>
        internal override void PrepareForFrame()
        {
            if (AutoScrollMinSize.IsEmpty)
                SetScrollSizes(ClientSize);
        }
    }

    /// <summary>
    /// A view that shows a <see cref="System.Windows.Forms.Form"/> without its border, so that an existing form can edit a
    /// document unchanged.
    /// </summary>
    /// <typeparam name="TForm">
    /// The form. Implement <see cref="IWFCDocumentForm"/> to get the document, and <see cref="IWFCCommandTarget"/> to handle
    /// commands.
    /// </typeparam>
    /// <remarks>
    /// Use this class directly as the view of a document template. If the form closes itself, the frame closes its window, and the document with the last one.
    /// </remarks>
    public class WFCFormView<TForm> : WFCFormView where TForm : Form, new()
    {
        /// <summary>Initializes the view with a new form.</summary>
        public WFCFormView() : this(new TForm())
        {
        }

        /// <summary>Initializes the view with a form, for example in <see cref="WFCDocTemplate{D, V}.ViewFactory"/>.</summary>
        /// <param name="form">The form, which the view disposes.</param>
        public WFCFormView(TForm form)
        {
            ArgumentNullException.ThrowIfNull(form);
            Form = form;
            Size size = form.ClientSize;
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.WindowState = FormWindowState.Normal;
            SetScrollSizes(size);
            form.Dock = DockStyle.Fill;
            form.FormClosing += Form_FormClosing;
            Controls.Add(form);
        }

        /// <summary>Gets the form.</summary>
        [Browsable(false)]
        public TForm Form { get; }

        /// <summary>Offers a command to the form, and then to this view and its document.</summary>
        /// <param name="message">The command, or a question about it.</param>
        /// <returns>Whether the message was handled, which ends the route.</returns>
        public override bool OnCmdMsg(WFCCommandMessage message) =>
            (Form as IWFCCommandTarget)?.OnCmdMsg(message) == true || base.OnCmdMsg(message);

        /// <inheritdoc/>
        public override void OnInitialUpdate()
        {
            (Form as IWFCDocumentForm)?.AttachDocument(Document);
            Form.Show();
            base.OnInitialUpdate();
        }

        /// <inheritdoc/>
        public override void OnUpdate(WFCDocument document, object? hint)
        {
            (Form as IWFCDocumentForm)?.OnUpdate(document, hint);
            base.OnUpdate(document, hint);
        }

        private void Form_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (e.Cancel || GetParentFrame() is not { } frame)
                return;
            e.Cancel = true;
            // The form is still running its own code.
            BeginInvoke(() =>
            {
                if (Document is not null)
                    frame.CloseWindow(this);
            });
        }
    }

    /// <summary>A form that shows a document in a <see cref="WFCFormView{TForm}"/>.</summary>
    public interface IWFCDocumentForm
    {
        /// <summary>Called once, before the form is shown.</summary>
        /// <param name="document">The document to show. <see cref="OnUpdate"/> is called afterwards.</param>
        void AttachDocument(WFCDocument document);

        /// <summary>Called when the form must show the current content of the document.</summary>
        /// <param name="document">The changed document.</param>
        /// <param name="hint">Optional application-defined information about the change.</param>
        void OnUpdate(WFCDocument document, object? hint);
    }
}
