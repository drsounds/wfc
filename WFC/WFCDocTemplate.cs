namespace DrSounds.WFC
{
    /// <summary>Describes a document type and creates, opens, and saves its documents and views.</summary>
    public abstract class WFCDocTemplate
    {
        private string fileExtension = ".wfc";
        private string? fileTypeId;
        private int untitledCount;
        private string? fileTypeName;
        private string? contentType;
        private WFCToolSet? tools;

        /// <summary>Gets or sets the document type's icon.</summary>
        public required Icon Icon { get; set; }
        /// <summary>Gets or sets the document type's title.</summary>
        public required string Title { get; set; }
        /// <summary>Gets or sets the description shown when creating a document.</summary>
        public required string Description { get; set; }
        /// <summary>Gets or sets the file extension, including its leading dot.</summary>
        /// <remarks>The default is .wfc. The setter accepts an optional dot followed by letters and digits.</remarks>
        public string FileExtension
        {
            get => fileExtension;
            set
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(value);
                string extension = value.StartsWith('.') ? value : $".{value}";
                if (extension.Length < 2 || extension.Skip(1).Any(character => !char.IsLetterOrDigit(character)))
                    throw new ArgumentException("The file extension must contain only letters and digits.", nameof(value));
                fileExtension = extension;
            }
        }

        /// <summary>
        /// Gets or sets how <see cref="WFCArchive"/> encodes the files of this type. Choose the format of the MFC application
        /// to open and save its files. The default is WFC's own format.
        /// </summary>
        public WFCArchiveFormat ArchiveFormat { get; set; }

        /// <summary>
        /// Gets or sets the code page of strings in <see cref="WFCArchiveFormat.MfcAnsi"/> files. The default is zero, for
        /// the ANSI code page of Windows, which MFC uses.
        /// </summary>
        public int AnsiCodePage { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the file type in the Windows registry (<c>regFileTypeId</c> in the document string
        /// of MFC). The default consists of the names of the application and of the document type.
        /// </summary>
        /// <remarks>Do not change this in a new version, because files stay registered with the old identifier.</remarks>
        public string FileTypeId
        {
            get => fileTypeId ?? $"{ToIdentifier(Application.ProductName)}.{ToIdentifier(Title)}";
            set
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(value);
                if (value.Contains('\\') || value.StartsWith('.'))
                    throw new ArgumentException("The identifier cannot contain a backslash or start with a period.", nameof(value));
                fileTypeId = value;
            }
        }

        /// <summary>
        /// Gets or sets the name of the file type that Windows Explorer shows, such as "Contoso Drawing". The default is
        /// <see cref="Title"/>.
        /// </summary>
        public string FileTypeName
        {
            get => fileTypeName ?? Title;
            set
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(value);
                fileTypeName = value;
            }
        }

        /// <summary>
        /// Gets or sets the MIME type of the files, such as <c>application/x-contoso-drawing</c>, or null for none.
        /// </summary>
        /// <exception cref="ArgumentException">The value is not a type and a subtype with a slash between them.</exception>
        public string? ContentType
        {
            get => contentType;
            set
            {
                if (value is not null && (value.Any(char.IsWhiteSpace) || value.Split('/') is not [{ Length: > 0 }, { Length: > 0 }]))
                    throw new ArgumentException("The content type must be a type and a subtype, such as text/plain.", nameof(value));
                contentType = value;
            }
        }

        /// <summary>
        /// Registers the file type of this template in Windows for the current user, so that Windows Explorer shows its
        /// name and icon and opens its files with the application.
        /// </summary>
        /// <param name="printCommands">
        /// Whether to also register the Print commands of Windows Explorer. Pass <see langword="true"/> if the view supports
        /// printing and the application calls <see cref="WFCApp.ProcessShellCommand"/>.
        /// </param>
        /// <exception cref="InvalidOperationException">The template has not been added to an application.</exception>
        /// <remarks>
        /// <see cref="WFCApp.RegisterShellFileTypes"/> does this for all templates, and describes what is registered. This
        /// does nothing on macOS and Linux.
        /// </remarks>
        public void RegisterShellFileType(bool printCommands = false) => RequireApp().RegisterShellFileTypes([this], printCommands);

        /// <summary>Removes what <see cref="RegisterShellFileType"/> registered.</summary>
        public void UnregisterShellFileType() => WFCShellFileTypes.Unregister([this]);

        /// <summary>
        /// Gets whether Windows opens the file type of this template with this application, for the current user. The user
        /// may still have chosen another default application for the extension.
        /// </summary>
        /// <returns>Whether the file type is registered; always false on macOS and Linux.</returns>
        public bool IsShellFileTypeRegistered() => WFCShellFileTypes.IsRegistered(this);

        /// <summary>
        /// Gets or sets the tools that the toolbox of the frame shows while a document of this type is active. It starts with
        /// <see cref="WFCTool.Pointer"/>.
        /// </summary>
        /// <remarks>
        /// A frame gets a toolbox when a template has more tools than the pointer, or with
        /// <see cref="WFCFrame.EnableToolBox"/>. Several templates can share a set. A view can replace it with
        /// <see cref="WFCView.Tools"/>.
        /// </remarks>
        public WFCToolSet Tools
        {
            get => tools ??= [];
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                tools = value;
            }
        }

        /// <summary>Whether the application has given the template tools.</summary>
        internal bool HasTools => tools?.HasTools == true;

        /// <summary>The application that the template was added to.</summary>
        internal WFCApp? App { get; set; }

        private WFCApp RequireApp() => App
            ?? throw new InvalidOperationException("Add the document template to the application before registering its file type.");

        /// <summary>
        /// Gets or sets a function that returns the menu that a frame shows while a document of this type is active, like the
        /// menu resource of an MFC document template. The default is null, for the menu of the frame.
        /// </summary>
        /// <remarks>
        /// The function is called once for each frame, before it is shown. It can create a menu with
        /// <see cref="WFCFrame.AddMenuCommand"/>, or return one from the designer of the frame. Several templates can share a
        /// menu. The frame disposes it.
        /// </remarks>
        public Func<WFCFrame, MenuStrip>? MenuFactory { get; set; }

        /// <summary>Gets the plugin that added the document type, or null if the application did.</summary>
        public WFCPlugin? Plugin { get; internal set; }

        /// <summary>Gets whether the frame may display multiple documents for this template.</summary>
        public virtual bool SupportsMultipleDocuments => true;

        /// <summary>
        /// Gives a new document a title, like <c>CDocTemplate::SetDefaultTitle</c>. The base implementation numbers the
        /// documents, unless the template only allows one.
        /// </summary>
        /// <param name="document">The new document.</param>
        /// <remarks>
        /// The frame does not call this in SDI mode, for files, or if <see cref="CreateDocument"/> has given the document
        /// another title than that of the template.
        /// </remarks>
        public virtual void SetDefaultTitle(WFCDocument document)
        {
            ArgumentNullException.ThrowIfNull(document);
            document.Title = SupportsMultipleDocuments ? $"{Title}{++untitledCount}" : Title;
        }

        /// <summary>Gets the title of a document from its path, like <c>AfxGetFileTitle</c>.</summary>
        /// <param name="filePath">The path of the document.</param>
        /// <returns>
        /// The name of the file as Windows Explorer shows it. The base implementation therefore only includes the extension
        /// if the user has not hidden it.
        /// </returns>
        protected virtual string GetFileTitle(string filePath) => WFCShellFileTypes.GetDisplayName(filePath);

        /// <summary>Creates a new document.</summary>
        /// <returns>The created document.</returns>
        public abstract WFCDocument CreateDocument();
        /// <summary>Creates a view for a document.</summary>
        /// <param name="document">The document to display.</param>
        /// <returns>The created view.</returns>
        public abstract WFCView CreateView(WFCDocument document);
        /// <summary>Loads a document from a file.</summary>
        /// <param name="filePath">The path to load.</param>
        /// <returns>The loaded document.</returns>
        public abstract WFCDocument OpenDocument(string filePath);
        /// <summary>Saves a document to a file.</summary>
        /// <param name="document">The document to save.</param>
        /// <param name="filePath">The destination path.</param>
        public abstract void SaveDocument(WFCDocument document, string filePath);

        /// <summary>Gets the file-dialog filter for this document type.</summary>
        public string FileFilter => $"{Title.Replace('|', ',')} (*{FileExtension})|*{FileExtension}";

        private static string ToIdentifier(string? name) =>
            string.Concat((name ?? string.Empty).Where(char.IsLetterOrDigit)) is { Length: > 0 } identifier ? identifier : "WFC";
    }

    /// <summary>Creates and serializes a document/view pair using factories or parameterless constructors.</summary>
    /// <typeparam name="D">The document type.</typeparam>
    /// <typeparam name="V">The view type.</typeparam>
    public class WFCDocTemplate<D, V> : WFCDocTemplate
        where D : WFCDocument
        where V : WFCView
    {
        /// <summary>Gets or sets an optional factory for new documents.</summary>
        public Func<D>? DocumentFactory { get; set; }
        /// <summary>Gets or sets an optional factory for new views.</summary>
        public Func<V>? ViewFactory { get; set; }

        /// <inheritdoc />
        public override WFCDocument CreateDocument()
        {
            D document = DocumentFactory?.Invoke()
                ?? Activator.CreateInstance(typeof(D)) as D
                ?? throw new InvalidOperationException($"Could not create a document of type {typeof(D).FullName}.");
            document.Title = Title;
            return document;
        }

        /// <inheritdoc />
        public override WFCView CreateView(WFCDocument document)
        {
            if (document is not D typedDocument)
                throw new ArgumentException($"The document must be of type {typeof(D).FullName}.", nameof(document));

            V view = ViewFactory?.Invoke()
                ?? Activator.CreateInstance(typeof(V)) as V
                ?? throw new InvalidOperationException($"Could not create a view of type {typeof(V).FullName}.");
            view.Document = typedDocument;
            return view;
        }

        /// <inheritdoc />
        public override WFCDocument OpenDocument(string filePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            D document = (D)CreateDocument();
            using FileStream stream = File.OpenRead(filePath);
            using (WFCArchive archive = new(stream, WFCArchiveMode.Loading, ArchiveFormat, AnsiCodePage))
                document.Serialize(archive);

            document.FilePath = Path.GetFullPath(filePath);
            document.Title = GetFileTitle(document.FilePath);
            document.SetModified(false);
            return document;
        }

        /// <inheritdoc />
        public override void SaveDocument(WFCDocument document, string filePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            if (document is not D typedDocument)
                throw new ArgumentException($"The document must be of type {typeof(D).FullName}.", nameof(document));

            string fullPath = Path.GetFullPath(filePath);
            // As in MFC, an error in Serialize does not damage the existing file.
            using MemoryStream buffer = new();
            using (WFCArchive archive = new(buffer, WFCArchiveMode.Storing, ArchiveFormat, AnsiCodePage))
                typedDocument.Serialize(archive);
            using (FileStream stream = File.Create(fullPath))
                buffer.WriteTo(stream);

            typedDocument.FilePath = fullPath;
            typedDocument.Title = GetFileTitle(fullPath);
            typedDocument.SetModified(false);
        }
    }
}
