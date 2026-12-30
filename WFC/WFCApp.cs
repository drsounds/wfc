namespace DrSounds.WFC
{
    /// <summary>Registers document templates and starts the application's frame.</summary>
    public abstract class WFCApp : IWFCCommandTarget
    {
        private readonly List<WFCDocTemplate> docTemplates = new();

        /// <summary>Initializes the application and registers its templates.</summary>
        /// <returns><see langword="true"/> to start the frame; otherwise, <see langword="false"/>.</returns>
        public abstract bool InitInstance();

        /// <summary>Gets the registered document templates in registration order.</summary>
        public IReadOnlyList<WFCDocTemplate> DocTemplates => docTemplates.AsReadOnly();

        /// <summary>Gets or sets whether documents open in MDI child windows instead of tabs.</summary>
        /// <remarks>This is a shorthand for <see cref="DocumentMode"/>.</remarks>
        public bool UseMdi
        {
            get => DocumentMode == WFCDocumentMode.Mdi;
            set
            {
                if (value != UseMdi)
                    DocumentMode = value ? WFCDocumentMode.Mdi : WFCDocumentMode.Tabbed;
            }
        }

        /// <summary>
        /// Gets or sets how the frame shows documents. A frame that <see cref="CreateFrame"/> returns can have a mode of
        /// its own.
        /// </summary>
        public WFCDocumentMode DocumentMode { get; set; }

        /// <summary>
        /// Gets or sets the folder for the user's settings, such as the layout of toolbars. The default is a folder
        /// for the company and product of the application in the user's local application data.
        /// </summary>
        public string ProfileDirectory { get; set; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            ToFolderName(Application.CompanyName), ToFolderName(Application.ProductName));

        /// <summary>
        /// Gets or sets whether the frame saves the user's toolbars in <see cref="ProfileDirectory"/> when it closes
        /// and restores them when it opens.
        /// </summary>
        public bool SaveToolBars { get; set; } = true;

        /// <summary>Registers a document template.</summary>
        /// <param name="docTemplate">The template to register.</param>
        /// <exception cref="ArgumentNullException"><paramref name="docTemplate"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The same template is already registered.</exception>
        public void AddDocTemplate(WFCDocTemplate docTemplate)
        {
            ArgumentNullException.ThrowIfNull(docTemplate);
            if (docTemplates.Contains(docTemplate))
                throw new InvalidOperationException("The document template has already been registered.");
            docTemplates.Add(docTemplate);
        }

        /// <summary>Initializes the application and runs its frame on the WinForms message loop.</summary>
        /// <returns><see langword="false"/> if initialization fails; otherwise, <see langword="true"/> after the frame closes.</returns>
        public bool Run()
        {
            if (!InitInstance())
                return false;

            Application.Run(CreateFrame());
            return true;
        }

        /// <summary>
        /// Gets the commands that this application handles, like the message map of an MFC class. Fill it in the constructor or in
        /// <see cref="InitInstance"/>.
        /// </summary>
        protected WFCCommandMap CommandMap { get; } = new();

        /// <summary>Offers a command to the application, after the view, the document, and the frame.</summary>
        /// <param name="message">The command, or a question about it.</param>
        /// <returns>Whether the message was handled, which ends the route.</returns>
        public virtual bool OnCmdMsg(WFCCommandMessage message) => CommandMap.Dispatch(message);

        /// <summary>Creates the main frame. Override this to use a frame with its own toolbars.</summary>
        /// <returns>A new frame whose <see cref="WFCFrame.App"/> is this application.</returns>
        protected virtual WFCFrame CreateFrame() => new(DocumentMode) { App = this };

        private static string ToFolderName(string? name)
        {
            name ??= string.Empty;
            foreach (char character in Path.GetInvalidFileNameChars())
                name = name.Replace(character, '_');
            // Windows does not support folder names that end with a period or space.
            name = name.TrimEnd('.', ' ');
            return name.Length > 0 ? name : "WFC";
        }
    }
}
