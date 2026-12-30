namespace DrSounds.WFC
{
    /// <summary>Registers document templates and starts the application's frame.</summary>
    public abstract class WFCApp
    {
        private readonly List<WFCDocTemplate> docTemplates = new();

        /// <summary>Initializes the application and registers its templates.</summary>
        /// <returns><see langword="true"/> to start the frame; otherwise, <see langword="false"/>.</returns>
        public abstract bool InitInstance();

        /// <summary>Gets the registered document templates in registration order.</summary>
        public IReadOnlyList<WFCDocTemplate> DocTemplates => docTemplates.AsReadOnly();

        /// <summary>Gets or sets whether documents open in MDI child windows instead of tabs.</summary>
        public bool UseMdi { get; set; }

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

        /// <summary>Creates the main frame. Override this to use a frame with its own toolbars.</summary>
        /// <returns>A new frame whose <see cref="WFCFrame.App"/> is this application.</returns>
        protected virtual WFCFrame CreateFrame() => new(UseMdi) { App = this };
    }
}
