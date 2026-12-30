using System;
using System.Collections.Generic;
using System.Text;
using DrSounds.WFC;

namespace DrSounds.WFC.Example
{
    public class WFCExampleApp : WFCApp
    {
        public override bool InitInstance()
        {
            WFCMultiDocTemplate<ExampleDocument, ExampleView> exampleDocTemplate = new WFCMultiDocTemplate<ExampleDocument, ExampleView>
            {
                Icon = SystemIcons.Application,
                Title = "Example Document",
                Description = "An example document type"
            };
            AddDocTemplate(exampleDocTemplate);
            AddDocTemplate(new WFCMultiDocTemplate<ContactDocument, ContactView>
            {
                Icon = SystemIcons.Application,
                Title = "Contact",
                Description = "A document that is edited in a form view",
                FileExtension = ".contact"
            });
            AddDocTemplate(new WFCMultiDocTemplate<AnimationDocument, AnimationView>
            {
                Icon = SystemIcons.Application,
                Title = "Animation",
                Description = "A rectangle that is animated with keyframes",
                FileExtension = ".animation"
            });

            // Loads the plugins in the Plugins folder. The user manages them in Tools > Preferences.
            Plugins.LoadPlugins();

            // Opens the file on the command line, or creates a document.
            EnableShellOpen();
            WFCCommandLineInfo commandLine = new();
            ParseCommandLine(commandLine);
            return ProcessShellCommand(commandLine);
        }

        protected override WFCFrame CreateFrame() => new ExampleFrame { App = this };
    }
}
