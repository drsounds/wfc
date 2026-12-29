namespace WFC
{
    public abstract class WFCApp
    {
        private readonly List<WFCDocTemplate> docTemplates = new();

        public abstract bool InitInstance();

        public IReadOnlyList<WFCDocTemplate> DocTemplates => docTemplates.AsReadOnly();

        public void AddDocTemplate(WFCDocTemplate docTemplate)
        {
            ArgumentNullException.ThrowIfNull(docTemplate);
            if (docTemplates.Contains(docTemplate))
                throw new InvalidOperationException("The document template has already been registered.");
            docTemplates.Add(docTemplate);
        }

        public bool Run()
        {
            if (!InitInstance())
                return false;

            Application.Run(new WFCFrame { App = this });
            return true;
        }
    }
}
