namespace WFC
{
    public abstract class WFCDocTemplate
    {
        private string fileExtension = ".wfc";

        public required Icon Icon { get; set; }
        public required string Title { get; set; }
        public required string Description { get; set; }
        public string FileExtension
        {
            get => fileExtension;
            set
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(value);
                string extension = value.StartsWith('.') ? value : $".{value}";
                if (extension.Length < 2 || extension.Skip(1).Any(character => !char.IsLetterOrDigit(character)))
                    throw new ArgumentException("The file extension must contain only letters and digits.", nameof(value));
                fileExtension = extension;
            }
        }

        public virtual bool SupportsMultipleDocuments => true;

        public abstract WFCDocument CreateDocument();
        public abstract WFCView CreateView(WFCDocument document);
        public abstract WFCDocument OpenDocument(string filePath);
        public abstract void SaveDocument(WFCDocument document, string filePath);

        public string FileFilter => $"{Title.Replace('|', ',')} (*{FileExtension})|*{FileExtension}";
    }

    public class WFCDocTemplate<D, V> : WFCDocTemplate
        where D : WFCDocument
        where V : WFCView
    {
        public Func<D>? DocumentFactory { get; set; }
        public Func<V>? ViewFactory { get; set; }

        public override WFCDocument CreateDocument()
        {
            D document = DocumentFactory?.Invoke()
                ?? Activator.CreateInstance(typeof(D)) as D
                ?? throw new InvalidOperationException($"Could not create a document of type {typeof(D).FullName}.");
            document.Title = Title;
            return document;
        }

        public override WFCView CreateView(WFCDocument document)
        {
            if (document is not D typedDocument)
                throw new ArgumentException($"The document must be of type {typeof(D).FullName}.", nameof(document));

            V view = ViewFactory?.Invoke()
                ?? Activator.CreateInstance(typeof(V)) as V
                ?? throw new InvalidOperationException($"Could not create a view of type {typeof(V).FullName}.");
            view.Document = typedDocument;
            return view;
        }

        public override WFCDocument OpenDocument(string filePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            D document = (D)CreateDocument();
            using FileStream stream = File.OpenRead(filePath);
            using (WFCArchive archive = new(stream, WFCArchiveMode.Loading))
                document.Serialize(archive);

            document.FilePath = Path.GetFullPath(filePath);
            document.Title = Path.GetFileNameWithoutExtension(filePath);
            document.SetModified(false);
            return document;
        }

        public override void SaveDocument(WFCDocument document, string filePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            if (document is not D typedDocument)
                throw new ArgumentException($"The document must be of type {typeof(D).FullName}.", nameof(document));

            string fullPath = Path.GetFullPath(filePath);
            using FileStream stream = File.Create(fullPath);
            using (WFCArchive archive = new(stream, WFCArchiveMode.Storing))
                typedDocument.Serialize(archive);

            typedDocument.FilePath = fullPath;
            typedDocument.Title = Path.GetFileNameWithoutExtension(fullPath);
            typedDocument.SetModified(false);
        }
    }
}
