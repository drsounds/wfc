# WFC

WFC is a lightweight, modernized clone of *MFC* for Windows Forms, primarly focused on it's Document/View features.

An application registers document/view templates from `WFCApp.InitInstance()` and starts the framework with `Run()`. A document implements `Serialize(WFCArchive)` and uses `archive.IsLoading` to distinguish reads from writes; views receive their document through `Document` and can notify sibling views with `UpdateAllViews()`. Call `SetModified()` when a document changes so the frame can show its unsaved state.
