using System.ComponentModel;

namespace DrSounds.WFC
{
    public partial class WFCFrame
    {
        private WFCDockManager dockManager = null!;
        private bool arrangingBars;

        /// <summary>Gets the toolbar with the file commands that every frame has.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public WFCToolBar StandardToolBar { get; } = new() { Name = "Standard", Title = "Standard" };

        /// <summary>
        /// Gets or sets whether the user can edit toolbars. This does not affect moving, hiding, and locking them.
        /// </summary>
        [Category("WFC")]
        [Description("Whether the user can edit toolbars.")]
        [DefaultValue(true)]
        public bool AllowToolBarCustomization
        {
            get => dockManager.AllowCustomization;
            set => dockManager.AllowCustomization = value;
        }

        /// <summary>
        /// Gets the file that stores the user's toolbars, or null not to store them. By default it is in the
        /// application's <see cref="WFCApp.ProfileDirectory"/>, with the name of the frame class.
        /// </summary>
        protected virtual string? BarStatePath => App is { SaveToolBars: true } app
            ? Path.Combine(app.ProfileDirectory, $"{GetType().Name}.toolbars.json")
            : null;

        /// <summary>Gets the view of the active document.</summary>
        /// <returns>The active view, or null if no document is open.</returns>
        public WFCView? GetActiveView() => ActiveView;

        /// <summary>Gets the rebar at a side of the frame.</summary>
        /// <param name="side">The side of the frame.</param>
        /// <returns>The rebar, which has no thickness while it is empty.</returns>
        /// <exception cref="ArgumentException"><paramref name="side"/> is not a single side.</exception>
        /// <remarks>Use <see cref="DockControlBar(WFCToolBar, DockStyle)"/> to add bars, so that they can float and are saved.</remarks>
        public WFCReBar GetReBar(DockStyle side) => dockManager.GetReBar(side);

        /// <summary>Docks a toolbar in a new row at a side of the frame. The frame disposes it when it closes.</summary>
        /// <param name="toolBar">
        /// The toolbar to dock. Add its buttons first, because customization starts from the buttons it has when the
        /// frame opens. Its <see cref="WFCToolBar.Name"/> or title identifies it in the saved layout.
        /// </param>
        /// <param name="side">The side to dock to.</param>
        /// <returns>The band of the toolbar, which can restrict where the user can dock it.</returns>
        /// <exception cref="ArgumentException"><paramref name="side"/> is not a single side.</exception>
        public WFCReBarBand DockControlBar(WFCToolBar toolBar, DockStyle side = DockStyle.Top)
        {
            ArgumentNullException.ThrowIfNull(toolBar);
            _ = GetReBar(side);
            return dockManager.Dock(toolBar, side);
        }

        /// <summary>Docks a toolbar in the same row as another toolbar, after it.</summary>
        /// <param name="toolBar">The toolbar to dock.</param>
        /// <param name="previous">A toolbar that is docked in this frame.</param>
        /// <returns>The band of the toolbar.</returns>
        /// <exception cref="ArgumentException"><paramref name="previous"/> is not docked in this frame.</exception>
        public WFCReBarBand DockControlBarAfter(WFCToolBar toolBar, WFCToolBar previous)
        {
            ArgumentNullException.ThrowIfNull(toolBar);
            ArgumentNullException.ThrowIfNull(previous);
            return dockManager.DockAfter(toolBar, previous);
        }

        /// <summary>Docks any control as a bar in a new row, such as an address box. The frame disposes it when it closes.</summary>
        /// <param name="control">The control to dock. It keeps its height, and its width follows the band.</param>
        /// <param name="title">The title, which also identifies the bar in the saved layout.</param>
        /// <param name="side">The side to dock to.</param>
        /// <returns>The band of the control.</returns>
        /// <exception cref="ArgumentException"><paramref name="side"/> is not a single side.</exception>
        public WFCReBarBand DockControlBar(Control control, string title, DockStyle side = DockStyle.Top)
        {
            ArgumentNullException.ThrowIfNull(control);
            ArgumentException.ThrowIfNullOrEmpty(title);
            return dockManager.Dock(control, title, side);
        }

        /// <summary>Shows a toolbar in a floating window.</summary>
        /// <param name="toolBar">The toolbar to float.</param>
        /// <param name="location">The screen position of the window.</param>
        public void FloatControlBar(WFCToolBar toolBar, Point location)
        {
            ArgumentNullException.ThrowIfNull(toolBar);
            dockManager.Float(toolBar, location);
        }

        /// <summary>Shows or hides a toolbar.</summary>
        /// <param name="toolBar">The toolbar to show or hide.</param>
        /// <param name="show">Whether to show the toolbar.</param>
        public void ShowControlBar(WFCToolBar toolBar, bool show)
        {
            ArgumentNullException.ThrowIfNull(toolBar);
            dockManager.Show(toolBar, show);
        }

        /// <summary>Adds commands to the customize dialog that are not on a toolbar by default.</summary>
        /// <param name="category">The category that lists the commands.</param>
        /// <param name="buttons">
        /// The buttons to offer. Their images must be set with <see cref="WFCToolBarButton.Image"/>. Override
        /// <see cref="OnCommand"/> or use a <see cref="WFCCommandMap"/> to implement the commands.
        /// </param>
        public void AddCustomizeCommands(string category, params WFCToolBarButton[] buttons)
        {
            ArgumentException.ThrowIfNullOrEmpty(category);
            ArgumentNullException.ThrowIfNull(buttons);
            dockManager.AddCommands(category, buttons);
        }

        /// <summary>Opens the dialog where the user can edit toolbars.</summary>
        public void ShowCustomizeDialog() => dockManager.ShowCustomizeDialog();

        /// <summary>Saves the positions and buttons of the toolbars.</summary>
        /// <param name="path">The file to write.</param>
        public void SaveBarState(string path)
        {
            ArgumentException.ThrowIfNullOrEmpty(path);
            dockManager.Save(path);
        }

        /// <summary>Restores the positions and buttons of the toolbars.</summary>
        /// <param name="path">A file written by <see cref="SaveBarState"/>.</param>
        /// <returns>Whether the file existed and was valid.</returns>
        public bool LoadBarState(string path)
        {
            ArgumentException.ThrowIfNullOrEmpty(path);
            return dockManager.Load(path);
        }

        /// <inheritdoc/>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (!DesignMode)
            {
                WFCVisualStyle.ApplyToWindow(this);
                DockDesignedToolBars();
                DockDesignedPanes();
            }
            InitializeTemplateMenus();
            if (!DesignMode)
            {
                App?.AttachFrame(this);
                InitializeToolBox();
            }
            dockManager.Initialize(DesignMode ? null : BarStatePath);
#if !WINDOWS
            if (base.MainMenuStrip is { } menu)
                WFCVisualManager.ApplyColors(menu);
#endif
        }

        /// <inheritdoc/>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            dockManager.FrameShown();
            if (DesignMode)
                return;
            App?.OnFrameShown(this);
            // An SDI application always has a document, unless the user has to choose its type.
            if (!IsDisposed && documentMode == WFCDocumentMode.Sdi && documentTemplates.Count == 0
                && App is { DocTemplates: { Count: 1 } templates })
                NewDocument(templates[0]);
        }

        /// <inheritdoc/>
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (!DesignMode && BarStatePath is { } path)
            {
                try
                {
                    dockManager.Save(path);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    // Losing the layout of toolbars must not prevent the application from closing.
                    System.Diagnostics.Trace.TraceWarning($"The toolbars could not be saved: {exception.Message}");
                }
            }
            App?.OnFrameClosed(this);
            base.OnFormClosed(e);
        }

        /// <summary>Gets the toolbar for a control that was placed on the frame in the Windows Forms designer.</summary>
        /// <param name="toolBarCtrl">The control.</param>
        /// <returns>The toolbar, or null if the control is not docked in this frame.</returns>
        /// <remarks>Toolbars are docked when the frame is initialized, or else when it loads.</remarks>
        public WFCToolBar? GetToolBar(WFCToolBarCtrl toolBarCtrl)
        {
            ArgumentNullException.ThrowIfNull(toolBarCtrl);
            return dockManager.Entries.Select(entry => entry.ToolBar)
                .FirstOrDefault(toolBar => toolBar?.ToolBarCtrl == toolBarCtrl);
        }

        /// <summary>Docks the toolbars that were placed on the frame in the Windows Forms designer.</summary>
        internal void DockDesignedToolBars()
        {
            Dictionary<DockStyle, WFCToolBar> previous = new();
            // Controls with a higher index are laid out first.
            foreach (WFCToolBarCtrl toolBarCtrl in Controls.OfType<WFCToolBarCtrl>().Reverse().ToArray())
            {
                DockStyle side = toolBarCtrl.Dock is DockStyle.None or DockStyle.Fill ? DockStyle.Top : toolBarCtrl.Dock;
                bool visible = toolBarCtrl.VisibleRequested;
                WFCToolBar toolBar = new(toolBarCtrl) { Name = toolBarCtrl.Name };
                if (toolBar.Title.Length == 0)
                    toolBar.Title = toolBarCtrl.Name;
                if (!toolBarCtrl.StartsRow && previous.TryGetValue(side, out WFCToolBar? before))
                    DockControlBarAfter(toolBar, before);
                else
                    DockControlBar(toolBar, side);
                if (!visible)
                    ShowControlBar(toolBar, false);
                previous[side] = toolBar;
            }
            ArrangeBars();
        }

        /// <inheritdoc/>
        protected override void OnLayout(LayoutEventArgs levent)
        {
            // The constructor of Form can already cause a layout.
            if (dockManager is not null)
                ArrangeBars();
            base.OnLayout(levent);
        }

        /// <summary>
        /// Lets menus, status bars, and toolbars take their space before the other controls, and the documents after
        /// them. The designer puts the controls of a derived form in front of those of its base class, which would
        /// otherwise cover the documents.
        /// </summary>
        private void ArrangeBars()
        {
            if (arrangingBars)
                return;
            Control[] current = Controls.Cast<Control>().ToArray();
            Control[] arranged = current.OrderBy(Rank).ToArray();
            if (current.SequenceEqual(arranged))
                return;

            arrangingBars = true;
            SuspendLayout();
            try
            {
                for (int i = 0; i < arranged.Length; i++)
                    Controls.SetChildIndex(arranged[i], i);
            }
            finally
            {
                ResumeLayout(false);
                arrangingBars = false;
            }

            // Controls with a higher index are laid out first. Toolbars are outside the panes, and a pane that is open
            // from the side is in front of everything.
            int Rank(Control control) => control switch
            {
                WFCPaneFlyout => -1,
                MdiClient => 0,
                _ when control == documentArea.Tabs || control == documentArea.Single => 0,
                WFCPaneSite site => site.IsVertical ? 3 : 2,
                WFCAutoHideBar bar => bar.IsVertical ? 5 : 4,
                WFCToolBarCtrl => 6,
                WFCReBar reBar when dockManager.GetReBar(reBar.Dock) == reBar => reBar.Dock switch
                {
                    DockStyle.Top => 9,
                    DockStyle.Bottom => 8,
                    _ => 7
                },
                StatusStrip => 10,
                MenuStrip => 11,
                _ => 1
            };
        }

        private void InitializeToolBars()
        {
            dockManager = new WFCDockManager(this, OnCommand, OnUpdateCommandUI, FinishUpdate);
            Disposed += (_, _) => dockManager.Dispose();

            // Controls with a higher index are laid out first: the menu, the top and bottom, the sides, the content.
            foreach (DockStyle side in new[] { DockStyle.Left, DockStyle.Right, DockStyle.Bottom, DockStyle.Top })
                Controls.Add(dockManager.GetReBar(side));
            InitializePanes();

            ContextMenuStrip menu = new(components);
            menu.Opening += (_, e) =>
            {
                dockManager.FillMenu(menu.Items);
                e.Cancel = false;
            };
            standardMenu.Strip.ContextMenuStrip = menu;
            foreach (DockStyle side in new[] { DockStyle.Left, DockStyle.Right, DockStyle.Bottom, DockStyle.Top })
                dockManager.GetReBar(side).ContextMenuStrip = menu;

            ComponentResourceManager resources = new(typeof(WFCFrame));
            ImageList imageList = new(components) { ColorDepth = ColorDepth.Depth32Bit, ImageSize = new Size(16, 16) };
            foreach (string name in new[] { "new", "open", "save", "print" })
                imageList.Images.Add((Image)resources.GetObject($"{name}ToolStripButton.Image")!);
            StandardToolBar.ToolBarCtrl.SetImageList(imageList);
            StandardToolBar.ToolBarCtrl.AddButtons(
                CreateStandardButton(WFCCommand.FileNew, "New", 0),
                CreateStandardButton(WFCCommand.FileOpen, "Open", 1),
                CreateStandardButton(WFCCommand.FileSave, "Save", 2),
                WFCToolBarButton.Separator(),
                CreateStandardButton(WFCCommand.FilePrint, "Print", 3));
            DockControlBar(StandardToolBar);

            AddCustomizeCommands("File",
                CreateFileCommand(WFCCommand.FileNew, "New", 0),
                CreateFileCommand(WFCCommand.FileOpen, "Open", 1),
                new WFCToolBarButton { Command = WFCCommand.FileClose, Text = "Close" },
                CreateFileCommand(WFCCommand.FileSave, "Save", 2),
                new WFCToolBarButton { Command = WFCCommand.FileSaveAs, Text = "Save As" },
                CreateFileCommand(WFCCommand.FilePrint, "Print", 3),
                new WFCToolBarButton { Command = WFCCommand.FilePrintPreview, Text = "Print Preview" });
            AddCustomizeCommands("Edit",
                new WFCToolBarButton { Command = WFCCommand.EditUndo, Text = "Undo" },
                new WFCToolBarButton { Command = WFCCommand.EditRedo, Text = "Redo" },
                new WFCToolBarButton { Command = WFCCommand.EditCut, Text = "Cut" },
                new WFCToolBarButton { Command = WFCCommand.EditCopy, Text = "Copy" },
                new WFCToolBarButton { Command = WFCCommand.EditPaste, Text = "Paste" });

            WFCToolBarButton CreateStandardButton(WFCCommand command, string toolTip, int imageIndex) =>
                new() { Command = command, ToolTipText = toolTip, ImageIndex = imageIndex };

            WFCToolBarButton CreateFileCommand(WFCCommand command, string toolTip, int imageIndex) =>
                new() { Command = command, ToolTipText = toolTip, Image = imageList.Images[imageIndex] };
        }
    }
}
