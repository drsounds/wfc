namespace DrSounds.WFC
{
    /// <summary>Lets the user enable plugins and change the preferences of aspects.</summary>
    /// <remarks><see cref="WFCFrame.ShowPreferencesDialog"/> and <see cref="WFCCommand.ToolsPreferences"/> show it.</remarks>
    public sealed class WFCPreferencesDialog : WFCDialog
    {
        private readonly record struct Editor(Control Control, Func<object> Read);

        private readonly WFCApp app;
        private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
        private readonly CheckedListBox plugins = new() { Name = "Plugins", Dock = DockStyle.Fill, IntegralHeight = false };
        private readonly PictureBox icon = new() { SizeMode = PictureBoxSizeMode.Zoom };
        private readonly Label details = new() { Name = "Details", AutoSize = false, Dock = DockStyle.Fill, UseMnemonic = false };
        private readonly ListBox pages = new() { Name = "Pages", Dock = DockStyle.Fill, IntegralHeight = false };
        private readonly Panel page = new() { Name = "Page", Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Dictionary<WFCPreference, Editor> editors = new();
        private readonly Dictionary<WFCAspect, Control> layouts = new();

        /// <summary>Initializes the dialog.</summary>
        /// <param name="app">The application.</param>
        public WFCPreferencesDialog(WFCApp app)
        {
            ArgumentNullException.ThrowIfNull(app);
            this.app = app;
            Text = "Preferences";
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 380);
            Padding = new Padding(8, 8, 8, 0);

            if (app.Plugins.IsUsed)
                tabs.TabPages.Add(CreatePluginsPage());
            TabPage settings = CreateSettingsPage();
            if (pages.Items.Count > 0)
                tabs.TabPages.Add(settings);
            else
                settings.Dispose();

            Button ok = new() { Text = "OK", AutoSize = true, MinimumSize = new Size(75, 25), DialogResult = DialogResult.OK };
            Button cancel = new() { Text = "Cancel", AutoSize = true, MinimumSize = new Size(75, 25), DialogResult = DialogResult.Cancel };
            FlowLayoutPanel footer = new() { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
            footer.Controls.Add(cancel);
            footer.Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = cancel;
            Controls.Add(tabs);
            Controls.Add(footer);
        }

        /// <summary>Saves the settings, and then enables and disables plugins, which can remove aspects with settings.</summary>
        protected override bool OnOK()
        {
            if (!base.OnOK())
                return false;
            try
            {
                foreach ((WFCPreference preference, Editor editor) in editors)
                {
                    if (preference.Aspect.App is not null)
                        preference.UntypedValue = editor.Read();
                }
                bool completed = true;
                for (int i = 0; i < plugins.Items.Count; i++)
                {
                    WFCPlugin plugin = app.Plugins.All[i];
                    bool enable = plugins.GetItemChecked(i);
                    if (enable != plugin.IsEnabled && !app.Plugins.SetEnabled(plugin, enable))
                    {
                        // The user cancelled saving a document, or can read here why the plugin failed.
                        plugins.SetItemChecked(i, plugin.IsEnabled);
                        plugins.SelectedIndex = i;
                        completed = false;
                    }
                }
                ShowDetails();
                return completed;
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                icon.Image?.Dispose();
                foreach (Control layout in layouts.Values)
                    layout.Dispose();
            }
            base.Dispose(disposing);
        }

        private TabPage CreatePluginsPage()
        {
            foreach (WFCPlugin plugin in app.Plugins.All)
                plugins.Items.Add(plugin.Title, plugin.IsEnabled);
            plugins.SelectedIndexChanged += (_, _) => ShowDetails();

            icon.Size = new Size(32, 32);
            TableLayoutPanel right = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            right.Controls.Add(icon, 0, 0);
            right.Controls.Add(details, 0, 1);
            TabPage tab = CreatePage("Plugins", plugins, right);
            if (plugins.Items.Count > 0)
                plugins.SelectedIndex = 0;
            ShowDetails();
            return tab;
        }

        private TabPage CreateSettingsPage()
        {
            foreach (WFCAspect aspect in app.AllAspects.Where(aspect => aspect.Preferences.Count > 0))
            {
                pages.Items.Add(aspect);
                layouts.Add(aspect, CreateEditors(aspect));
            }
            pages.SelectedIndexChanged += (_, _) =>
            {
                page.Controls.Clear();
                if (pages.SelectedItem is WFCAspect aspect)
                    page.Controls.Add(layouts[aspect]);
            };
            TabPage tab = CreatePage("Settings", pages, page);
            if (pages.Items.Count > 0)
                pages.SelectedIndex = 0;
            return tab;
        }

        private static TabPage CreatePage(string title, Control list, Control content)
        {
            TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(6) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(list, 0, 0);
            layout.Controls.Add(content, 1, 0);
            TabPage page = new(title) { UseVisualStyleBackColor = true };
            page.Controls.Add(layout);
            return page;
        }

        private TableLayoutPanel CreateEditors(WFCAspect aspect)
        {
            TableLayoutPanel layout = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (WFCPreference preference in aspect.Preferences)
            {
                Editor editor = CreateEditor(preference);
                editor.Control.Name = preference.Key;
                editors.Add(preference, editor);
                if (editor.Control is not CheckBox)
                    layout.Controls.Add(new Label { Text = preference.Title, AutoSize = true, UseMnemonic = false });
                layout.Controls.Add(editor.Control);
                if (preference.Description.Length > 0)
                {
                    layout.Controls.Add(new Label
                    {
                        Text = preference.Description,
                        AutoSize = true,
                        UseMnemonic = false,
                        ForeColor = SystemColors.GrayText,
                        Margin = new Padding(3, 0, 3, 8)
                    });
                }
            }
            return layout;
        }

        private static Editor CreateEditor(WFCPreference preference)
        {
            object value = preference.UntypedValue;
            switch (value)
            {
                case bool flag:
                    CheckBox checkBox = new() { Text = preference.Title.Replace("&", "&&"), Checked = flag, AutoSize = true };
                    return new Editor(checkBox, () => checkBox.Checked);
                case int number:
                    NumericUpDown upDown = new() { Minimum = int.MinValue, Maximum = int.MaxValue, Value = number, Width = 120 };
                    return new Editor(upDown, () => (int)upDown.Value);
                case string text:
                    TextBox textBox = new() { Text = text, Width = 260 };
                    return new Editor(textBox, () => textBox.Text);
                default:
                    ComboBox comboBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
                    object[] values = Enum.GetValues(preference.ValueType).Cast<object>().ToArray();
                    comboBox.Items.AddRange(values.Select(member => (object)member.ToString()!).ToArray());
                    comboBox.SelectedIndex = Array.IndexOf(values, value);
                    return new Editor(comboBox, () => comboBox.SelectedIndex >= 0 ? values[comboBox.SelectedIndex] : value);
            }
        }

        private void ShowDetails()
        {
            Image? previous = icon.Image;
            int index = plugins.SelectedIndex;
            List<string> lines = new();
            if (index >= 0 && index < app.Plugins.All.Count)
            {
                WFCPlugin plugin = app.Plugins.All[index];
                icon.Image = plugin.Icon?.ToBitmap();
                lines.Add($"{plugin.Title} {plugin.Version}".TrimEnd());
                if (plugin.Description.Length > 0)
                    lines.Add(plugin.Description);
                if (plugin.Error is { } error)
                    lines.Add($"This plugin could not be started: {error.Message}");
                string[] contents = app.AllAspects.Where(aspect => aspect.Plugin == plugin).Select(aspect => aspect.Title)
                    .Concat(app.DocTemplates.Where(template => template.Plugin == plugin).Select(template => template.Title)).ToArray();
                if (contents.Length > 0)
                    lines.Add($"Adds: {string.Join(", ", contents)}");
                if (plugin.FilePath is { } path)
                    lines.Add(path);
            }
            else
            {
                icon.Image = null;
                if (plugins.Items.Count == 0)
                    lines.Add("No plugins are installed.");
            }
            previous?.Dispose();
            lines.AddRange(app.Plugins.LoadErrors.Select(error =>
                $"{Path.GetFileName(error.FilePath)} could not be loaded: {error.Exception.Message}"));
            details.Text = string.Join($"{Environment.NewLine}{Environment.NewLine}", lines);
        }
    }
}
