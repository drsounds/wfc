using System.Globalization;

namespace DrSounds.WFC
{
    /// <summary>
    /// Transfers and validates the data of a dialog or form view, like the MFC <c>CDataExchange</c> class with the
    /// <c>DDX_*</c> and <c>DDV_*</c> functions.
    /// </summary>
    /// <remarks>
    /// Validate a value directly after transferring it, so that a message refers to the right control. The first invalid
    /// value ends the exchange.
    /// </remarks>
    public sealed class WFCDataExchange
    {
        private sealed class InvalidDataException(string message) : Exception(message);

        private Control? lastControl;

        private WFCDataExchange(bool saveAndValidate) => SaveAndValidate = saveAndValidate;

        /// <summary>Gets whether values are read from the controls; otherwise the controls are set.</summary>
        public bool SaveAndValidate { get; }

        /// <summary>Transfers text, like <c>DDX_Text</c>.</summary>
        /// <param name="control">The control.</param>
        /// <param name="value">The variable.</param>
        public void Text(Control control, ref string value)
        {
            Prepare(control);
            if (SaveAndValidate)
                value = control.Text;
            else
                SetText(control, value);
        }

        /// <summary>Transfers a whole number, like <c>DDX_Text</c>.</summary>
        /// <param name="control">The control.</param>
        /// <param name="value">The variable.</param>
        public void Text(Control control, ref int value)
        {
            Prepare(control);
            if (!SaveAndValidate)
                SetText(control, value.ToString(CultureInfo.CurrentCulture));
            else if (int.TryParse(control.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out int number))
                value = number;
            else
                Fail("Please enter an integer.");
        }

        /// <summary>Transfers a number, like <c>DDX_Text</c>.</summary>
        /// <param name="control">The control.</param>
        /// <param name="value">The variable.</param>
        public void Text(Control control, ref double value)
        {
            Prepare(control);
            if (!SaveAndValidate)
                SetText(control, value.ToString(CultureInfo.CurrentCulture));
            else if (double.TryParse(control.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double number))
                value = number;
            else
                Fail("Please enter a number.");
        }

        /// <summary>Transfers the state of a check box, like <c>DDX_Check</c>.</summary>
        /// <param name="checkBox">The check box.</param>
        /// <param name="value">The variable.</param>
        public void Check(CheckBox checkBox, ref bool value)
        {
            Prepare(checkBox);
            if (SaveAndValidate)
                value = checkBox.Checked;
            else
                checkBox.Checked = value;
        }

        /// <summary>Transfers the choice of a group of radio buttons, like <c>DDX_Radio</c>.</summary>
        /// <param name="value">The zero-based index of the checked button, or -1.</param>
        /// <param name="buttons">The buttons of the group in order.</param>
        public void Radio(ref int value, params RadioButton[] buttons)
        {
            ArgumentNullException.ThrowIfNull(buttons);
            Prepare(buttons[0]);
            if (SaveAndValidate)
            {
                value = Array.FindIndex(buttons, button => button.Checked);
                return;
            }
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].Checked = i == value;
        }

        /// <summary>Transfers the selection of a list or combo box, like <c>DDX_LBIndex</c> and <c>DDX_CBIndex</c>.</summary>
        /// <param name="list">The list or combo box.</param>
        /// <param name="value">The zero-based index of the selection, or -1.</param>
        public void Index(ListControl list, ref int value)
        {
            Prepare(list);
            if (SaveAndValidate)
                value = list.SelectedIndex;
            else
                list.SelectedIndex = value;
        }

        /// <summary>Checks the range of the value that was transferred last, like <c>DDV_MinMaxInt</c>.</summary>
        /// <param name="value">The value.</param>
        /// <param name="min">The smallest valid value.</param>
        /// <param name="max">The largest valid value.</param>
        public void MinMax(double value, double min, double max)
        {
            if (SaveAndValidate && !(value >= min && value <= max))
                Fail($"Please enter a number between {min} and {max}.");
        }

        /// <summary>Checks and limits the length of the text that was transferred last, like <c>DDV_MaxChars</c>.</summary>
        /// <param name="value">The text.</param>
        /// <param name="length">The largest valid number of characters.</param>
        public void MaxChars(string value, int length)
        {
            if (SaveAndValidate && value.Length > length)
                Fail($"Please enter no more than {length} characters.");
            else if (!SaveAndValidate && lastControl is TextBoxBase textBox)
                textBox.MaxLength = length;
        }

        /// <summary>Rejects the value that was transferred last, like <c>CDataExchange::Fail</c>. Does not return.</summary>
        /// <param name="message">An explanation for the user.</param>
        /// <exception cref="InvalidOperationException">Values are not being validated.</exception>
        [System.Diagnostics.CodeAnalysis.DoesNotReturn]
        public void Fail(string message) => throw (SaveAndValidate
            ? new InvalidDataException(message)
            : new InvalidOperationException("Only data from the user can be invalid."));

        internal static bool Run(bool saveAndValidate, Action<WFCDataExchange> exchange, Action<Control?, string> failed)
        {
            WFCDataExchange dx = new(saveAndValidate);
            try
            {
                exchange(dx);
                return true;
            }
            catch (InvalidDataException exception)
            {
                failed(dx.lastControl, exception.Message);
                return false;
            }
        }

        internal static void ShowFailure(IWin32Window owner, Control? control, string message)
        {
            MessageBox.Show(owner, message, (owner as Form ?? (owner as Control)?.FindForm())?.Text ?? string.Empty, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            control?.Select();
            (control as TextBoxBase)?.SelectAll();
        }

        private void Prepare(Control control)
        {
            ArgumentNullException.ThrowIfNull(control);
            lastControl = control;
        }

        private static void SetText(Control control, string value)
        {
            // Setting the same text would still move the caret.
            if (control.Text != value)
                control.Text = value;
        }
    }
}
