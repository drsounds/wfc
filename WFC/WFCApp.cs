using System.ComponentModel;

namespace DrSounds.WFC
{
    /// <summary>Registers document templates and starts the application's frame.</summary>
    public abstract partial class WFCApp : IWFCCommandTarget
    {
        private readonly List<WFCDocTemplate> docTemplates = new();
        private WFCCommandLineInfo? startupCommand;
        private CancellationTokenSource? shellOpenStop;
        private bool shellOpen;
        private bool frameShown;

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

        /// <summary>
        /// Gets the main frame, like the MFC <c>m_pMainWnd</c> member, or null before it is created and after it is closed.
        /// </summary>
        /// <remarks><see cref="InitInstance"/> runs before the frame is created.</remarks>
        public WFCFrame? MainFrame { get; private set; }

        /// <summary>
        /// Gets or sets the printer, paper, and orientation that the user chose in Print Setup or in the Print dialog. The
        /// frame applies them when it prints and previews. The default is null, which means the settings of the print
        /// document.
        /// </summary>
        public PageSettings? PageSettings { get; set; }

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
            docTemplate.App = this;
        }

        /// <summary>Initializes the application and runs its frame on the WinForms message loop.</summary>
        /// <returns><see langword="false"/> if initialization fails; otherwise, <see langword="true"/> after the frame closes.</returns>
        public bool Run()
        {
            if (!InitInstance())
                return false;

            WFCFrame frame = CreateFrame();
            MainFrame = frame;
            if (startupCommand is { ShellCommand: WFCShellCommand.FilePrint or WFCShellCommand.FilePrintTo })
            {
                // The frame needs a window to create the view, but the user only asked to print.
                frame.Opacity = 0;
                frame.ShowInTaskbar = false;
            }
            try
            {
                Application.Run(frame);
            }
            finally
            {
                OnFrameClosed(frame);
            }
            return true;
        }

        /// <summary>Reads the arguments of the application, like <c>CWinApp::ParseCommandLine</c>.</summary>
        /// <param name="commandLine">Receives the arguments.</param>
        public void ParseCommandLine(WFCCommandLineInfo commandLine) =>
            ParseCommandLine(commandLine, Environment.GetCommandLineArgs()[1..]);

        /// <summary>Reads arguments, like <c>CWinApp::ParseCommandLine</c>.</summary>
        /// <param name="commandLine">Receives the arguments.</param>
        /// <param name="arguments">The arguments, without the name of the program.</param>
        public void ParseCommandLine(WFCCommandLineInfo commandLine, IReadOnlyList<string> arguments)
        {
            ArgumentNullException.ThrowIfNull(commandLine);
            ArgumentNullException.ThrowIfNull(arguments);
            for (int i = 0; i < arguments.Count; i++)
            {
                string argument = arguments[i];
                // On macOS and Linux, a slash also starts a path.
                bool isPath = !OperatingSystem.IsWindows() && (argument.LastIndexOf('/') > 0 || File.Exists(argument));
                bool isFlag = argument.StartsWith('-') || (argument.StartsWith('/') && !isPath);
                commandLine.ParseParam(isFlag ? argument[1..] : argument, isFlag, i == arguments.Count - 1);
            }
        }

        /// <summary>
        /// Opens or prints the file on the command line, or creates a document, like <c>CWinApp::ProcessShellCommand</c>.
        /// </summary>
        /// <param name="commandLine">The arguments from <see cref="ParseCommandLine(WFCCommandLineInfo)"/>.</param>
        /// <returns>
        /// Whether to continue. Return <see langword="false"/> from <see cref="InitInstance"/> if this does, because another
        /// instance has opened the file.
        /// </returns>
        /// <remarks>
        /// Call this at the end of <see cref="InitInstance"/>, as in MFC. The frame does not exist yet, so it carries out the
        /// command when it is shown. Unlike in MFC, the application keeps running if the file cannot be opened.
        /// </remarks>
        public bool ProcessShellCommand(WFCCommandLineInfo commandLine)
        {
            ArgumentNullException.ThrowIfNull(commandLine);
            if (!Enum.IsDefined(commandLine.ShellCommand))
                throw new InvalidEnumArgumentException(nameof(commandLine), (int)commandLine.ShellCommand, typeof(WFCShellCommand));
            if (commandLine.ShellCommand == WFCShellCommand.FileShellOpen && commandLine.FileName.Length > 0
                && !frameShown && WFCShellOpen.Send(Path.GetFullPath(commandLine.FileName)))
                return false;
            if (frameShown && MainFrame is { } frame)
                return ExecuteShellCommand(frame, commandLine);
            startupCommand = commandLine;
            return true;
        }

        /// <summary>
        /// Lets Windows Explorer open files in the running application instead of starting it again, like
        /// <c>CWinApp::EnableShellOpen</c>. Call this before <see cref="RegisterShellFileTypes"/>.
        /// </summary>
        /// <remarks>
        /// This needs <see cref="ProcessShellCommand"/>. It uses a named pipe instead of DDE. As in MFC, starting the
        /// application itself still starts another instance.
        /// </remarks>
        public void EnableShellOpen()
        {
            shellOpen = true;
            if (frameShown && MainFrame is { } frame)
                ListenForFiles(frame);
        }

        /// <summary>
        /// Registers the file types of all templates in Windows for the current user, like
        /// <c>CWinApp::RegisterShellFileTypes</c>. Call this after adding the templates.
        /// </summary>
        /// <param name="printCommands">
        /// Whether to also register the Print commands of Windows Explorer, like the <c>bCompat</c> parameter in MFC. Pass
        /// <see langword="true"/> if the views support printing and the application calls <see cref="ProcessShellCommand"/>.
        /// </param>
        /// <remarks>
        /// This uses <see cref="WFCDocTemplate.FileExtension"/>, <see cref="WFCDocTemplate.FileTypeName"/>,
        /// <see cref="WFCDocTemplate.Icon"/>, <see cref="WFCDocTemplate.ContentType"/>, and
        /// <see cref="WFCDocTemplate.FileTypeId"/>. To register only some templates, call
        /// <see cref="WFCDocTemplate.RegisterShellFileType"/>. If the extension already belongs to
        /// another application, that remains the default, and this one is listed under <b>Open with</b>. The icons are
        /// saved in <see cref="ProfileDirectory"/>.
        /// </remarks>
        public void RegisterShellFileTypes(bool printCommands = false) => RegisterShellFileTypes(DocTemplates, printCommands);

        internal void RegisterShellFileTypes(IEnumerable<WFCDocTemplate> templates, bool printCommands) =>
            WFCShellFileTypes.Register(templates, Path.Combine(ProfileDirectory, "Icons"), shellOpen, printCommands);

        /// <summary>Removes what <see cref="RegisterShellFileTypes"/> registered, like <c>CWinApp::UnregisterShellFileTypes</c>.</summary>
        public void UnregisterShellFileTypes() => WFCShellFileTypes.Unregister(DocTemplates);

        /// <summary>Called when a frame has been shown for the first time.</summary>
        internal void OnFrameShown(WFCFrame frame)
        {
            MainFrame ??= frame;
            if (MainFrame != frame || frameShown)
                return;
            frameShown = true;
            if (startupCommand is { } command)
            {
                startupCommand = null;
                ExecuteShellCommand(frame, command);
                if (command.ShellCommand is WFCShellCommand.FilePrint or WFCShellCommand.FilePrintTo)
                {
                    frame.Close();
                    return;
                }
            }
            if (shellOpen)
                ListenForFiles(frame);
        }

        internal void OnFrameClosed(WFCFrame frame)
        {
            DetachFrame(frame);
            if (MainFrame != frame)
                return;
            shellOpenStop?.Cancel();
            shellOpenStop = null;
            MainFrame = null;
            frameShown = false;
        }

        private static bool ExecuteShellCommand(WFCFrame frame, WFCCommandLineInfo commandLine)
        {
            switch (commandLine.ShellCommand)
            {
                case WFCShellCommand.FileNew:
                    return frame.ExecuteCommand(WFCCommand.FileNew);
                case WFCShellCommand.FileOpen:
                case WFCShellCommand.FileShellOpen:
                    return commandLine.FileName.Length > 0 && frame.OpenDocument(commandLine.FileName) is not null;
                case WFCShellCommand.FilePrint:
                case WFCShellCommand.FilePrintTo:
                    return commandLine.FileName.Length > 0 && frame.OpenDocument(commandLine.FileName) is not null
                        && frame.PrintDirect(commandLine.ShellCommand == WFCShellCommand.FilePrintTo ? commandLine.PrinterName : "");
                default:
                    return true;
            }
        }

        private void ListenForFiles(WFCFrame frame)
        {
            if (shellOpenStop is not null)
                return;
            shellOpenStop = new CancellationTokenSource();
            CancellationToken stop = shellOpenStop.Token;
            _ = Task.Run(() => WFCShellOpen.ListenAsync(path =>
            {
                try
                {
                    frame.BeginInvoke(() => frame.OpenFromShell(path));
                    return true;
                }
                catch (InvalidOperationException)
                {
                    // The frame has just been closed.
                    return false;
                }
            }, stop), CancellationToken.None);
        }

        /// <summary>
        /// Gets the commands that this application handles, like the message map of an MFC class. Fill it in the constructor or in
        /// <see cref="InitInstance"/>.
        /// </summary>
        protected WFCCommandMap CommandMap { get; } = new();

        /// <summary>
        /// Offers a command to the application, after the view, the document, and the frame, and then to its aspects in the
        /// order they were registered.
        /// </summary>
        /// <param name="message">The command, or a question about it.</param>
        /// <returns>Whether the message was handled, which ends the route.</returns>
        public virtual bool OnCmdMsg(WFCCommandMessage message) =>
            CommandMap.Dispatch(message) || AllAspects.ToArray().Any(aspect => aspect.OnCmdMsg(message));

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
