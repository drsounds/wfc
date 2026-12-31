using System.ComponentModel;

namespace DrSounds.WFC
{
    /// <summary>
    /// A form with the infrastructure of the MFC <c>CDialog</c> class: <see cref="OnInitDialog"/>, data exchange with
    /// validation, and <see cref="OnOK"/>. Design it like any other form.
    /// </summary>
    /// <remarks>
    /// Give the OK button <see cref="DialogResult.OK"/> and the Cancel button <see cref="DialogResult.Cancel"/>, as usual.
    /// The dialog stays open while <see cref="OnOK"/> returns <see langword="false"/>.
    /// </remarks>
    public class WFCDialog : Form, IWFCCommandTarget
    {
        /// <summary>Initializes the dialog.</summary>
        public WFCDialog()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
        }

        /// <summary>
        /// Gets the commands that this dialog handles while it is in a <see cref="WFCFormView{TForm}"/>. Fill it in the
        /// constructor.
        /// </summary>
        [Browsable(false)]
        protected WFCCommandMap CommandMap { get; } = new();

        /// <summary>
        /// Gets whether <see cref="UpdateData"/> is running. Check this in events such as
        /// <see cref="Control.TextChanged"/>.
        /// </summary>
        [Browsable(false)]
        protected bool IsUpdatingData { get; private set; }

        /// <inheritdoc/>
        public virtual bool OnCmdMsg(WFCCommandMessage message) => CommandMap.Dispatch(message);

        /// <summary>Shows the dialog and waits until the user closes it, like <c>CDialog::DoModal</c>.</summary>
        /// <param name="owner">The window that the dialog belongs to, or null for the active window.</param>
        /// <returns>The button that the user chose.</returns>
        public DialogResult DoModal(IWin32Window? owner = null) => ShowDialog(owner!);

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

        /// <summary>Override this to connect controls to variables, like <c>CWnd::DoDataExchange</c>.</summary>
        /// <param name="dx">Transfers and validates values.</param>
        protected virtual void DoDataExchange(WFCDataExchange dx)
        {
        }

        /// <summary>Called when the user entered invalid data. Shows a message and selects the control.</summary>
        /// <param name="control">The control with the invalid data.</param>
        /// <param name="message">An explanation for the user.</param>
        protected virtual void OnDataExchangeFailed(Control? control, string message) =>
            WFCDataExchange.ShowFailure(this, control, message);

        /// <summary>Called before the dialog is shown. The base implementation sets the controls with <see cref="UpdateData"/>.</summary>
        protected virtual void OnInitDialog() => UpdateData(false);

        /// <summary>Called when the user chooses OK. The base implementation reads the controls with <see cref="UpdateData"/>.</summary>
        /// <returns>Whether to close the dialog.</returns>
        protected virtual bool OnOK() => UpdateData(true);

        /// <summary>Called when the user chooses Cancel or closes the dialog.</summary>
        /// <returns>Whether to close the dialog.</returns>
        protected virtual bool OnCancel() => true;

        /// <inheritdoc/>
        protected override void OnLoad(EventArgs e)
        {
            if (!DesignMode)
            {
                WFCVisualStyle.ApplyToWindow(this);
#if WINDOWS
                WFCPopupMenu.Attach(this);
#endif
                OnInitDialog();
            }
            base.OnLoad(e);
        }

        /// <inheritdoc/>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel || DesignMode)
                return;
            if (DialogResult == DialogResult.OK)
                e.Cancel = !OnOK();
            else if (DialogResult == DialogResult.Cancel)
                e.Cancel = !OnCancel();
        }
    }
}
