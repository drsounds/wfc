namespace DrSounds.WFC
{
    /// <summary>Standard command identifiers that <see cref="WFCFrame"/> implements, with the values of MFC's <c>afxres.h</c>.</summary>
    public static class WFCCommandId
    {
        /// <summary>Creates a document (<c>ID_FILE_NEW</c>).</summary>
        public const int FileNew = 0xE100;
        /// <summary>Opens a document (<c>ID_FILE_OPEN</c>).</summary>
        public const int FileOpen = 0xE101;
        /// <summary>Closes the active document (<c>ID_FILE_CLOSE</c>).</summary>
        public const int FileClose = 0xE102;
        /// <summary>Saves the active document (<c>ID_FILE_SAVE</c>).</summary>
        public const int FileSave = 0xE103;
        /// <summary>Saves the active document under another name (<c>ID_FILE_SAVE_AS</c>).</summary>
        public const int FileSaveAs = 0xE104;
        /// <summary>Prints the active view (<c>ID_FILE_PRINT</c>).</summary>
        public const int FilePrint = 0xE107;
        /// <summary>Previews printing the active view (<c>ID_FILE_PRINT_PREVIEW</c>).</summary>
        public const int FilePrintPreview = 0xE109;
        /// <summary>Copies the selection (<c>ID_EDIT_COPY</c>).</summary>
        public const int EditCopy = 0xE122;
        /// <summary>Cuts the selection (<c>ID_EDIT_CUT</c>).</summary>
        public const int EditCut = 0xE123;
        /// <summary>Pastes the clipboard (<c>ID_EDIT_PASTE</c>).</summary>
        public const int EditPaste = 0xE125;
        /// <summary>Undoes the last change (<c>ID_EDIT_UNDO</c>).</summary>
        public const int EditUndo = 0xE12B;
        /// <summary>Redoes the last undone change (<c>ID_EDIT_REDO</c>).</summary>
        public const int EditRedo = 0xE12C;
    }
}
