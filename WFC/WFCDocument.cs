namespace WFC
{
    public abstract class WFCDocument
    {
        public void UpdateAllViews(WFCView? sender = null, object? hint = null)
        {
            foreach (WFCView view in Views.ToArray())
                if (!ReferenceEquals(view, sender))
                    view.OnUpdate(this, hint);
        }

        public Image? Thumbnail { get; set; }
        public List<WFCView> Views { get; } = new List<WFCView>();
        public required String Title { get; set; }
        public string? FilePath { get; internal set; }
        public bool IsModified { get; private set; }
        public event EventHandler? ModifiedChanged;

        public void SetModified(bool modified = true)
        {
            if (IsModified == modified)
                return;

            IsModified = modified;
            ModifiedChanged?.Invoke(this, EventArgs.Empty);
        }

        public abstract void Serialize(WFCArchive archive);
    }
}
