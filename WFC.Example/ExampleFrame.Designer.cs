namespace DrSounds.WFC.Example
{
    partial class ExampleFrame
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ExampleFrame));
            commandProvider1 = new WFCCommandProvider(components);
            menuStrip1 = new MenuStrip();
            fileToolStripMenuItem = new ToolStripMenuItem();
            newToolStripMenuItem = new ToolStripMenuItem();
            openToolStripMenuItem = new ToolStripMenuItem();
            closeToolStripMenuItem = new ToolStripMenuItem();
            saveToolStripMenuItem = new ToolStripMenuItem();
            saveAsToolStripMenuItem = new ToolStripMenuItem();
            toolStripSeparator1 = new ToolStripSeparator();
            printToolStripMenuItem = new ToolStripMenuItem();
            printPreviewToolStripMenuItem = new ToolStripMenuItem();
            printSetupToolStripMenuItem = new ToolStripMenuItem();
            toolStripSeparator2 = new ToolStripSeparator();
            exitToolStripMenuItem = new ToolStripMenuItem();
            editToolStripMenuItem = new ToolStripMenuItem();
            undoToolStripMenuItem = new ToolStripMenuItem();
            redoToolStripMenuItem = new ToolStripMenuItem();
            toolStripSeparator3 = new ToolStripSeparator();
            cutToolStripMenuItem = new ToolStripMenuItem();
            copyToolStripMenuItem = new ToolStripMenuItem();
            pasteToolStripMenuItem = new ToolStripMenuItem();
            viewToolStripMenuItem = new ToolStripMenuItem();
            toolBarsToolStripMenuItem = new ToolStripMenuItem();
            statusBarToolStripMenuItem = new ToolStripMenuItem();
            toolStripSeparator4 = new ToolStripSeparator();
            wordWrapToolStripMenuItem = new ToolStripMenuItem();
            zoomNormalToolStripMenuItem = new ToolStripMenuItem();
            zoomLargeToolStripMenuItem = new ToolStripMenuItem();
            windowToolStripMenuItem = new ToolStripMenuItem();
            newWindowToolStripMenuItem = new ToolStripMenuItem();
            cascadeToolStripMenuItem = new ToolStripMenuItem();
            tileHorizontallyToolStripMenuItem = new ToolStripMenuItem();
            tileVerticallyToolStripMenuItem = new ToolStripMenuItem();
            arrangeIconsToolStripMenuItem = new ToolStripMenuItem();
            helpToolStripMenuItem = new ToolStripMenuItem();
            aboutToolStripMenuItem = new ToolStripMenuItem();
            standardToolBar = new WFCToolBarCtrl();
            newToolStripButton = new ToolStripButton();
            openToolStripButton = new ToolStripButton();
            saveToolStripButton = new ToolStripButton();
            toolStripSeparator5 = new ToolStripSeparator();
            printToolStripButton = new ToolStripButton();
            editToolBar = new WFCToolBarCtrl();
            undoToolStripButton = new ToolStripButton();
            redoToolStripButton = new ToolStripButton();
            toolStripSeparator6 = new ToolStripSeparator();
            cutToolStripButton = new ToolStripButton();
            copyToolStripButton = new ToolStripButton();
            pasteToolStripButton = new ToolStripButton();
            viewToolBar = new WFCToolBarCtrl();
            wordWrapToolStripButton = new ToolStripButton();
            statusBar1 = new WFCStatusBar();
            messagePane = new WFCStatusBarPane();
            capsPane = new WFCStatusBarPane();
            numPane = new WFCStatusBarPane();
            scrollPane = new WFCStatusBarPane();
            ((System.ComponentModel.ISupportInitialize)commandProvider1).BeginInit();
            menuStrip1.SuspendLayout();
            standardToolBar.SuspendLayout();
            editToolBar.SuspendLayout();
            statusBar1.SuspendLayout();
            viewToolBar.SuspendLayout();
            SuspendLayout();
            // 
            // commandProvider1
            // 
            commandProvider1.ContainerControl = this;
            // 
            // menuStrip1
            // 
            menuStrip1.Items.AddRange(new ToolStripItem[] { fileToolStripMenuItem, editToolStripMenuItem, viewToolStripMenuItem, windowToolStripMenuItem, helpToolStripMenuItem });
            menuStrip1.Location = new Point(0, 0);
            menuStrip1.MdiWindowListItem = windowToolStripMenuItem;
            menuStrip1.Name = "menuStrip1";
            menuStrip1.Size = new Size(800, 24);
            menuStrip1.TabIndex = 0;
            menuStrip1.Text = "menuStrip1";
            // 
            // fileToolStripMenuItem
            // 
            fileToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { newToolStripMenuItem, openToolStripMenuItem, closeToolStripMenuItem, saveToolStripMenuItem, saveAsToolStripMenuItem, toolStripSeparator1, printToolStripMenuItem, printPreviewToolStripMenuItem, printSetupToolStripMenuItem, toolStripSeparator2, exitToolStripMenuItem });
            fileToolStripMenuItem.Name = "fileToolStripMenuItem";
            fileToolStripMenuItem.Size = new Size(44, 20);
            fileToolStripMenuItem.Text = "&File";
            // 
            // newToolStripMenuItem
            // 
            commandProvider1.SetCommandId(newToolStripMenuItem, WFCCommand.FileNew);
            newToolStripMenuItem.Name = "newToolStripMenuItem";
            newToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.N;
            newToolStripMenuItem.Size = new Size(180, 22);
            newToolStripMenuItem.Text = "&New";
            // 
            // openToolStripMenuItem
            // 
            commandProvider1.SetCommandId(openToolStripMenuItem, WFCCommand.FileOpen);
            openToolStripMenuItem.Name = "openToolStripMenuItem";
            openToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.O;
            openToolStripMenuItem.Size = new Size(180, 22);
            openToolStripMenuItem.Text = "&Open...";
            // 
            // closeToolStripMenuItem
            // 
            commandProvider1.SetCommandId(closeToolStripMenuItem, WFCCommand.FileClose);
            closeToolStripMenuItem.Name = "closeToolStripMenuItem";
            closeToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.F4;
            closeToolStripMenuItem.Size = new Size(180, 22);
            closeToolStripMenuItem.Text = "&Close";
            // 
            // saveToolStripMenuItem
            // 
            commandProvider1.SetCommandId(saveToolStripMenuItem, WFCCommand.FileSave);
            saveToolStripMenuItem.Name = "saveToolStripMenuItem";
            saveToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.S;
            saveToolStripMenuItem.Size = new Size(180, 22);
            saveToolStripMenuItem.Text = "&Save";
            // 
            // saveAsToolStripMenuItem
            // 
            commandProvider1.SetCommandId(saveAsToolStripMenuItem, WFCCommand.FileSaveAs);
            saveAsToolStripMenuItem.Name = "saveAsToolStripMenuItem";
            saveAsToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.Shift | Keys.S;
            saveAsToolStripMenuItem.Size = new Size(180, 22);
            saveAsToolStripMenuItem.Text = "Save &As...";
            // 
            // toolStripSeparator1
            // 
            toolStripSeparator1.Name = "toolStripSeparator1";
            toolStripSeparator1.Size = new Size(177, 6);
            // 
            // printToolStripMenuItem
            // 
            commandProvider1.SetCommandId(printToolStripMenuItem, WFCCommand.FilePrint);
            printToolStripMenuItem.Name = "printToolStripMenuItem";
            printToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.P;
            printToolStripMenuItem.Size = new Size(180, 22);
            printToolStripMenuItem.Text = "&Print...";
            // 
            // printPreviewToolStripMenuItem
            // 
            commandProvider1.SetCommandId(printPreviewToolStripMenuItem, WFCCommand.FilePrintPreview);
            printPreviewToolStripMenuItem.Name = "printPreviewToolStripMenuItem";
            printPreviewToolStripMenuItem.Size = new Size(180, 22);
            printPreviewToolStripMenuItem.Text = "Print Pre&view";
            // 
            // printSetupToolStripMenuItem
            // 
            commandProvider1.SetCommandId(printSetupToolStripMenuItem, WFCCommand.FilePrintSetup);
            printSetupToolStripMenuItem.Name = "printSetupToolStripMenuItem";
            printSetupToolStripMenuItem.Size = new Size(180, 22);
            printSetupToolStripMenuItem.Text = "P&rint Setup...";
            // 
            // toolStripSeparator2
            // 
            toolStripSeparator2.Name = "toolStripSeparator2";
            toolStripSeparator2.Size = new Size(177, 6);
            // 
            // exitToolStripMenuItem
            // 
            commandProvider1.SetCommandId(exitToolStripMenuItem, WFCCommand.AppExit);
            exitToolStripMenuItem.Name = "exitToolStripMenuItem";
            exitToolStripMenuItem.ShortcutKeys = Keys.Alt | Keys.F4;
            exitToolStripMenuItem.Size = new Size(180, 22);
            exitToolStripMenuItem.Text = "E&xit";
            // 
            // editToolStripMenuItem
            // 
            editToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { undoToolStripMenuItem, redoToolStripMenuItem, toolStripSeparator3, cutToolStripMenuItem, copyToolStripMenuItem, pasteToolStripMenuItem });
            editToolStripMenuItem.Name = "editToolStripMenuItem";
            editToolStripMenuItem.Size = new Size(44, 20);
            editToolStripMenuItem.Text = "&Edit";
            // 
            // undoToolStripMenuItem
            // 
            commandProvider1.SetCommandId(undoToolStripMenuItem, WFCCommand.EditUndo);
            undoToolStripMenuItem.Name = "undoToolStripMenuItem";
            undoToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.Z;
            undoToolStripMenuItem.Size = new Size(180, 22);
            undoToolStripMenuItem.Text = "&Undo";
            // 
            // redoToolStripMenuItem
            // 
            commandProvider1.SetCommandId(redoToolStripMenuItem, WFCCommand.EditRedo);
            redoToolStripMenuItem.Name = "redoToolStripMenuItem";
            redoToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.Y;
            redoToolStripMenuItem.Size = new Size(180, 22);
            redoToolStripMenuItem.Text = "&Redo";
            // 
            // toolStripSeparator3
            // 
            toolStripSeparator3.Name = "toolStripSeparator3";
            toolStripSeparator3.Size = new Size(177, 6);
            // 
            // cutToolStripMenuItem
            // 
            commandProvider1.SetCommandId(cutToolStripMenuItem, WFCCommand.EditCut);
            cutToolStripMenuItem.Name = "cutToolStripMenuItem";
            cutToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.X;
            cutToolStripMenuItem.Size = new Size(180, 22);
            cutToolStripMenuItem.Text = "Cu&t";
            // 
            // copyToolStripMenuItem
            // 
            commandProvider1.SetCommandId(copyToolStripMenuItem, WFCCommand.EditCopy);
            copyToolStripMenuItem.Name = "copyToolStripMenuItem";
            copyToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.C;
            copyToolStripMenuItem.Size = new Size(180, 22);
            copyToolStripMenuItem.Text = "&Copy";
            // 
            // pasteToolStripMenuItem
            // 
            commandProvider1.SetCommandId(pasteToolStripMenuItem, WFCCommand.EditPaste);
            pasteToolStripMenuItem.Name = "pasteToolStripMenuItem";
            pasteToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.V;
            pasteToolStripMenuItem.Size = new Size(180, 22);
            pasteToolStripMenuItem.Text = "&Paste";
            // 
            // viewToolStripMenuItem
            // 
            viewToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { toolBarsToolStripMenuItem, statusBarToolStripMenuItem, toolStripSeparator4, wordWrapToolStripMenuItem, zoomNormalToolStripMenuItem, zoomLargeToolStripMenuItem });
            viewToolStripMenuItem.Name = "viewToolStripMenuItem";
            viewToolStripMenuItem.Size = new Size(44, 20);
            viewToolStripMenuItem.Text = "&View";
            // 
            // toolBarsToolStripMenuItem
            // 
            commandProvider1.SetCommandId(toolBarsToolStripMenuItem, WFCCommand.ViewToolBars);
            toolBarsToolStripMenuItem.Name = "toolBarsToolStripMenuItem";
            toolBarsToolStripMenuItem.Size = new Size(180, 22);
            toolBarsToolStripMenuItem.Text = "&Toolbars";
            // 
            // statusBarToolStripMenuItem
            // 
            commandProvider1.SetCommandId(statusBarToolStripMenuItem, WFCCommand.ViewStatusBar);
            statusBarToolStripMenuItem.Name = "statusBarToolStripMenuItem";
            statusBarToolStripMenuItem.Size = new Size(180, 22);
            statusBarToolStripMenuItem.Text = "&Status Bar";
            // 
            // toolStripSeparator4
            // 
            toolStripSeparator4.Name = "toolStripSeparator4";
            toolStripSeparator4.Size = new Size(177, 6);
            // 
            // wordWrapToolStripMenuItem
            // 
            commandProvider1.SetCommandId(wordWrapToolStripMenuItem, ExampleCommand.WordWrap);
            wordWrapToolStripMenuItem.Name = "wordWrapToolStripMenuItem";
            wordWrapToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.W;
            wordWrapToolStripMenuItem.Size = new Size(180, 22);
            wordWrapToolStripMenuItem.Text = "&Word Wrap";
            // 
            // zoomNormalToolStripMenuItem
            // 
            commandProvider1.SetCommandId(zoomNormalToolStripMenuItem, ExampleCommand.ZoomNormal);
            zoomNormalToolStripMenuItem.Name = "zoomNormalToolStripMenuItem";
            zoomNormalToolStripMenuItem.Size = new Size(180, 22);
            zoomNormalToolStripMenuItem.Text = "&Normal Text";
            // 
            // zoomLargeToolStripMenuItem
            // 
            commandProvider1.SetCommandId(zoomLargeToolStripMenuItem, ExampleCommand.ZoomLarge);
            zoomLargeToolStripMenuItem.Name = "zoomLargeToolStripMenuItem";
            zoomLargeToolStripMenuItem.Size = new Size(180, 22);
            zoomLargeToolStripMenuItem.Text = "&Large Text";
            // 
            // windowToolStripMenuItem
            // 
            windowToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { newWindowToolStripMenuItem, cascadeToolStripMenuItem, tileHorizontallyToolStripMenuItem, tileVerticallyToolStripMenuItem, arrangeIconsToolStripMenuItem });
            windowToolStripMenuItem.Name = "windowToolStripMenuItem";
            windowToolStripMenuItem.Size = new Size(44, 20);
            windowToolStripMenuItem.Text = "&Window";
            // 
            // newWindowToolStripMenuItem
            // 
            commandProvider1.SetCommandId(newWindowToolStripMenuItem, WFCCommand.WindowNew);
            newWindowToolStripMenuItem.Name = "newWindowToolStripMenuItem";
            newWindowToolStripMenuItem.Size = new Size(180, 22);
            newWindowToolStripMenuItem.Text = "&New Window";
            // 
            // cascadeToolStripMenuItem
            // 
            commandProvider1.SetCommandId(cascadeToolStripMenuItem, WFCCommand.WindowCascade);
            cascadeToolStripMenuItem.Name = "cascadeToolStripMenuItem";
            cascadeToolStripMenuItem.Size = new Size(180, 22);
            cascadeToolStripMenuItem.Text = "&Cascade";
            // 
            // tileHorizontallyToolStripMenuItem
            // 
            commandProvider1.SetCommandId(tileHorizontallyToolStripMenuItem, WFCCommand.WindowTileHorizontal);
            tileHorizontallyToolStripMenuItem.Name = "tileHorizontallyToolStripMenuItem";
            tileHorizontallyToolStripMenuItem.Size = new Size(180, 22);
            tileHorizontallyToolStripMenuItem.Text = "Tile &Horizontally";
            // 
            // tileVerticallyToolStripMenuItem
            // 
            commandProvider1.SetCommandId(tileVerticallyToolStripMenuItem, WFCCommand.WindowTileVertical);
            tileVerticallyToolStripMenuItem.Name = "tileVerticallyToolStripMenuItem";
            tileVerticallyToolStripMenuItem.Size = new Size(180, 22);
            tileVerticallyToolStripMenuItem.Text = "Tile &Vertically";
            // 
            // arrangeIconsToolStripMenuItem
            // 
            commandProvider1.SetCommandId(arrangeIconsToolStripMenuItem, WFCCommand.WindowArrangeIcons);
            arrangeIconsToolStripMenuItem.Name = "arrangeIconsToolStripMenuItem";
            arrangeIconsToolStripMenuItem.Size = new Size(180, 22);
            arrangeIconsToolStripMenuItem.Text = "&Arrange Icons";
            // 
            // helpToolStripMenuItem
            // 
            helpToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { aboutToolStripMenuItem });
            helpToolStripMenuItem.Name = "helpToolStripMenuItem";
            helpToolStripMenuItem.Size = new Size(44, 20);
            helpToolStripMenuItem.Text = "&Help";
            // 
            // aboutToolStripMenuItem
            // 
            commandProvider1.SetCommandId(aboutToolStripMenuItem, WFCCommand.AppAbout);
            aboutToolStripMenuItem.Name = "aboutToolStripMenuItem";
            aboutToolStripMenuItem.Size = new Size(180, 22);
            aboutToolStripMenuItem.Text = "&About...";
            // 
            // standardToolBar
            // 
            standardToolBar.Items.AddRange(new ToolStripItem[] { newToolStripButton, openToolStripButton, saveToolStripButton, toolStripSeparator5, printToolStripButton });
            standardToolBar.Location = new Point(0, 24);
            standardToolBar.Name = "standardToolBar";
            standardToolBar.Size = new Size(800, 25);
            standardToolBar.TabIndex = 1;
            standardToolBar.Text = "Standard";
            // 
            // newToolStripButton
            // 
            commandProvider1.SetCommandId(newToolStripButton, WFCCommand.FileNew);
            newToolStripButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
            newToolStripButton.Image = (Image)resources.GetObject("newToolStripButton.Image");
            newToolStripButton.Name = "newToolStripButton";
            newToolStripButton.Size = new Size(23, 22);
            newToolStripButton.Text = "New";
            // 
            // openToolStripButton
            // 
            commandProvider1.SetCommandId(openToolStripButton, WFCCommand.FileOpen);
            openToolStripButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
            openToolStripButton.Image = (Image)resources.GetObject("openToolStripButton.Image");
            openToolStripButton.Name = "openToolStripButton";
            openToolStripButton.Size = new Size(23, 22);
            openToolStripButton.Text = "Open";
            // 
            // saveToolStripButton
            // 
            commandProvider1.SetCommandId(saveToolStripButton, WFCCommand.FileSave);
            saveToolStripButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
            saveToolStripButton.Image = (Image)resources.GetObject("saveToolStripButton.Image");
            saveToolStripButton.Name = "saveToolStripButton";
            saveToolStripButton.Size = new Size(23, 22);
            saveToolStripButton.Text = "Save";
            // 
            // toolStripSeparator5
            // 
            toolStripSeparator5.Name = "toolStripSeparator5";
            toolStripSeparator5.Size = new Size(6, 25);
            // 
            // printToolStripButton
            // 
            commandProvider1.SetCommandId(printToolStripButton, WFCCommand.FilePrint);
            printToolStripButton.DisplayStyle = ToolStripItemDisplayStyle.Image;
            printToolStripButton.Image = (Image)resources.GetObject("printToolStripButton.Image");
            printToolStripButton.Name = "printToolStripButton";
            printToolStripButton.Size = new Size(23, 22);
            printToolStripButton.Text = "Print";
            // 
            // editToolBar
            // 
            editToolBar.Items.AddRange(new ToolStripItem[] { undoToolStripButton, redoToolStripButton, toolStripSeparator6, cutToolStripButton, copyToolStripButton, pasteToolStripButton });
            editToolBar.Location = new Point(0, 49);
            editToolBar.Name = "editToolBar";
            editToolBar.Size = new Size(800, 25);
            editToolBar.StartsRow = false;
            editToolBar.TabIndex = 2;
            editToolBar.Text = "Edit";
            // 
            // undoToolStripButton
            // 
            commandProvider1.SetCommandId(undoToolStripButton, WFCCommand.EditUndo);
            undoToolStripButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            undoToolStripButton.Name = "undoToolStripButton";
            undoToolStripButton.Size = new Size(23, 22);
            undoToolStripButton.Text = "Undo";
            // 
            // redoToolStripButton
            // 
            commandProvider1.SetCommandId(redoToolStripButton, WFCCommand.EditRedo);
            redoToolStripButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            redoToolStripButton.Name = "redoToolStripButton";
            redoToolStripButton.Size = new Size(23, 22);
            redoToolStripButton.Text = "Redo";
            // 
            // toolStripSeparator6
            // 
            toolStripSeparator6.Name = "toolStripSeparator6";
            toolStripSeparator6.Size = new Size(6, 25);
            // 
            // cutToolStripButton
            // 
            commandProvider1.SetCommandId(cutToolStripButton, WFCCommand.EditCut);
            cutToolStripButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            cutToolStripButton.Name = "cutToolStripButton";
            cutToolStripButton.Size = new Size(23, 22);
            cutToolStripButton.Text = "Cut";
            // 
            // copyToolStripButton
            // 
            commandProvider1.SetCommandId(copyToolStripButton, WFCCommand.EditCopy);
            copyToolStripButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            copyToolStripButton.Name = "copyToolStripButton";
            copyToolStripButton.Size = new Size(23, 22);
            copyToolStripButton.Text = "Copy";
            // 
            // pasteToolStripButton
            // 
            commandProvider1.SetCommandId(pasteToolStripButton, WFCCommand.EditPaste);
            pasteToolStripButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            pasteToolStripButton.Name = "pasteToolStripButton";
            pasteToolStripButton.Size = new Size(23, 22);
            pasteToolStripButton.Text = "Paste";
            // 
            // viewToolBar
            // 
            viewToolBar.Items.AddRange(new ToolStripItem[] { wordWrapToolStripButton });
            viewToolBar.Location = new Point(0, 74);
            viewToolBar.Name = "viewToolBar";
            viewToolBar.Size = new Size(800, 25);
            viewToolBar.StartsRow = false;
            viewToolBar.TabIndex = 3;
            viewToolBar.Text = "View";
            // 
            // wordWrapToolStripButton
            // 
            commandProvider1.SetCommandId(wordWrapToolStripButton, ExampleCommand.WordWrap);
            wordWrapToolStripButton.CheckOnClick = true;
            wordWrapToolStripButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            wordWrapToolStripButton.Name = "wordWrapToolStripButton";
            wordWrapToolStripButton.Size = new Size(23, 22);
            wordWrapToolStripButton.Text = "Word Wrap";
            // 
            // statusBar1
            // 
            statusBar1.Items.AddRange(new ToolStripItem[] { messagePane, capsPane, numPane, scrollPane });
            statusBar1.Location = new Point(0, 428);
            statusBar1.Name = "statusBar1";
            statusBar1.Size = new Size(800, 22);
            statusBar1.TabIndex = 4;
            // 
            // messagePane
            // 
            messagePane.Name = "messagePane";
            messagePane.Size = new Size(690, 17);
            messagePane.Spring = true;
            messagePane.Text = "Ready";
            messagePane.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // capsPane
            // 
            commandProvider1.SetCommandId(capsPane, WFCCommand.IndicatorCaps);
            capsPane.Name = "capsPane";
            capsPane.Size = new Size(34, 17);
            capsPane.Text = "CAP";
            // 
            // numPane
            // 
            commandProvider1.SetCommandId(numPane, WFCCommand.IndicatorNum);
            numPane.Name = "numPane";
            numPane.Size = new Size(34, 17);
            numPane.Text = "NUM";
            // 
            // scrollPane
            // 
            commandProvider1.SetCommandId(scrollPane, WFCCommand.IndicatorScroll);
            scrollPane.Name = "scrollPane";
            scrollPane.Size = new Size(34, 17);
            scrollPane.Text = "SCRL";
            // 
            // ExampleFrame
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(viewToolBar);
            Controls.Add(editToolBar);
            Controls.Add(standardToolBar);
            Controls.Add(statusBar1);
            Controls.Add(menuStrip1);
            DocumentMode = WFCDocumentMode.Mdi;
            MainMenuStrip = menuStrip1;
            Name = "ExampleFrame";
            Text = "WFC Example";
            UseStandardBars = false;
            ((System.ComponentModel.ISupportInitialize)commandProvider1).EndInit();
            menuStrip1.ResumeLayout(false);
            menuStrip1.PerformLayout();
            standardToolBar.ResumeLayout(false);
            standardToolBar.PerformLayout();
            editToolBar.ResumeLayout(false);
            editToolBar.PerformLayout();
            statusBar1.ResumeLayout(false);
            statusBar1.PerformLayout();
            viewToolBar.ResumeLayout(false);
            viewToolBar.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private WFCCommandProvider commandProvider1;
        private MenuStrip menuStrip1;
        private ToolStripMenuItem fileToolStripMenuItem;
        private ToolStripMenuItem newToolStripMenuItem;
        private ToolStripMenuItem openToolStripMenuItem;
        private ToolStripMenuItem closeToolStripMenuItem;
        private ToolStripMenuItem saveToolStripMenuItem;
        private ToolStripMenuItem saveAsToolStripMenuItem;
        private ToolStripSeparator toolStripSeparator1;
        private ToolStripMenuItem printToolStripMenuItem;
        private ToolStripMenuItem printPreviewToolStripMenuItem;
        private ToolStripMenuItem printSetupToolStripMenuItem;
        private ToolStripSeparator toolStripSeparator2;
        private ToolStripMenuItem exitToolStripMenuItem;
        private ToolStripMenuItem editToolStripMenuItem;
        private ToolStripMenuItem undoToolStripMenuItem;
        private ToolStripMenuItem redoToolStripMenuItem;
        private ToolStripSeparator toolStripSeparator3;
        private ToolStripMenuItem cutToolStripMenuItem;
        private ToolStripMenuItem copyToolStripMenuItem;
        private ToolStripMenuItem pasteToolStripMenuItem;
        private ToolStripMenuItem viewToolStripMenuItem;
        private ToolStripMenuItem toolBarsToolStripMenuItem;
        private ToolStripMenuItem statusBarToolStripMenuItem;
        private ToolStripSeparator toolStripSeparator4;
        private ToolStripMenuItem wordWrapToolStripMenuItem;
        private ToolStripMenuItem zoomNormalToolStripMenuItem;
        private ToolStripMenuItem zoomLargeToolStripMenuItem;
        private ToolStripMenuItem windowToolStripMenuItem;
        private ToolStripMenuItem newWindowToolStripMenuItem;
        private ToolStripMenuItem cascadeToolStripMenuItem;
        private ToolStripMenuItem tileHorizontallyToolStripMenuItem;
        private ToolStripMenuItem tileVerticallyToolStripMenuItem;
        private ToolStripMenuItem arrangeIconsToolStripMenuItem;
        private ToolStripMenuItem helpToolStripMenuItem;
        private ToolStripMenuItem aboutToolStripMenuItem;
        private WFCToolBarCtrl standardToolBar;
        private ToolStripButton newToolStripButton;
        private ToolStripButton openToolStripButton;
        private ToolStripButton saveToolStripButton;
        private ToolStripSeparator toolStripSeparator5;
        private ToolStripButton printToolStripButton;
        private WFCToolBarCtrl editToolBar;
        private ToolStripButton undoToolStripButton;
        private ToolStripButton redoToolStripButton;
        private ToolStripSeparator toolStripSeparator6;
        private ToolStripButton cutToolStripButton;
        private ToolStripButton copyToolStripButton;
        private ToolStripButton pasteToolStripButton;
        private WFCToolBarCtrl viewToolBar;
        private ToolStripButton wordWrapToolStripButton;
        private WFCStatusBar statusBar1;
        private WFCStatusBarPane messagePane;
        private WFCStatusBarPane capsPane;
        private WFCStatusBarPane numPane;
        private WFCStatusBarPane scrollPane;
    }
}
