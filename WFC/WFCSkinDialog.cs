namespace DrSounds.WFC
{
    /// <summary>
    /// Lets the user choose a tint and an accent. The application shows them immediately, and Cancel restores the old ones.
    /// </summary>
    /// <remarks><see cref="WFCFrame.ShowSkinDialog"/> and <see cref="WFCCommand.ViewSkin"/> show it.</remarks>
    public sealed class WFCSkinDialog : WFCDialog
    {
        private readonly WFCApp app;
        private readonly WFCSkin? original = WFCVisualManager.GetSkin();
        private readonly CheckBox useTint = new() { Name = "UseTint", Text = "&Tint of the window:", AutoSize = true };
        private readonly CheckBox useAccent = new() { Name = "UseAccent", Text = "&Accent of the selection:", AutoSize = true };
        private readonly Button tint = new() { Name = "Tint", Size = new Size(110, 27) };
        private readonly Button accent = new() { Name = "Accent", Size = new Size(110, 27) };

        /// <summary>Initializes the dialog.</summary>
        /// <param name="app">The application, which saves the colors.</param>
        public WFCSkinDialog(WFCApp app)
        {
            ArgumentNullException.ThrowIfNull(app);
            this.app = app;
            Text = "Colors";
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(330, 150);
            Padding = new Padding(8);

            // A color that is not used yet starts as that of the theme.
            WFCColorTable colors = WFCVisualManager.GetInstance().ColorTable;
            Initialize(useTint, tint, original?.Tint ?? Color.Empty, colors.MenuStripGradientBegin);
            Initialize(useAccent, accent, original?.Accent ?? Color.Empty, colors.MenuItemSelected);

            TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(useTint, 0, 0);
            layout.Controls.Add(tint, 1, 0);
            layout.Controls.Add(useAccent, 0, 1);
            layout.Controls.Add(accent, 1, 1);
            useTint.Anchor = useAccent.Anchor = AnchorStyles.Left;

            Button ok = new() { Text = "OK", AutoSize = true, MinimumSize = new Size(75, 25), DialogResult = DialogResult.OK };
            Button cancel = new() { Text = "Cancel", AutoSize = true, MinimumSize = new Size(75, 25), DialogResult = DialogResult.Cancel };
            FlowLayoutPanel footer = new() { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
            footer.Controls.Add(cancel);
            footer.Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = cancel;
            Controls.Add(layout);
            Controls.Add(footer);
        }

        /// <summary>Saves the colors.</summary>
        protected override bool OnOK()
        {
            if (!base.OnOK())
                return false;
            try
            {
                app.SaveSkin(WFCVisualManager.GetSkin());
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        /// <summary>Restores the colors from before the dialog.</summary>
        protected override bool OnCancel()
        {
            if (!base.OnCancel())
                return false;
            WFCVisualManager.SetSkin(original);
            return true;
        }

        private void Initialize(CheckBox use, Button button, Color color, Color fallback)
        {
            use.Checked = !color.IsEmpty;
            ShowColor(button, color.IsEmpty ? fallback : color);
            use.CheckedChanged += (_, _) => Preview();
            button.Click += (_, _) =>
            {
                using ColorDialog dialog = new() { Color = button.BackColor, FullOpen = true };
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                ShowColor(button, dialog.Color);
                use.Checked = true;
                Preview();
            };
        }

        private static void ShowColor(Button button, Color color)
        {
            button.BackColor = Color.FromArgb(color.R, color.G, color.B);
            button.ForeColor = color.GetBrightness() > 0.5f ? Color.Black : Color.White;
            button.Text = WFCApp.Format(color);
        }

        private void Preview() => WFCVisualManager.SetSkin(new WFCSkin(
            useTint.Checked ? tint.BackColor : Color.Empty,
            useAccent.Checked ? accent.BackColor : Color.Empty));
    }
}
