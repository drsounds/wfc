namespace DrSounds.WFC
{
    /// <summary>Specifies how a <see cref="WFCFrame"/> shows documents.</summary>
    public enum WFCDocumentMode
    {
        /// <summary>Each document has a tab.</summary>
        Tabbed,
        /// <summary>Each document has a child window, like the MFC <c>CMDIFrameWnd</c> class.</summary>
        Mdi,
        /// <summary>
        /// One document fills the frame, like the MFC <c>CFrameWnd</c> class with a <c>CSingleDocTemplate</c>. Creating or
        /// opening a document replaces it, after asking to save changes. The frame starts with a new document if the
        /// application has one document type.
        /// </summary>
        Sdi
    }
}
