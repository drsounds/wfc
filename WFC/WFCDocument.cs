namespace DrSounds.WFC
{
    /// <summary>Represents document state shared by one or more views.</summary>
    public abstract class WFCDocument
    {
        /// <summary>Notifies attached views of a change, except for the sender.</summary>
        /// <param name="sender">The view to exclude, or null to notify every view.</param>
        /// <param name="hint">Optional application-defined information about the change.</param>
        public void UpdateAllViews(WFCView? sender = null, object? hint = null)
        {
            foreach (WFCView view in Views.ToArray())
                if (!ReferenceEquals(view, sender))
                    view.OnUpdate(this, hint);
        }

        /// <summary>Gets or sets an optional document thumbnail.</summary>
        public Image? Thumbnail { get; set; }
        /// <summary>Gets the views attached to this document.</summary>
        public List<WFCView> Views { get; } = new List<WFCView>();
        /// <summary>Gets or sets the document title displayed by the frame.</summary>
        public required String Title { get; set; }
        /// <summary>Gets the document's saved file path, or null for a new document.</summary>
        public string? FilePath { get; internal set; }
        /// <summary>Gets whether the document has unsaved changes.</summary>
        public bool IsModified { get; private set; }
        /// <summary>Occurs when the modified state changes.</summary>
        public event EventHandler? ModifiedChanged;

        /// <summary>Changes the modified state and notifies listeners when it changes.</summary>
        /// <param name="modified">Whether the document has unsaved changes.</param>
        public void SetModified(bool modified = true)
        {
            if (IsModified == modified)
                return;

            IsModified = modified;
            ModifiedChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Loads or stores document data using the archive's current mode.</summary>
        /// <param name="archive">The archive from which to read or to which to write.</param>
        /// <remarks>Read and write values in the same order and assign loaded values to the document.</remarks>
        public abstract void Serialize(WFCArchive archive);
    }
}
