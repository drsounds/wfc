namespace DrSounds.WFC
{
    /// <summary>Lets the user edit the toolbars of a frame, like the MFC <c>CMFCToolBarsCustomizeDialog</c> class.</summary>
    internal sealed class WFCCustomizeDialog : Form
    {
        private const string AllCommands = "All Commands";

        private readonly WFCDockManager manager;
        private readonly ListBox categories = new() { Dock = DockStyle.Fill, IntegralHeight = false };
        private readonly ListBox commands = new()
        {
            Dock = DockStyle.Fill,
            IntegralHeight = false,
            DrawMode = DrawMode.OwnerDrawFixed
        };
        private readonly CheckedListBox toolBars = new() { Dock = DockStyle.Fill, IntegralHeight = false, CheckOnClick = false };
        private readonly Button rename = CreateButton("Rename...");
        private readonly Button delete = CreateButton("Delete");
        private readonly Button reset = CreateButton("Reset");
        private readonly CheckBox lockToolBars = new() { Text = "Lock the toolbars", AutoSize = true };
        private readonly CheckBox toolTips = new() { Text = "Show ScreenTips on toolbars", AutoSize = true };
        private bool refreshing;

        public WFCCustomizeDialog(WFCDockManager manager)
        {
            this.manager = manager;
            Text = "Customize";
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(440, 340);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;

            TabControl tabs = new() { Dock = DockStyle.Fill };
            tabs.TabPages.Add(CreateCommandsPage());
            tabs.TabPages.Add(CreateToolBarsPage());
            tabs.TabPages.Add(CreateOptionsPage());
            Button close = CreateButton("Close");
            close.DialogResult = DialogResult.Cancel;
            close.Click += (_, _) => Close();
            CancelButton = close;
            FlowLayoutPanel footer = new()
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true
            };
            footer.Controls.Add(close);
            Padding = new Padding(8, 8, 8, 0);
            Controls.Add(tabs);
            Controls.Add(footer);

            manager.BarsChanged += Manager_BarsChanged;
            RefreshToolBars(null);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                manager.BarsChanged -= Manager_BarsChanged;
            base.Dispose(disposing);
        }

        protected override void OnLoad(EventArgs e)
        {
            WFCVisualStyle.ApplyToWindow(this);
            base.OnLoad(e);
        }

        private WFCBarEntry? SelectedToolBar =>
            toolBars.SelectedIndex >= 0 ? manager.Entries[toolBars.SelectedIndex] : null;

        private TabPage CreateCommandsPage()
        {
            commands.ItemHeight = LogicalToDeviceUnits(22);
            commands.DrawItem += Commands_DrawItem;
            commands.MouseDown += (_, e) =>
            {
                int index = commands.IndexFromPoint(e.Location);
                if (e.Button == MouseButtons.Left && index >= 0)
                    manager.StartCommandDrag((WFCCommandDefinition)commands.Items[index]);
            };
            categories.Items.AddRange(manager.GetCommands().Select(command => command.Category).Distinct().ToArray<object>());
            categories.Items.Add(AllCommands);
            categories.SelectedIndexChanged += (_, _) =>
            {
                commands.Items.Clear();
                commands.Items.AddRange(manager.GetCommands()
                    .Where(command => categories.SelectedItem is AllCommands || command.Category == (string?)categories.SelectedItem)
                    .ToArray<object>());
            };
            categories.SelectedIndex = 0;

            TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(6) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(new Label { Text = "Categories:", AutoSize = true }, 0, 0);
            layout.Controls.Add(new Label { Text = "Commands:", AutoSize = true }, 1, 0);
            layout.Controls.Add(categories, 0, 1);
            layout.Controls.Add(commands, 1, 1);
            Label hint = new()
            {
                Text = "Drag a command to a toolbar to add it. Drag a button off its toolbar to remove it, " +
                    "or right-click it for more options.",
                AutoSize = true,
                Dock = DockStyle.Fill
            };
            layout.Controls.Add(hint, 0, 2);
            layout.SetColumnSpan(hint, 2);
            return CreatePage("Commands", layout);
        }

        private TabPage CreateToolBarsPage()
        {
            toolBars.SelectedIndexChanged += (_, _) => UpdateButtons();
            toolBars.ItemCheck += (_, e) =>
            {
                if (!refreshing)
                    manager.Entries[e.Index].Band.Visible = e.NewValue == CheckState.Checked;
            };
            Button create = CreateButton("New...");
            Button resetAll = CreateButton("Reset All");
            create.Click += (_, _) =>
            {
                if (PromptName("New Toolbar", GetNewTitle()) is { } title)
                    RefreshToolBars(manager.CreateUserToolBar(title));
            };
            rename.Click += (_, _) =>
            {
                if (SelectedToolBar is { } entry && PromptName("Rename Toolbar", entry.Title) is { } title)
                    manager.RenameUserToolBar(entry, title);
            };
            delete.Click += (_, _) =>
            {
                if (SelectedToolBar is { } entry && Confirm($"Delete the toolbar '{entry.Title}'?"))
                    manager.DeleteUserToolBar(entry);
            };
            reset.Click += (_, _) =>
            {
                if (SelectedToolBar is { } entry && Confirm($"Discard your changes to the toolbar '{entry.Title}'?"))
                    manager.ResetButtons(entry);
            };
            resetAll.Click += (_, _) =>
            {
                if (Confirm("Discard all changes to toolbars and delete the toolbars that you created?"))
                    manager.ResetAll();
            };

            FlowLayoutPanel buttons = new()
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                WrapContents = false
            };
            buttons.Controls.AddRange([create, rename, delete, reset, resetAll]);
            Panel layout = new() { Dock = DockStyle.Fill, Padding = new Padding(6) };
            layout.Controls.Add(toolBars);
            layout.Controls.Add(buttons);
            return CreatePage("Toolbars", layout);
        }

        private TabPage CreateOptionsPage()
        {
            lockToolBars.CheckedChanged += (_, _) => manager.Locked = lockToolBars.Checked;
            toolTips.CheckedChanged += (_, _) => manager.ShowToolTips = toolTips.Checked;
            FlowLayoutPanel layout = new()
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(6)
            };
            layout.Controls.Add(toolTips);
            layout.Controls.Add(lockToolBars);
            return CreatePage("Options", layout);
        }

        private static TabPage CreatePage(string title, Control content)
        {
            TabPage page = new(title) { UseVisualStyleBackColor = true };
            page.Controls.Add(content);
            return page;
        }

        private static Button CreateButton(string text) => new() { Text = text, Size = new Size(90, 26) };

        private void Manager_BarsChanged(object? sender, EventArgs e) => RefreshToolBars(SelectedToolBar);

        private void RefreshToolBars(WFCBarEntry? selected)
        {
            refreshing = true;
            toolBars.Items.Clear();
            foreach (WFCBarEntry entry in manager.Entries)
                toolBars.Items.Add(entry.Title, entry.Band.Visible);
            refreshing = false;
            int index = selected is null ? -1 : manager.Entries.ToList().IndexOf(selected);
            if (toolBars.Items.Count > 0)
                toolBars.SelectedIndex = Math.Max(index, 0);
            lockToolBars.Checked = manager.Locked;
            toolTips.Checked = manager.ShowToolTips;
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            WFCBarEntry? entry = SelectedToolBar;
            rename.Enabled = delete.Enabled = entry is { IsUserDefined: true };
            reset.Enabled = entry is { IsUserDefined: false, ToolBar: not null };
        }

        private string GetNewTitle()
        {
            int number = 1;
            while (manager.Entries.Any(entry => entry.Title == $"Custom {number}"))
                number++;
            return $"Custom {number}";
        }

        private bool Confirm(string question) =>
            MessageBox.Show(this, question, Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK;

        private string? PromptName(string title, string name)
        {
            using Form prompt = new()
            {
                Text = title,
                AutoScaleDimensions = new SizeF(96F, 96F),
                AutoScaleMode = AutoScaleMode.Dpi,
                ClientSize = new Size(300, 96),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.CenterParent
            };
            Label label = new() { Text = "Toolbar name:", AutoSize = true, Location = new Point(10, 10) };
            TextBox textBox = new() { Text = name, Location = new Point(10, 30), Width = 280, MaxLength = 100 };
            Button ok = CreateButton("OK");
            Button cancel = CreateButton("Cancel");
            ok.Location = new Point(104, 62);
            cancel.Location = new Point(200, 62);
            ok.DialogResult = DialogResult.OK;
            cancel.DialogResult = DialogResult.Cancel;
            textBox.TextChanged += (_, _) => ok.Enabled = textBox.Text.Trim().Length > 0;
            prompt.Controls.AddRange([label, textBox, ok, cancel]);
            prompt.AcceptButton = ok;
            prompt.CancelButton = cancel;
            WFCVisualStyle.ApplyToWindow(prompt);
            return prompt.ShowDialog(this) == DialogResult.OK ? textBox.Text.Trim() : null;
        }

        private void Commands_DrawItem(object? sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0 || commands.Items[e.Index] is not WFCCommandDefinition definition)
                return;
            int size = LogicalToDeviceUnits(16);
            int margin = LogicalToDeviceUnits(3);
            if (definition.Button.Image is { } image)
                e.Graphics.DrawImage(image, e.Bounds.X + margin, e.Bounds.Y + margin, size, size);
            Rectangle text = Rectangle.FromLTRB(e.Bounds.X + size + 3 * margin, e.Bounds.Y, e.Bounds.Right, e.Bounds.Bottom);
            TextRenderer.DrawText(e.Graphics, definition.DisplayName, e.Font, text, e.ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            e.DrawFocusRectangle();
        }
    }
}
