namespace DrSounds.WFC.Example
{
    /// <summary>A frame with an edit toolbar.</summary>
    public class ExampleFrame : WFCFrame
    {
        private const int IdUndo = 1;
        private const int IdRedo = 2;
        private const int IdCut = 3;
        private const int IdCopy = 4;
        private const int IdPaste = 5;
        private const int IdWordWrap = 6;

        public ExampleFrame(bool useMdi) : base(useMdi)
        {
            WFCToolBar toolBar = new() { Title = "Edit" };
            toolBar.ToolBarCtrl.AddButtons(
                new WFCToolBarButton { CommandId = IdUndo, Text = "Undo" },
                new WFCToolBarButton { CommandId = IdRedo, Text = "Redo" },
                WFCToolBarButton.Separator(),
                new WFCToolBarButton { CommandId = IdCut, Text = "Cut" },
                new WFCToolBarButton { CommandId = IdCopy, Text = "Copy" },
                new WFCToolBarButton { CommandId = IdPaste, Text = "Paste" },
                WFCToolBarButton.Separator(),
                new WFCToolBarButton { CommandId = IdWordWrap, Text = "Word Wrap", Style = WFCToolBarButtonStyle.Check });
            toolBar.Command += ToolBar_Command;
            toolBar.UpdateCommandUI += ToolBar_UpdateCommandUI;
            DockControlBar(toolBar);
        }

        private void ToolBar_Command(object? sender, WFCToolBarCommandEventArgs e)
        {
            if (GetActiveView() is not ExampleView view)
                return;

            switch (e.CommandId)
            {
                case IdUndo: view.Undo(); break;
                case IdRedo: view.Redo(); break;
                case IdCut: view.Cut(); break;
                case IdCopy: view.Copy(); break;
                case IdPaste: view.Paste(); break;
                case IdWordWrap: view.WordWrap = !view.WordWrap; break;
            }
        }

        private void ToolBar_UpdateCommandUI(object? sender, WFCToolBarUpdateEventArgs e)
        {
            ExampleView? view = GetActiveView() as ExampleView;
            e.Enable(e.CommandId switch
            {
                IdUndo => view?.CanUndo == true,
                IdRedo => view?.CanRedo == true,
                IdCut => view?.CanCut == true,
                IdCopy => view?.CanCopy == true,
                IdPaste => view?.CanPaste == true,
                _ => view is not null
            });
            if (e.CommandId == IdWordWrap)
                e.SetCheck(view?.WordWrap == true ? CheckState.Checked : CheckState.Unchecked);
        }
    }
}
