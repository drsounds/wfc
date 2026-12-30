namespace DrSounds.WFC
{
    /// <summary>Represents document state shared by one or more views.</summary>
    public abstract class WFCDocument : IWFCCommandTarget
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

        /// <summary>
        /// Gets the commands that this document handles, like the message map of an MFC class. Fill it in the constructor.
        /// </summary>
        protected WFCCommandMap CommandMap { get; } = new();

        /// <summary>Offers a command to this document, after the active view, like the MFC <c>CDocument::OnCmdMsg</c> method.</summary>
        /// <param name="message">The command, or a question about it.</param>
        /// <returns>Whether the message was handled, which ends the route.</returns>
        public virtual bool OnCmdMsg(WFCCommandMessage message) => CommandMap.Dispatch(message);

        /// <summary>Loads or stores document data using the archive's current mode.</summary>
        /// <param name="archive">The archive from which to read or to which to write.</param>
        /// <remarks>Read and write values in the same order and assign loaded values to the document.</remarks>
        public abstract void Serialize(WFCArchive archive);
    }
}
