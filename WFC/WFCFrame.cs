using System.ComponentModel;
using System.Drawing.Printing;

namespace DrSounds.WFC
{
    /// <summary>Hosts document views in tabs or MDI child windows and provides document file commands.</summary>
    public partial class WFCFrame : Form
    {
        private readonly TabControl documentTabs = new() { Dock = DockStyle.Fill };
        private readonly Dictionary<WFCDocument, WFCDocTemplate> documentTemplates = new();

        /// <summary>Gets or sets the application that supplies document templates.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public required WFCApp App { get; set; }

        /// <summary>Initializes the frame.</summary>
        public WFCFrame() : this(false)
        {
        }

        /// <summary>Initializes the frame with tabbed or MDI document hosting.</summary>
        /// <param name="useMdi">Whether to host documents in MDI child windows.</param>
        public WFCFrame(bool useMdi)
        {
            InitializeComponent();
            if (useMdi)
            {
                toolStripContainer1.TopToolStripPanel.Controls.Remove(menuStrip1);
                toolStripContainer1.TopToolStripPanel.Controls.Remove(toolStrip1);
                Controls.Remove(toolStripContainer1);
                toolStripContainer1.Dispose();
                menuStrip1.Dock = DockStyle.Top;
                toolStrip1.Dock = DockStyle.Top;
                Controls.Add(toolStrip1);
                Controls.Add(menuStrip1);
                IsMdiContainer = true;
                Controls.OfType<MdiClient>().First().SendToBack();
                menuStrip1.MdiWindowListItem = windowToolStripMenuItem;
                windowToolStripMenuItem.DropDownItems.Add("Cascade", null, (_, _) => LayoutMdi(MdiLayout.Cascade));
                windowToolStripMenuItem.DropDownItems.Add("Tile Horizontally", null, (_, _) => LayoutMdi(MdiLayout.TileHorizontal));
                windowToolStripMenuItem.DropDownItems.Add("Tile Vertically", null, (_, _) => LayoutMdi(MdiLayout.TileVertical));
                windowToolStripMenuItem.DropDownItems.Add("Arrange Icons", null, (_, _) => LayoutMdi(MdiLayout.ArrangeIcons));
                MdiChildActivate += (_, _) => UpdateWindowTitle();
            }
            else
            {
                tableLayoutPanel1.Dock = DockStyle.Fill;
                tableLayoutPanel1.SetColumnSpan(documentTabs, tableLayoutPanel1.ColumnCount);
                tableLayoutPanel1.SetRowSpan(documentTabs, tableLayoutPanel1.RowCount);
                tableLayoutPanel1.Controls.Add(documentTabs, 0, 0);
                documentTabs.SelectedIndexChanged += documentTabs_SelectedIndexChanged;
            }
            ToolStripMenuItem preview = new("Print Preview");
            fileToolStripMenuItem.DropDownItems.Insert(fileToolStripMenuItem.DropDownItems.IndexOf(printToolStripMenuItem) + 1, preview);
            printToolStripMenuItem.Click += (_, _) => PrintActiveView(false);
            printToolStripButton.Click += (_, _) => PrintActiveView(false);
            preview.Click += (_, _) => PrintActiveView(true);
            undoToolStripMenuItem.Click += (_, _) => ExecuteEdit(view => view.CanUndo, view => view.Undo());
            readyToolStripMenuItem.Click += (_, _) => ExecuteEdit(view => view.CanRedo, view => view.Redo());
            cutToolStripMenuItem.Click += (_, _) => ExecuteEdit(view => view.CanCut, view => view.Cut());
            copyToolStripMenuItem.Click += (_, _) => ExecuteEdit(view => view.CanCopy, view => view.Copy());
            pasteToolStripMenuItem1.Click += (_, _) => ExecuteEdit(view => view.CanPaste, view => view.Paste());
            fileToolStripMenuItem.DropDownOpening += (_, _) =>
                printToolStripMenuItem.Enabled = preview.Enabled = ActiveView?.CanPrint == true;
            editToolStripMenuItem.DropDownOpening += (_, _) => UpdateEditCommands();
        }

        private Control? ActiveDocumentHost => IsMdiContainer ? ActiveMdiChild : documentTabs.SelectedTab;
        private WFCDocument? ActiveDocument => ActiveDocumentHost?.Tag as WFCDocument;
        private WFCView? ActiveView => ActiveDocumentHost?.Controls.OfType<WFCView>().FirstOrDefault();

        /// <inheritdoc />
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Like MFC's idle command updates, so views need not announce CanPrint changes.
            Application.Idle += Application_Idle;
            Disposed += (_, _) => Application.Idle -= Application_Idle;
        }

        private void Application_Idle(object? sender, EventArgs e)
        {
            saveToolStripButton.Enabled = ActiveDocument is not null;
            printToolStripButton.Enabled = ActiveView?.CanPrint == true;
        }

        private void UpdateEditCommands()
        {
            WFCView? view = ActiveView;
            undoToolStripMenuItem.Enabled = view?.CanUndo == true;
            readyToolStripMenuItem.Enabled = view?.CanRedo == true;
            cutToolStripMenuItem.Enabled = view?.CanCut == true;
            copyToolStripMenuItem.Enabled = view?.CanCopy == true;
            pasteToolStripMenuItem1.Enabled = view?.CanPaste == true;
        }

        private void ExecuteEdit(Func<WFCView, bool> canExecute, Action<WFCView> execute)
        {
            if (ActiveView is { } view && canExecute(view))
                execute(view);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.Z:
                    ExecuteEdit(view => view.CanUndo, view => view.Undo());
                    return true;
                case Keys.Control | Keys.Shift | Keys.Z:
                case Keys.Control | Keys.Y:
                    ExecuteEdit(view => view.CanRedo, view => view.Redo());
                    return true;
                case Keys.Control | Keys.X:
                    ExecuteEdit(view => view.CanCut, view => view.Cut());
                    return true;
                case Keys.Control | Keys.C:
                    ExecuteEdit(view => view.CanCopy, view => view.Copy());
                    return true;
                case Keys.Control | Keys.V:
                    ExecuteEdit(view => view.CanPaste, view => view.Paste());
                    return true;
                case Keys.Control | Keys.P:
                    PrintActiveView(false);
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void PrintActiveView(bool preview)
        {
            if (ActiveView is not { CanPrint: true } view)
                return;

            try
            {
                using PrintDocument? document = view.CreatePrintDocument();
                if (document is null)
                    return;
                if (preview)
                {
                    using PrintPreviewDialog dialog = new() { Document = document };
                    dialog.ShowDialog(this);
                }
                else
                {
                    using PrintDialog dialog = new() { Document = document, UseEXDialog = true };
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                        document.Print();
                }
            }
            catch (Exception exception)
            {
                ShowError(exception);
            }
        }

        private void newToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using CreateNew dialog = new(App.DocTemplates);
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedTemplate is not { } template)
                return;

            try
            {
                WFCDocument document = template.CreateDocument();
                if (!ReplaceSingleDocument(template))
                    return;
                AddDocument(template, document);
            }
            catch (Exception exception)
            {
                ShowError(exception);
            }
        }

        private void openToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (App.DocTemplates.Count == 0)
                return;

            using OpenFileDialog dialog = new()
            {
                Filter = BuildFileFilter(),
                CheckFileExists = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            WFCDocTemplate? template = dialog.FilterIndex <= App.DocTemplates.Count
                ? App.DocTemplates[dialog.FilterIndex - 1]
                : App.DocTemplates.FirstOrDefault(candidate =>
                    string.Equals(Path.GetExtension(dialog.FileName), candidate.FileExtension, StringComparison.OrdinalIgnoreCase))
                    ?? (App.DocTemplates.Count == 1 ? App.DocTemplates[0] : null);
            if (template is null)
            {
                MessageBox.Show(this, "No registered document type supports this file.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                WFCDocument document = template.OpenDocument(dialog.FileName);
                if (!ReplaceSingleDocument(template))
                    return;
                AddDocument(template, document);
            }
            catch (Exception exception)
            {
                ShowError(exception);
            }
        }

        private void saveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            WFCDocument? document = ActiveDocument;
            if (document is null)
                return;

            if (document.FilePath is { } path)
                SaveDocument(document, path);
            else
                SaveAsDocument(document);
        }

        private void saveAsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (ActiveDocument is { } document)
                SaveAsDocument(document);
        }

        private bool SaveAsDocument(WFCDocument document)
        {
            WFCDocTemplate template = documentTemplates[document];
            using SaveFileDialog dialog = new()
            {
                Filter = BuildFileFilter(),
                FilterIndex = Array.IndexOf(App.DocTemplates.ToArray(), template) + 1,
                DefaultExt = template.FileExtension.TrimStart('.'),
                AddExtension = true,
                FileName = document.FilePath is null ? document.Title : Path.GetFileName(document.FilePath)
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
                return SaveDocument(document, dialog.FileName);
            return false;
        }

        private bool SaveDocument(WFCDocument document, string filePath)
        {
            try
            {
                documentTemplates[document].SaveDocument(document, filePath);
                UpdateWindowTitle();
                return true;
            }
            catch (Exception exception)
            {
                ShowError(exception);
                return false;
            }
        }

        private bool ReplaceSingleDocument(WFCDocTemplate template)
        {
            if (template.SupportsMultipleDocuments)
                return true;

            WFCDocument[] existingDocuments = documentTemplates
                .Where(entry => ReferenceEquals(entry.Value, template))
                .Select(entry => entry.Key)
                .ToArray();

            foreach (WFCDocument document in existingDocuments)
            {
                if (!ConfirmCloseDocument(document))
                    return false;
            }

            foreach (WFCDocument document in existingDocuments)
            {
                document.ModifiedChanged -= document_ModifiedChanged;
                documentTemplates.Remove(document);
                Control host = IsMdiContainer
                    ? MdiChildren.First(child => ReferenceEquals(child.Tag, document))
                    : documentTabs.TabPages.Cast<TabPage>().First(tab => ReferenceEquals(tab.Tag, document));
                if (host.Controls.OfType<WFCView>().FirstOrDefault() is { } view)
                    view.Document = null;
                if (host is Form child)
                {
                    child.FormClosing -= MdiChild_FormClosing;
                    child.Close();
                }
                else
                {
                    documentTabs.TabPages.Remove((TabPage)host);
                    host.Dispose();
                }
            }

            return true;
        }

        private void AddDocument(WFCDocTemplate template, WFCDocument document)
        {
            WFCView view = template.CreateView(document);
            view.Dock = DockStyle.Fill;
            documentTemplates.Add(document, template);
            document.ModifiedChanged += document_ModifiedChanged;
            if (IsMdiContainer)
            {
                Form child = new() { Text = document.Title, Tag = document, MdiParent = this };
                child.Controls.Add(view);
                child.FormClosing += MdiChild_FormClosing;
                child.FormClosed += MdiChild_FormClosed;
                child.Show();
            }
            else
            {
                TabPage page = new(document.Title) { Tag = document };
                page.Controls.Add(view);
                documentTabs.TabPages.Add(page);
                documentTabs.SelectedTab = page;
            }
            UpdateWindowTitle();
        }

        private bool ConfirmCloseDocument(WFCDocument document)
        {
            if (!document.IsModified)
                return true;

            DialogResult result = MessageBox.Show(this, $"Save changes to {document.Title}?",
                "Unsaved changes", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
            return result == DialogResult.No || (result == DialogResult.Yes &&
                (document.FilePath is { } path ? SaveDocument(document, path) : SaveAsDocument(document)));
        }

        private void MdiChild_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (sender is Form { Tag: WFCDocument document } && !ConfirmCloseDocument(document))
                e.Cancel = true;
        }

        private void MdiChild_FormClosed(object? sender, FormClosedEventArgs e)
        {
            if (sender is not Form { Tag: WFCDocument document } child)
                return;

            document.ModifiedChanged -= document_ModifiedChanged;
            documentTemplates.Remove(document);
            if (child.Controls.OfType<WFCView>().FirstOrDefault() is { } view)
                view.Document = null;
            UpdateWindowTitle();
        }

        private string BuildFileFilter()
        {
            IEnumerable<string> filters = App.DocTemplates.Select(template => template.FileFilter);
            return string.Join("|", filters.Append("All files (*.*)|*.*"));
        }

        private void documentTabs_SelectedIndexChanged(object? sender, EventArgs e) => UpdateWindowTitle();
        private void document_ModifiedChanged(object? sender, EventArgs e) => UpdateWindowTitle();

        private void UpdateWindowTitle()
        {
            IEnumerable<Control> hosts = IsMdiContainer
                ? MdiChildren
                : documentTabs.TabPages.Cast<Control>();
            foreach (Control host in hosts)
            {
                if (host.Tag is WFCDocument document)
                    host.Text = $"{document.Title}{(document.IsModified ? "*" : string.Empty)}";
            }
            Text = ActiveDocumentHost is { } active ? $"{active.Text} - WFC" : "WFC";
        }

        private void ShowError(Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Document error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
