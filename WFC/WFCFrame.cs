using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace DrSounds.WFC
{
    /// <summary>Hosts document views in tabs or MDI child windows and provides document file commands.</summary>
    public partial class WFCFrame : Form, IWFCCommandTarget
    {
        /// <summary>The controls that show documents.</summary>
        /// <remarks>Not fields of the frame, because the designer would add those to every derived frame.</remarks>
        private sealed class DocumentArea
        {
            public TabControl Tabs { get; } = new() { Dock = DockStyle.Fill };
            public Panel Single { get; } = new() { Dock = DockStyle.Fill };
        }

        private readonly IContainer components = new Container();
        private readonly WFCStandardMenu standardMenu = new();
        private readonly DocumentArea documentArea = new();
        private readonly Dictionary<WFCDocument, WFCDocTemplate> documentTemplates = new();
        private WFCDocumentMode documentMode;
        private bool useStandardBars = true;
        private bool acceptFiles;
        private bool prefixTitle = true;
        private bool addToTitle = true;
        private string title = "WFC";

        /// <summary>Gets or sets the application that supplies document templates.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public required WFCApp App { get; set; }

        /// <summary>Initializes the frame.</summary>
        public WFCFrame() : this(WFCDocumentMode.Tabbed)
        {
        }

        /// <summary>Initializes the frame with tabbed or MDI document hosting.</summary>
        /// <param name="useMdi">Whether to host documents in MDI child windows.</param>
        public WFCFrame(bool useMdi) : this(useMdi ? WFCDocumentMode.Mdi : WFCDocumentMode.Tabbed)
        {
        }

        /// <summary>Initializes the frame.</summary>
        /// <param name="documentMode">How the frame shows documents.</param>
        public WFCFrame(WFCDocumentMode documentMode)
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Name = "WFCFrame";
            base.Text = title;
            documentArea.Tabs.SelectedIndexChanged += documentTabs_SelectedIndexChanged;
#if !WINDOWS
            // Majorsilence.Forms has the event but not the method to override.
            MdiChildActivate += (_, _) =>
            {
                if (IsMdiContainer)
                    UpdateMenu();
            };
#endif
            MdiChildActivate += (_, _) =>
            {
                if (ActiveMdiChild is { } child)
                    WFCVisualStyle.EnsureApplied(child);
                UpdateWindowTitle();
            };
            Controls.Add(documentArea.Tabs);
            Controls.Add(standardMenu.Strip);
            MainMenuStrip = standardMenu.Strip;
            standardMenu.SetMode(WFCDocumentMode.Tabbed);
            InitializeToolBars();
            BindStandardCommands();
            DocumentMode = documentMode;
            ResumeLayout(false);
            PerformLayout();
        }

        /// <summary>
        /// Gets or sets how the frame shows documents: in tabs, in MDI child windows, or one document at a time.
        /// </summary>
        /// <exception cref="InvalidOperationException">The property is changed while documents are open.</exception>
        [Category("WFC")]
        [Description("How the frame shows documents: in tabs, in MDI child windows, or one document at a time (SDI).")]
        [DefaultValue(WFCDocumentMode.Tabbed)]
        [RefreshProperties(RefreshProperties.All)]
        public WFCDocumentMode DocumentMode
        {
            get => documentMode;
            set
            {
                if (!Enum.IsDefined(value))
                    throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(WFCDocumentMode));
                if (documentMode == value)
                    return;
                if (documentTemplates.Count > 0)
                    throw new InvalidOperationException("The document mode cannot change while documents are open.");

                if (documentMode == WFCDocumentMode.Mdi)
                    base.IsMdiContainer = false;
                else
                    Controls.Remove(DocumentControl);
                documentMode = value;
                if (documentMode == WFCDocumentMode.Mdi)
                    base.IsMdiContainer = true;
                else
                    Controls.Add(DocumentControl);
                standardMenu.SetMode(value);
                ArrangeBars();
            }
        }

        /// <summary>
        /// Gets or sets whether the frame shows its own menu and Standard toolbar. Set this to
        /// <see langword="false"/> to design your own; the commands keep working.
        /// </summary>
        [Category("WFC")]
        [Description("Whether the frame shows its own menu and Standard toolbar. Set this to False to design your own.")]
        [DefaultValue(true)]
        [RefreshProperties(RefreshProperties.All)]
        public bool UseStandardBars
        {
            get => useStandardBars;
            set
            {
                if (useStandardBars == value)
                    return;
                useStandardBars = value;
                ShowTemplateMenu(null);
                if (value)
                {
                    Controls.Add(standardMenu.Strip);
                    base.MainMenuStrip ??= standardMenu.Strip;
                    BindStandardCommands();
                    DockControlBar(StandardToolBar);
                }
                else
                {
                    Controls.Remove(standardMenu.Strip);
                    if (ReferenceEquals(base.MainMenuStrip, standardMenu.Strip))
                        base.MainMenuStrip = null;
                    foreach ((ToolStripMenuItem item, _) in standardMenu.Commands)
                        UnbindCommand(item);
                    dockManager.Remove(StandardToolBar);
                }
                UpdateMenu();
                ArrangeBars();
            }
        }

        /// <summary>Gets or sets the main menu, which is the menu of the frame unless you replace it.</summary>
        /// <remarks>
        /// While a document is active whose template has a <see cref="WFCDocTemplate.MenuFactory"/>, the frame shows that menu
        /// instead. This property still refers to the menu of the frame.
        /// </remarks>
        [DefaultValue((string?)null)]
        [TypeConverter(typeof(ReferenceConverter))]
        public new MenuStrip? MainMenuStrip
        {
            // The designer must not write code for a menu that belongs to the frame.
            get => DesignMode && ReferenceEquals(FrameMenu, standardMenu.Strip) ? null : FrameMenu;
            set
            {
                if (shownTemplateMenu is null)
                    base.MainMenuStrip = value;
                else
                    hiddenFrameMenu = value;
            }
        }

        /// <summary>Gets or sets whether documents open in MDI child windows. Use <see cref="DocumentMode"/> instead.</summary>
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new bool IsMdiContainer
        {
            get => documentMode == WFCDocumentMode.Mdi;
            set
            {
                if (value != IsMdiContainer)
                    DocumentMode = value ? WFCDocumentMode.Mdi : WFCDocumentMode.Tabbed;
            }
        }

        /// <summary>
        /// Gets the text of the title bar, or sets the title of the application, to which the frame adds the title of
        /// the active document.
        /// </summary>
        [AllowNull]
        public override string Text
        {
            get => base.Text;
            set
            {
                title = value ?? string.Empty;
                UpdateWindowTitle();
            }
        }

        /// <summary>
        /// Gets or sets whether the title bar shows the document before the application, like the MFC
        /// <c>FWS_PREFIXTITLE</c> style. Set this to <see langword="false"/> for "Application - Document".
        /// </summary>
        [Category("WFC")]
        [Description("Whether the title bar shows the title of the document before that of the application.")]
        [DefaultValue(true)]
        public bool PrefixTitle
        {
            get => prefixTitle;
            set
            {
                prefixTitle = value;
                UpdateWindowTitle();
            }
        }

        /// <summary>
        /// Gets or sets whether the title bar shows the title of the active document, like the MFC <c>FWS_ADDTOTITLE</c>
        /// style. Windows always adds the title of a maximized MDI window.
        /// </summary>
        [Category("WFC")]
        [Description("Whether the title bar shows the title of the active document.")]
        [DefaultValue(true)]
        public bool AddToTitle
        {
            get => addToTitle;
            set
            {
                addToTitle = value;
                UpdateWindowTitle();
            }
        }

        private Control DocumentControl =>
            documentMode == WFCDocumentMode.Sdi ? documentArea.Single : documentArea.Tabs;

        private WFCHost? ActiveDocumentHost => documentMode switch
        {
            WFCDocumentMode.Mdi => ActiveMdiChild,
            WFCDocumentMode.Sdi => documentArea.Single.Controls.Cast<Control>().FirstOrDefault(),
            _ => documentArea.Tabs.SelectedTab
        };
        private WFCDocument? ActiveDocument => ActiveDocumentHost?.Tag as WFCDocument;
        private WFCView? ActiveView => ActiveDocumentHost?.Controls.OfType<WFCView>().FirstOrDefault();
        private IEnumerable<WFCHost> DocumentHosts => documentMode == WFCDocumentMode.Mdi
            ? MdiChildren
            : documentArea.Tabs.TabPages.Cast<Control>().Concat(documentArea.Single.Controls.Cast<Control>());

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components.Dispose();
                ToolBox?.Dispose();
                DisposeMenus();
                // These may not be on the frame.
                standardMenu.Strip.Dispose();
                documentArea.Tabs.Dispose();
                documentArea.Single.Dispose();
            }
            base.Dispose(disposing);
        }

        private void ExecuteEdit(Func<WFCView, bool> canExecute, Action<WFCView> execute)
        {
            if (ActiveView is { } view && canExecute(view))
                execute(view);
        }

        /// <inheritdoc/>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData) =>
            ExecuteShortcut(keyData) || base.ProcessCmdKey(ref msg, keyData);

        private void PrintActiveView(bool preview)
        {
            if (ActiveView is not { CanPrint: true } view)
                return;

            try
            {
                using PrintDocument? document = CreatePrintDocument(view);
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
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                        return;
                    // As in MFC, the next print job starts with the same printer and paper, but not with the same pages.
                    PageSettings settings = (PageSettings)document.DefaultPageSettings.Clone();
                    settings.PrinterSettings = (PrinterSettings)document.PrinterSettings.Clone();
                    settings.PrinterSettings.Copies = 1;
                    settings.PrinterSettings.PrintRange = PrintRange.AllPages;
                    settings.PrinterSettings.PrintToFile = false;
                    App.PageSettings = settings;
                    document.Print();
                }
            }
            catch (Exception exception)
            {
                ShowError(exception);
            }
        }

        /// <summary>Prints the active view without a dialog, like <c>ID_FILE_PRINT_DIRECT</c>.</summary>
        /// <param name="printerName">The printer, or an empty string for the default one.</param>
        internal bool PrintDirect(string printerName)
        {
            if (ActiveView is not { CanPrint: true } view)
                return false;
            try
            {
                using PrintDocument? document = CreatePrintDocument(view);
                if (document is null)
                    return false;
                if (printerName.Length > 0)
                    document.PrinterSettings.PrinterName = printerName;
                if (!document.PrinterSettings.IsValid)
                    throw new InvalidPrinterException(document.PrinterSettings);
                document.Print();
                return true;
            }
            catch (Exception exception)
            {
                ShowError(exception);
                return false;
            }
        }

        /// <summary>Creates a print document with the printer and paper from Print Setup.</summary>
        private PrintDocument? CreatePrintDocument(WFCView view)
        {
            PrintDocument? document = view.CreatePrintDocument();
            if (document is null || App.PageSettings is not { } setup)
                return document;
            // Print Setup has no margins, so those of the view apply.
            Margins margins = document.DefaultPageSettings.Margins;
            document.PrinterSettings = (PrinterSettings)setup.PrinterSettings.Clone();
            PageSettings settings = (PageSettings)setup.Clone();
            settings.PrinterSettings = document.PrinterSettings;
            settings.Margins = margins;
            document.DefaultPageSettings = settings;
            return document;
        }

        private void PrintSetup()
        {
            try
            {
                PageSettings settings = (PageSettings)(App.PageSettings ?? new PageSettings()).Clone();
                settings.PrinterSettings = (PrinterSettings)settings.PrinterSettings.Clone();
                using WFCPrintSetupDialog dialog = new() { PageSettings = settings };
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    App.PageSettings = dialog.PageSettings;
            }
            catch (Exception exception)
            {
                ShowError(exception);
            }
        }

        private void FileNew()
        {
            if (App.DocTemplates.Count == 0)
                return;
            // As in MFC, there is nothing to choose with one document type.
            if (App.DocTemplates.Count == 1)
            {
                NewDocument(App.DocTemplates[0]);
                return;
            }

            using CreateNew dialog = new(App.DocTemplates);
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedTemplate is not { } template)
                return;

            NewDocument(template);
        }

        private void FileOpen()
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
                // As in MFC, a frame for one document does not number them.
                if (documentMode != WFCDocumentMode.Sdi && document.Title == template.Title)
                    template.SetDefaultTitle(document);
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

        /// <summary>
        /// Opens another window for the active document, like <c>CMDIFrameWnd::OnWindowNew</c>. This is only possible with
        /// <see cref="WFCDocumentMode.Mdi"/>. Errors are shown to the user.
        /// </summary>
        /// <returns>
        /// The new view, which the template creates and adds to <see cref="WFCDocument.Views"/>, or null if no window was
        /// opened.
        /// </returns>
        public WFCView? NewWindow()
        {
            if (documentMode != WFCDocumentMode.Mdi || ActiveDocument is not { } document)
                return null;
            try
            {
                WFCDocTemplate template = documentTemplates[document];
                WFCView view = template.CreateView(document);
                ShowView(template, document, view);
                return view;
            }
            catch (Exception exception)
            {
                ShowError(exception);
                return null;
            }
        }

        /// <summary>Closes the window of a view, and its document if there is no other window.</summary>
        internal void CloseWindow(WFCView view)
        {
            if (DocumentHosts.FirstOrDefault(host => host.Controls.Contains(view)) is not { Tag: WFCDocument document } host)
                return;
            if (host is Form child && GetDocumentHosts(document).Skip(1).Any())
                child.Close();
            else
                CloseDocument(document);
        }

        /// <summary>
        /// Lets the user open files by dropping them on the frame, like <c>CWnd::DragAcceptFiles</c>. Call this in the
        /// constructor of the frame or in <see cref="WFCApp.CreateFrame"/>.
        /// </summary>
        /// <param name="accept">Whether to accept files.</param>
        public void DragAcceptFiles(bool accept = true)
        {
            acceptFiles = accept;
            AllowDrop = accept;
        }

        /// <inheritdoc/>
        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);
            AcceptDrag(drgevent);
        }

        /// <inheritdoc/>
        protected override void OnDragOver(DragEventArgs drgevent)
        {
            base.OnDragOver(drgevent);
            AcceptDrag(drgevent);
        }

        /// <inheritdoc/>
        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);
            if (!acceptFiles || drgevent.Data?.GetData(DataFormats.FileDrop) is not string[] files)
                return;
            // Windows Explorer waits until this method returns, and opening a file can show a message.
            BeginInvoke(() =>
            {
                Activate();
                foreach (string file in files)
                    OpenDocument(file);
            });
        }

        private void AcceptDrag(DragEventArgs e)
        {
            if (acceptFiles && e.Effect == DragDropEffects.None && e.AllowedEffect.HasFlag(DragDropEffects.Copy)
                && e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
                e.Effect = DragDropEffects.Copy;
        }

        /// <summary>Opens a file for another instance of the application.</summary>
        internal void OpenFromShell(string filePath)
        {
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            Activate();
            OpenDocument(filePath);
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

        private void FileSave()
        {
            WFCDocument? document = ActiveDocument;
            if (document is null)
                return;

            if (document.FilePath is { } path)
                SaveDocument(document, path);
            else
                SaveAsDocument(document);
        }

        private void FileSaveAs()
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
            bool single = documentMode == WFCDocumentMode.Sdi;
            if (template.SupportsMultipleDocuments && !single)
                return true;

            WFCDocument[] existingDocuments = documentTemplates
                .Where(entry => single || ReferenceEquals(entry.Value, template))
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

        /// <summary>Gets the windows of a document. Only MDI documents can have more than one.</summary>
        private IEnumerable<WFCHost> GetDocumentHosts(WFCDocument document) =>
            DocumentHosts.Where(host => ReferenceEquals(host.Tag, document));

        private void ActivateDocument(WFCDocument document)
        {
            WFCHost host = ActiveDocument == document ? ActiveDocumentHost! : GetDocumentHosts(document).First();
            if (host is Form child)
            {
                if (child.WindowState == FormWindowState.Minimized)
                    child.WindowState = FormWindowState.Normal;
                child.Activate();
            }
            else if (host is TabPage page)
            {
                documentArea.Tabs.SelectedTab = page;
            }
        }

        private void RemoveDocument(WFCDocument document)
        {
            WFCHost[] hosts = GetDocumentHosts(document).ToArray();
            document.ModifiedChanged -= document_ModifiedChanged;
            documentTemplates.Remove(document);
            foreach (WFCHost host in hosts)
            {
                if (host.Controls.OfType<WFCView>().FirstOrDefault() is { } view)
                    view.Document = null;
                if (host is Form child)
                {
                    child.FormClosing -= MdiChild_FormClosing;
                    child.Close();
                }
                else
                {
                    if (host is Control control)
                        control.Parent?.Controls.Remove(control);
                    host.Dispose();
                }
            }
            UpdateWindowTitle();
        }

        private void AddDocument(WFCDocTemplate template, WFCDocument document)
        {
            WFCView view = template.CreateView(document);
            documentTemplates.Add(document, template);
            document.ModifiedChanged += document_ModifiedChanged;
            ShowView(template, document, view);
        }

        /// <summary>Shows a view in a new window or tab.</summary>
        private void ShowView(WFCDocTemplate template, WFCDocument document, WFCView view)
        {
            view.PrepareForFrame();
            view.Dock = DockStyle.Fill;
            foreach (WFCCommandProvider provider in view.CommandProviders)
                provider.Connect(this);
            if (IsMdiContainer)
            {
                Form child = new()
                {
                    Text = document.Title,
                    Tag = document,
                    Icon = template.Icon,
                    // As in MFC, Windows sizes the window in proportion to the frame.
                    StartPosition = FormStartPosition.WindowsDefaultBounds,
                    MdiParent = this
                };
                WFCVisualStyle.EnsureApplied(child);
                child.Controls.Add(view);
                FormWindowState state = child.WindowState;
                child.SizeChanged += (_, _) =>
                {
                    if (state == child.WindowState)
                        return;
                    state = child.WindowState;
                    UpdateWindowTitle();
                };
                child.FormClosing += MdiChild_FormClosing;
                child.FormClosed += MdiChild_FormClosed;
#if !WINDOWS
                if (Controls.OfType<MdiClient>().FirstOrDefault() is { ClientSize: { Width: > 0, Height: > 0 } area })
                    child.Size = new Size(area.Width * 3 / 4, area.Height * 3 / 4);
#endif
#if WINDOWS
                child.Show();
#else
                // Windows maximizes a new window if the active one is maximized.
                bool maximize = ActiveMdiChild is { WindowState: FormWindowState.Maximized };
                child.Show();
                if (maximize)
                    child.WindowState = FormWindowState.Maximized;
#endif
            }
            else if (documentMode == WFCDocumentMode.Sdi)
            {
                Panel host = new() { Tag = document, Dock = DockStyle.Fill };
                host.Controls.Add(view);
                documentArea.Single.Controls.Add(host);
                view.Select();
            }
            else
            {
                TabPage page = new(document.Title) { Tag = document };
                page.Controls.Add(view);
                documentArea.Tabs.TabPages.Add(page);
                documentArea.Tabs.SelectedTab = page;
            }
            UpdateWindowTitle();
            view.OnInitialUpdate();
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
            if (sender is not Form { Tag: WFCDocument document } child)
                return;
            WFCHost[] hosts = GetDocumentHosts(document).ToArray();
            // Ask about each document once: when its last window closes, or for one of its windows if all of them close.
            bool closesAll = e.CloseReason is CloseReason.MdiFormClosing or CloseReason.FormOwnerClosing
                or CloseReason.ApplicationExitCall or CloseReason.WindowsShutDown;
            if ((closesAll ? hosts[0] == child : hosts.Length == 1) && !ConfirmCloseDocument(document))
                e.Cancel = true;
        }

        private void MdiChild_FormClosed(object? sender, FormClosedEventArgs e)
        {
            if (sender is not Form { Tag: WFCDocument document } child)
                return;

            child.Tag = null;
            if (!GetDocumentHosts(document).Any())
            {
                document.ModifiedChanged -= document_ModifiedChanged;
                documentTemplates.Remove(document);
            }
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
            // An MDI frame changes its menu when it activates a window.
            if (!IsMdiContainer)
                UpdateMenu();
            UpdateToolBox();
            foreach (IGrouping<WFCDocument, WFCHost> hosts in DocumentHosts.Where(host => host.Tag is WFCDocument)
                .GroupBy(host => (WFCDocument)host.Tag!))
            {
                bool several = hosts.Skip(1).Any();
                int number = 0;
                foreach (WFCHost host in hosts)
                {
                    number++;
                    host.Text = $"{hosts.Key.Title}{(several ? $":{number}" : "")}{(hosts.Key.IsModified ? "*" : "")}";
                }
            }
            // Not Text, which sets the title of the application.
            // Windows itself adds a maximized MDI window, as "Application - [Document]".
#if !WINDOWS
            if (addToTitle && ActiveDocumentHost is Form { WindowState: FormWindowState.Maximized } maximized)
            {
                base.Text = $"{title} - [{maximized.Text}]";
                return;
            }
#endif
            base.Text = !addToTitle || ActiveDocumentHost is not { } active
                || active is Form { WindowState: FormWindowState.Maximized } ? title
                : prefixTitle ? $"{active.Text} - {title}" : $"{title} - {active.Text}";
        }

        private void ShowError(Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Document error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
