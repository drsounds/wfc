namespace DrSounds.WFC.Example
{
    /// <summary>
    /// A pane that lists the commands that were executed, like the Output window of an MFC application from the
    /// wizard. The frame docks it at the bottom.
    /// </summary>
    public class OutputPane : WFCDockablePane
    {
        private readonly ListBox list = new()
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            IntegralHeight = false
        };

        public OutputPane()
        {
            Name = "Output";
            Text = "Output";
            Height = 140;
            Controls.Add(list);
        }

        /// <summary>Adds a line and shows it.</summary>
        public void Write(string line)
        {
            list.Items.Add(line);
            list.TopIndex = Math.Max(0, list.Items.Count - 1);
        }
    }
}
