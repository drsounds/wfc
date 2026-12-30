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
                Controls.Remove(tableLayoutPanel1);
                tableLayoutPanel1.Dispose();
                IsMdiContainer = true;
                menuStrip1.MdiWindowListItem = windowToolStripMenuItem;
                windowToolStripMenuItem.DropDownItems.Add("Cascade", null, (_, _) => LayoutMdi(MdiLayout.Cascade));
                windowToolStripMenuItem.DropDownItems.Add("Tile Horizontally", null, (_, _) => LayoutMdi(MdiLayout.TileHorizontal));
                windowToolStripMenuItem.DropDownItems.Add("Tile Vertically", null, (_, _) => LayoutMdi(MdiLayout.TileVertical));
                windowToolStripMenuItem.DropDownItems.Add("Arrange Icons", null, (_, _) => LayoutMdi(MdiLayout.ArrangeIcons));
                MdiChildActivate += (_, _) => UpdateWindowTitle();
            }
            else
            {
                tableLayoutPanel1.SetColumnSpan(documentTabs, tableLayoutPanel1.ColumnCount);
                tableLayoutPanel1.SetRowSpan(documentTabs, tableLayoutPanel1.RowCount);
                tableLayoutPanel1.Controls.Add(documentTabs, 0, 0);
                documentTabs.SelectedIndexChanged += documentTabs_SelectedIndexChanged;
            }
            ToolStripMenuItem close = new("Close") { ShortcutKeys = Keys.Control | Keys.F4 };
            fileToolStripMenuItem.DropDownItems.Insert(fileToolStripMenuItem.DropDownItems.IndexOf(openToolStripMenuItem) + 1, close);
            close.Click += (_, _) => CloseActiveDocument();
            ToolStripMenuItem preview = new("Print Preview");
            fileToolStripMenuItem.DropDownItems.Insert(fileToolStripMenuItem.DropDownItems.IndexOf(printToolStripMenuItem) + 1, preview);
            printToolStripMenuItem.Click += (_, _) => PrintActiveView(false);
            preview.Click += (_, _) => PrintActiveView(true);
            undoToolStripMenuItem.Click += (_, _) => ExecuteEdit(view => view.CanUndo, view => view.Undo());
            readyToolStripMenuItem.Click += (_, _) => ExecuteEdit(view => view.CanRedo, view => view.Redo());
            cutToolStripMenuItem.Click += (_, _) => ExecuteEdit(view => view.CanCut, view => view.Cut());
            copyToolStripMenuItem.Click += (_, _) => ExecuteEdit(view => view.CanCopy, view => view.Copy());
            pasteToolStripMenuItem1.Click += (_, _) => ExecuteEdit(view => view.CanPaste, view => view.Paste());
            fileToolStripMenuItem.DropDownOpening += (_, _) =>
            {
                close.Enabled = ActiveDocument is not null;
                printToolStripMenuItem.Enabled = preview.Enabled = ActiveView?.CanPrint == true;
            };
            // The shortcut of a disabled item does not work.
            fileToolStripMenuItem.DropDownClosed += (_, _) => close.Enabled = true;
            editToolStripMenuItem.DropDownOpening += (_, _) => UpdateEditCommands();
            InitializeToolBars();
        }

        private Control? ActiveDocumentHost => IsMdiContainer ? ActiveMdiChild : documentTabs.SelectedTab;
        private WFCDocument? ActiveDocument => ActiveDocumentHost?.Tag as WFCDocument;
        private WFCView? ActiveView => ActiveDocumentHost?.Controls.OfType<WFCView>().FirstOrDefault();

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

            NewDocument(template);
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

            OpenDocument(dialog.FileName, dialog.FilterIndex <= App.DocTemplates.Count
                ? App.DocTemplates[dialog.FilterIndex - 1]
                : null);
        }

        /// <summary>Gets the active document, like the MFC <c>CFrameWnd::GetActiveDocument</c> method.</summary>
        /// <returns>The active document, or null if no document is open.</returns>
        public WFCDocument? GetActiveDocument() => ActiveDocument;

        /// <summary>Creates a document and shows it, without asking for a template. Errors are shown to the user.</summary>
        /// <param name="template">The template that creates the document.</param>
        /// <returns>The document, or null if it could not be created or the user kept the document it would replace.</returns>
        public WFCDocument? NewDocument(WFCDocTemplate template)
        {
            ArgumentNullException.ThrowIfNull(template);
            try
            {
                WFCDocument document = template.CreateDocument();
                if (!ReplaceSingleDocument(template))
                    return null;
                AddDocument(template, document);
                return document;
            }
            catch (Exception exception)
            {
                ShowError(exception);
                return null;
            }
        }

        /// <summary>
        /// Opens a file and shows its document, like the MFC <c>CWinApp::OpenDocumentFile</c> method. A file that is
        /// already open is activated instead. Errors are shown to the user.
        /// </summary>
        /// <param name="filePath">The path to open.</param>
        /// <param name="template">
        /// The template that loads the file, or null to choose a template of <see cref="App"/> by the file extension.
        /// </param>
        /// <returns>The document, or null if it could not be opened or the user kept the document it would replace.</returns>
        public WFCDocument? OpenDocument(string filePath, WFCDocTemplate? template = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            template ??= App.DocTemplates.FirstOrDefault(candidate =>
                string.Equals(Path.GetExtension(filePath), candidate.FileExtension, StringComparison.OrdinalIgnoreCase))
                ?? (App.DocTemplates.Count == 1 ? App.DocTemplates[0] : null);
            if (template is null)
            {
                MessageBox.Show(this, "No registered document type supports this file.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }

            try
            {
                string fullPath = Path.GetFullPath(filePath);
                if (documentTemplates.Keys.FirstOrDefault(candidate =>
                    string.Equals(candidate.FilePath, fullPath, StringComparison.OrdinalIgnoreCase)) is { } openDocument)
                {
                    ActivateDocument(openDocument);
                    return openDocument;
                }

                WFCDocument document = template.OpenDocument(filePath);
                if (!ReplaceSingleDocument(template))
                    return null;
                AddDocument(template, document);
                return document;
            }
            catch (Exception exception)
            {
                ShowError(exception);
                return null;
            }
        }

        /// <summary>Closes a document, asking the user to save unsaved changes.</summary>
        /// <param name="document">A document that is open in this frame.</param>
        /// <returns>Whether the document was closed; false if the user cancelled.</returns>
        /// <exception cref="ArgumentException"><paramref name="document"/> is not open in this frame.</exception>
        public bool CloseDocument(WFCDocument document)
        {
            ArgumentNullException.ThrowIfNull(document);
            if (!documentTemplates.ContainsKey(document))
                throw new ArgumentException("The document is not open in this frame.", nameof(document));
            if (!ConfirmCloseDocument(document))
                return false;
            RemoveDocument(document);
            return true;
        }

        private void CloseActiveDocument()
        {
            if (ActiveDocument is { } document)
                CloseDocument(document);
        }

        /// <inheritdoc/>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            // MDI child windows ask for themselves when their parent closes.
            if (!e.Cancel && !IsMdiContainer)
                e.Cancel = documentTemplates.Keys.ToArray().Any(document => !ConfirmCloseDocument(document));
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
                RemoveDocument(document);

            return true;
        }

        private Control GetDocumentHost(WFCDocument document) => IsMdiContainer
            ? MdiChildren.First(child => ReferenceEquals(child.Tag, document))
            : documentTabs.TabPages.Cast<TabPage>().First(tab => ReferenceEquals(tab.Tag, document));

        private void ActivateDocument(WFCDocument document)
        {
            if (GetDocumentHost(document) is Form child)
            {
                if (child.WindowState == FormWindowState.Minimized)
                    child.WindowState = FormWindowState.Normal;
                child.Activate();
            }
            else
            {
                documentTabs.SelectedTab = (TabPage)GetDocumentHost(document);
            }
        }

        private void RemoveDocument(WFCDocument document)
        {
            Control host = GetDocumentHost(document);
            document.ModifiedChanged -= document_ModifiedChanged;
            documentTemplates.Remove(document);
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
            UpdateWindowTitle();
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

            // Show the document that the question is about.
            ActivateDocument(document);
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
