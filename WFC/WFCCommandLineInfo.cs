namespace DrSounds.WFC
{
    /// <summary>Specifies what an application does when it starts, like <c>CCommandLineInfo::m_nShellCommand</c>.</summary>
    public enum WFCShellCommand
    {
        /// <summary>Create a document. This is the default without arguments.</summary>
        FileNew,
        /// <summary>Open <see cref="WFCCommandLineInfo.FileName"/>.</summary>
        FileOpen,
        /// <summary>Print the file on the default printer, and exit (<c>/p file</c>).</summary>
        FilePrint,
        /// <summary>Print the file on a certain printer, and exit (<c>/pt file printer driver port</c>).</summary>
        FilePrintTo,
        /// <summary>
        /// Open the file in an instance of the application that is already running, or else in this one
        /// (<c>/dde file</c>). Windows uses this after <see cref="WFCApp.EnableShellOpen"/>.
        /// </summary>
        FileShellOpen,
        /// <summary>Start without a document.</summary>
        FileNothing
    }

    /// <summary>The arguments of the application, like the MFC <c>CCommandLineInfo</c> class.</summary>
    /// <remarks>
    /// Pass this to <see cref="WFCApp.ParseCommandLine(WFCCommandLineInfo)"/> and
    /// <see cref="WFCApp.ProcessShellCommand"/>. Derive from it and override <see cref="ParseParam"/> to support
    /// arguments of your own.
    /// </remarks>
    public class WFCCommandLineInfo
    {
        /// <summary>Gets or sets what the application does when it starts.</summary>
        public WFCShellCommand ShellCommand { get; set; } = WFCShellCommand.FileNew;

        /// <summary>Gets or sets the file to open or print, or an empty string.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the printer for <see cref="WFCShellCommand.FilePrintTo"/>, or an empty string.</summary>
        public string PrinterName { get; set; } = string.Empty;

        /// <summary>Gets or sets the driver of the printer. Windows Forms only needs the name of the printer.</summary>
        public string DriverName { get; set; } = string.Empty;

        /// <summary>Gets or sets the port of the printer. Windows Forms only needs the name of the printer.</summary>
        public string PortName { get; set; } = string.Empty;

        /// <summary>
        /// Called for each argument. The base implementation understands <c>/p</c>, <c>/pt</c>, <c>/dde</c>, and the name of
        /// a file, and ignores other flags.
        /// </summary>
        /// <param name="param">The argument, without the slash or hyphen of a flag.</param>
        /// <param name="isFlag">Whether the argument starts with a slash or hyphen.</param>
        /// <param name="isLast">Whether this is the last argument.</param>
        public virtual void ParseParam(string param, bool isFlag, bool isLast)
        {
            ArgumentNullException.ThrowIfNull(param);
            if (isFlag)
            {
                ShellCommand = param.ToLowerInvariant() switch
                {
                    "p" => WFCShellCommand.FilePrint,
                    "pt" => WFCShellCommand.FilePrintTo,
                    "dde" => WFCShellCommand.FileShellOpen,
                    _ => ShellCommand
                };
            }
            else if (FileName.Length == 0)
            {
                FileName = param;
            }
            else if (ShellCommand == WFCShellCommand.FilePrintTo)
            {
                if (PrinterName.Length == 0)
                    PrinterName = param;
                else if (DriverName.Length == 0)
                    DriverName = param;
                else if (PortName.Length == 0)
                    PortName = param;
            }

            if (isLast && ShellCommand == WFCShellCommand.FileNew && FileName.Length > 0)
                ShellCommand = WFCShellCommand.FileOpen;
        }
    }
}
