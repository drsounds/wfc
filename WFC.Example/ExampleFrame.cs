namespace DrSounds.WFC.Example
{
    /// <summary>A frame with edit and view toolbars, which the user can move and customize.</summary>
    public class ExampleFrame : WFCFrame
    {
        private const int IdWordWrap = 1;

        public ExampleFrame(bool useMdi) : base(useMdi)
        {
            // The frame implements the standard commands.
            WFCToolBar editBar = new() { Name = "Edit", Title = "Edit" };
            editBar.ToolBarCtrl.AddButtons(
                new WFCToolBarButton { CommandId = WFCCommandId.EditUndo, Text = "Undo" },
                new WFCToolBarButton { CommandId = WFCCommandId.EditRedo, Text = "Redo" },
                WFCToolBarButton.Separator(),
                new WFCToolBarButton { CommandId = WFCCommandId.EditCut, Text = "Cut" },
                new WFCToolBarButton { CommandId = WFCCommandId.EditCopy, Text = "Copy" },
                new WFCToolBarButton { CommandId = WFCCommandId.EditPaste, Text = "Paste" });
            DockControlBarAfter(editBar, StandardToolBar);

            WFCToolBar viewBar = new() { Name = "View", Title = "View" };
            viewBar.ToolBarCtrl.AddButtons(
                new WFCToolBarButton { CommandId = IdWordWrap, Text = "Word Wrap", Style = WFCToolBarButtonStyle.Check });
            viewBar.Command += ViewBar_Command;
            viewBar.UpdateCommandUI += ViewBar_UpdateCommandUI;
            DockControlBarAfter(viewBar, editBar);
        }

        private void ViewBar_Command(object? sender, WFCToolBarCommandEventArgs e)
        {
            if (e.CommandId == IdWordWrap && GetActiveView() is ExampleView view)
                view.WordWrap = !view.WordWrap;
        }

        private void ViewBar_UpdateCommandUI(object? sender, WFCToolBarUpdateEventArgs e)
        {
            if (e.CommandId != IdWordWrap)
                return;
            ExampleView? view = GetActiveView() as ExampleView;
            e.Enable(view is not null);
            e.SetCheck(view?.WordWrap == true ? CheckState.Checked : CheckState.Unchecked);
        }
    }
}
