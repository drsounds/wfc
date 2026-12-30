using DrSounds.WFC;

namespace WfcApp1
{
    public class App : WFCApp
    {
        public override bool InitInstance()
        {
            AddDocTemplate(new WFCMultiDocTemplate<MainDocument, MainView>
            {
                Icon = SystemIcons.Application,
                Title = "Document",
                Description = "A document of WfcApp1",
                FileExtension = ".doc1"
            });

            // Windows Explorer opens the files of this application with it. Remove this if you register them in an installer.
            // EnableShellOpen();
            // RegisterShellFileTypes(true);

            // Opens the file on the command line, or creates a document.
            WFCCommandLineInfo commandLine = new();
            ParseCommandLine(commandLine);
            return ProcessShellCommand(commandLine);
        }

        protected override WFCFrame CreateFrame() => new MainFrame { App = this };
    }
}
