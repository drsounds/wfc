namespace DrSounds.WFC.Example
{
    /// <summary>
    /// A pane with a text box for notes that are not part of a document. While it has the focus, Cut, Copy, and Paste
    /// act on its text box instead of the view.
    /// </summary>
    public class NotesPane : WFCDockablePane
    {
        public NotesPane()
        {
            Name = "Notes";
            Text = "Notes";
            Width = 220;
            Controls.Add(new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                BorderStyle = BorderStyle.None,
                ScrollBars = ScrollBars.Vertical
            });
        }
    }
}
