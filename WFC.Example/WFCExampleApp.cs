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
                Description = "An example document type",
                // The toolbox shows these after the pointer while a document of this type is active.
                Tools = { DrawingTools.InsertDate, DrawingTools.DeleteWord }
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

            AddDocTemplate(new WFCMultiDocTemplate<DrawingDocument, DrawingView>
            {
                Icon = SystemIcons.Application,
                Title = "Drawing",
                Description = "Shapes that are drawn with the tools of the toolbox",
                FileExtension = ".drawing",
                // What Windows registers for the type with RegisterShellFileType.
                FileTypeName = "WFC Example Drawing",
                ContentType = "application/x-wfc-example-drawing",
                Tools =
                {
                    DrawingTools.Pencil,
                    DrawingTools.Eraser,
                    WFCTool.Separator,
                    DrawingTools.Line,
                    DrawingTools.Rectangle,
                    DrawingTools.Ellipse
                }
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
