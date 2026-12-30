namespace DrSounds.WFC.Example
{
    /// <summary>A frame with edit and view toolbars, which the user can move and customize.</summary>
    public class ExampleFrame : WFCFrame
    {
        public ExampleFrame(bool useMdi) : base(useMdi)
        {
            // The frame implements the standard commands.
            WFCToolBar editBar = new() { Name = "Edit", Title = "Edit" };
            editBar.ToolBarCtrl.AddButtons(
                new WFCToolBarButton { Command = WFCCommand.EditUndo, Text = "Undo" },
                new WFCToolBarButton { Command = WFCCommand.EditRedo, Text = "Redo" },
                WFCToolBarButton.Separator(),
                new WFCToolBarButton { Command = WFCCommand.EditCut, Text = "Cut" },
                new WFCToolBarButton { Command = WFCCommand.EditCopy, Text = "Copy" },
                new WFCToolBarButton { Command = WFCCommand.EditPaste, Text = "Paste" });
            DockControlBarAfter(editBar, StandardToolBar);

            WFCToolBar viewBar = new() { Name = "View", Title = "View" };
            viewBar.ToolBarCtrl.AddButtons(
                new WFCToolBarButton { Command = ExampleCommand.WordWrap, Text = "Word Wrap", Style = WFCToolBarButtonStyle.Check });
            DockControlBarAfter(viewBar, editBar);

            // ExampleView handles these commands and updates the menu items and the button.
            ToolStripMenuItem viewMenu = (ToolStripMenuItem)MainMenuStrip!.Items["viewToolStripMenuItem"]!;
            viewMenu.DropDownItems.Add(new ToolStripSeparator());
            AddMenuCommand(viewMenu, ExampleCommand.WordWrap, "Word Wrap", Keys.Control | Keys.W);
            AddMenuCommand(viewMenu, ExampleCommand.ZoomNormal, "Normal Text");
            AddMenuCommand(viewMenu, ExampleCommand.ZoomLarge, "Large Text");
        }
    }
}
