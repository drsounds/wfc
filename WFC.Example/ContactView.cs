namespace DrSounds.WFC.Example
{
    /// <summary>A view that is designed like a form, like the MFC <c>CFormView</c> class.</summary>
    public partial class ContactView : WFCFormView
    {
        public ContactView()
        {
            InitializeComponent();
        }

        protected override void DoDataExchange(WFCDataExchange dx)
        {
            if (Document is not ContactDocument contact)
                return;
            dx.Text(nameTextBox, ref contact.Name);
            dx.Check(customerCheckBox, ref contact.IsCustomer);
            dx.Text(notesTextBox, ref contact.Notes);
            // The first invalid value ends the exchange, so the only field that can be invalid is last.
            dx.Text(ageTextBox, ref contact.Age);
            dx.MinMax(contact.Age, 0, 150);
        }

        // Do not interrupt the user with a message while they are typing.
        protected override void OnDataExchangeFailed(Control? control, string message)
        {
            if (control is not null)
                control.BackColor = Color.MistyRose;
        }

        private void Field_Changed(object sender, EventArgs e)
        {
            if (IsUpdatingData || Document is not { } document)
                return;
            ageTextBox.ResetBackColor();
            UpdateData();
            document.SetModified();
            document.UpdateAllViews(this);
        }
    }
}
