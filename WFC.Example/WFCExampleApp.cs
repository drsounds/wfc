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
            UseMdi = true;
            WFCMultiDocTemplate<ExampleDocument, ExampleView> exampleDocTemplate = new WFCMultiDocTemplate<ExampleDocument, ExampleView>
            {
                Icon = SystemIcons.Application,
                Title = "Example Document",
                Description = "An example document type"
            };
            AddDocTemplate(exampleDocTemplate);
            return true;
        }

        protected override WFCFrame CreateFrame() => new ExampleFrame(UseMdi) { App = this };
    }
}
