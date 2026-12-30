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
            return true;
        }

        protected override WFCFrame CreateFrame() => new MainFrame { App = this };
    }
}
