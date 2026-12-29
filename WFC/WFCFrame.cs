using System.ComponentModel;

namespace WFC
{
    /// <summary>Hosts document views in tabs and provides document file commands.</summary>
    public partial class WFCFrame : Form
    {
        private readonly TabControl documentTabs = new() { Dock = DockStyle.Fill };
        private readonly Dictionary<WFCDocument, WFCDocTemplate> documentTemplates = new();

        /// <summary>Gets or sets the application that supplies document templates.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public required WFCApp App { get; set; }

        /// <summary>Initializes the frame.</summary>
        public WFCFrame()
        {
            InitializeComponent();
            tableLayoutPanel1.Dock = DockStyle.Fill;
            tableLayoutPanel1.SetColumnSpan(documentTabs, tableLayoutPanel1.ColumnCount);
            tableLayoutPanel1.SetRowSpan(documentTabs, tableLayoutPanel1.RowCount);
            tableLayoutPanel1.Controls.Add(documentTabs, 0, 0);
            documentTabs.SelectedIndexChanged += documentTabs_SelectedIndexChanged;
        }

        private WFCDocument? ActiveDocument => documentTabs.SelectedTab?.Tag as WFCDocument;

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
                if (!document.IsModified)
                    continue;

                DialogResult result = MessageBox.Show(this, $"Save changes to {document.Title}?",
                    "Unsaved changes", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                if (result == DialogResult.Cancel)
                    return false;
                if (result == DialogResult.Yes &&
                    !(document.FilePath is { } path
                        ? SaveDocument(document, path)
                        : SaveAsDocument(document)))
                    return false;
            }

            foreach (WFCDocument document in existingDocuments)
            {
                document.ModifiedChanged -= document_ModifiedChanged;
                documentTemplates.Remove(document);
                TabPage page = documentTabs.TabPages
                    .Cast<TabPage>()
                    .First(tab => ReferenceEquals(tab.Tag, document));
                documentTabs.TabPages.Remove(page);
                page.Dispose();
            }

            return true;
        }

        private void AddDocument(WFCDocTemplate template, WFCDocument document)
        {
            WFCView view = template.CreateView(document);
            TabPage page = new(document.Title) { Tag = document };
            view.Dock = DockStyle.Fill;
            page.Controls.Add(view);
            documentTemplates.Add(document, template);
            document.ModifiedChanged += document_ModifiedChanged;
            documentTabs.TabPages.Add(page);
            documentTabs.SelectedTab = page;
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
            if (ActiveDocument is { } document)
            {
                string title = $"{document.Title}{(document.IsModified ? "*" : string.Empty)}";
                documentTabs.SelectedTab!.Text = title;
                Text = $"{title} - WFC";
            }
            else
                Text = "WFC";
        }

        private void ShowError(Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Document error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
