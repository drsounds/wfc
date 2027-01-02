using System.Runtime.CompilerServices;

namespace DrSounds.WFC
{
    /// <summary>Specifies how a <see cref="WFCToolBox"/> shows its tools.</summary>
    public enum WFCToolBoxLayout
    {
        /// <summary>
        /// A toolbar with two columns of images, like the one of Microsoft Paint. At the top and the bottom of the frame it has
        /// two rows. It uses more if the frame is too small for all tools.
        /// </summary>
        TwoColumns,
        /// <summary>A dockable pane with a row for each tool, which shows its image and name, like the Toolbox of Visual Studio.</summary>
        List,
        /// <summary>A toolbar with one row at the top and the bottom of the frame, and one column at the sides.</summary>
        SingleRow
    }

    /// <summary>
    /// Shows the tools of the active document type or view, and keeps the one that the user has chosen. Get it from
    /// <see cref="WFCFrame.ToolBox"/>.
    /// </summary>
    /// <remarks>
    /// The user can choose the layout by right-clicking the toolbox, move and float it like any toolbar or pane, and edit its
    /// tools with the customize dialog, separately for each set of tools. The frame saves all of this with its toolbars.
    /// MFC has no such class.
    /// </remarks>
    public sealed class WFCToolBox : IDisposable
    {
        private const string BarName = "WFCToolBox";

        private readonly WFCFrame frame;
        private readonly WFCDockManager manager;
        private readonly WFCBarEntry entry;
        private readonly WFCToolBoxPane pane;
        private readonly ContextMenuStrip menu = new();
        private readonly HashSet<int> knownTools = new();
        private readonly ConditionalWeakTable<WFCToolSet, WFCTool> activeTools = new();
        private readonly WFCToolSet emptySet = new();
        private string? setName;
        private WFCTool reportedTool = WFCTool.Pointer;

        internal WFCToolBox(WFCFrame frame, WFCDockManager manager)
        {
            this.frame = frame;
            this.manager = manager;
            Tools = emptySet;
            ToolBar = new WFCToolBar { Name = BarName, Title = "Toolbox" };
            pane = new WFCToolBoxPane(BarName, ToolBar.Title) { ClosePressed = () => Visible = false };
            frame.DockPane(pane, DockStyle.Left);
            menu.Opening += (_, e) =>
            {
                manager.FillToolBoxMenu(menu.Items, entry!);
                e.Cancel = false;
            };
            ToolBar.ToolBarCtrl.ContextMenuStrip = menu;
            entry = manager.AddToolBox(ToolBar, pane);
        }

        /// <summary>Occurs when another tool becomes active, also because another document does.</summary>
        public event EventHandler? ActiveToolChanged;

        /// <summary>
        /// Gets the toolbar with the tools. Pass it to <see cref="WFCFrame.DockControlBar(WFCToolBar, DockStyle)"/> to choose
        /// another side. Change the tools with <see cref="WFCDocTemplate.Tools"/>, not with its buttons.
        /// </summary>
        public WFCToolBar ToolBar { get; }

        /// <summary>
        /// Gets the pane that shows the tools with <see cref="WFCToolBoxLayout.List"/>, for
        /// <see cref="WFCFrame.DockPane(WFCDockablePane, DockStyle)"/> and the like. It is hidden with the other layouts.
        /// </summary>
        public WFCDockablePane Pane => pane;

        /// <summary>Gets or sets the title. The default is "Toolbox".</summary>
        public string Title
        {
            get => ToolBar.Title;
            set
            {
                ArgumentException.ThrowIfNullOrEmpty(value);
                ToolBar.Title = value;
                pane.Text = value;
                if (entry.Band.MiniFrame is { } miniFrame)
                    miniFrame.Text = value;
            }
        }

        /// <summary>Gets or sets the layout. The default is <see cref="WFCToolBoxLayout.TwoColumns"/>.</summary>
        /// <remarks>The layout that the user has chosen replaces the one that the application sets before the frame loads.</remarks>
        public WFCToolBoxLayout Layout
        {
            get => entry.ToolBoxLayout!.Value;
            set
            {
                if (value != Layout)
                    SetLayout(value);
            }
        }

        /// <summary>Gets or sets whether the toolbox is shown.</summary>
        public bool Visible
        {
            get => entry.Band.Visible;
            set => manager.Show(ToolBar, value);
        }

        /// <summary>Gets the tools that the toolbox has for the active view, before the user customized them.</summary>
        public WFCToolSet Tools { get; private set; }

        /// <summary>
        /// Gets or sets the tool that the user has chosen. The toolbox remembers it for each set of tools, and all views of the
        /// frame with the same set use it.
        /// </summary>
        /// <exception cref="ArgumentException"><see cref="Tools"/> does not contain the tool.</exception>
        public WFCTool ActiveTool
        {
            get => GetActiveTool(Tools);
            set => SetActiveTool(Tools, value);
        }

        /// <summary>Changes the layout and the side of the toolbox.</summary>
        /// <param name="layout">The layout.</param>
        /// <param name="side">
        /// The side of the frame, such as <see cref="DockStyle.Top"/> for a horizontal toolbar, or
        /// <see cref="DockStyle.None"/> to leave the toolbox where it is.
        /// </param>
        /// <exception cref="ArgumentException"><paramref name="side"/> is <see cref="DockStyle.Fill"/>.</exception>
        public void SetLayout(WFCToolBoxLayout layout, DockStyle side = DockStyle.None)
        {
            if (!Enum.IsDefined(layout))
                throw new System.ComponentModel.InvalidEnumArgumentException(nameof(layout), (int)layout, typeof(WFCToolBoxLayout));
            if (side != DockStyle.None)
                _ = manager.GetReBar(side);
            manager.SetToolBoxLayout(entry, layout, side);
            if (layout == WFCToolBoxLayout.List && side != DockStyle.None && pane.DockSide != side)
                frame.DockPane(pane, side);
        }

        /// <summary>Releases what the frame does not dispose with its toolbars.</summary>
        public void Dispose()
        {
            Tools.Changed -= Tools_Changed;
            menu.Dispose();
        }

        /// <summary>Makes the tools of document types available in the customize dialog, also while none is open.</summary>
        internal void Register(WFCToolSet tools, string? name = null)
        {
            foreach (WFCTool tool in tools.Where(tool => !tool.IsSeparator))
            {
                if (knownTools.Add(tool.CommandId))
                    manager.DefineButton(entry, tool.CreateButton(), name);
            }
        }

        /// <summary>Shows the tools for a view.</summary>
        internal void Update(WFCView? view, WFCDocTemplate? template)
        {
            WFCToolSet next = view?.Tools ?? template?.Tools ?? emptySet;
            string name = next.Name ?? (view?.Tools is not null ? view.GetType().FullName : template?.FileTypeId) ?? string.Empty;
            if (next != Tools || name != setName)
            {
                Tools.Changed -= Tools_Changed;
                Tools = next;
                setName = name;
                Tools.Changed += Tools_Changed;
                ShowTools();
            }
            view?.ApplyTool(ActiveTool);
            RaiseActiveToolChanged();
        }

        internal void SetActiveTool(WFCToolSet tools, WFCTool tool)
        {
            ArgumentNullException.ThrowIfNull(tool);
            if (tool.IsSeparator || !tools.Contains(tool))
                throw new ArgumentException("The toolbox does not have the tool for the view.", nameof(tool));
            if (GetActiveTool(tools) == tool)
                return;
            activeTools.AddOrUpdate(tools, tool);
            OnActiveToolChanged(tools);
        }

        /// <summary>Gets whether a command chooses a tool, and the toolbox has it now; null if it is another command.</summary>
        internal bool? IsToolEnabled(int commandId) =>
            Tools.Find(commandId) is not null ? true : knownTools.Contains(commandId) ? false : null;

        /// <summary>Chooses the tool of a command.</summary>
        internal bool Execute(int commandId)
        {
            if (Tools.Find(commandId) is not { } tool)
                return false;
            SetActiveTool(Tools, tool);
            // A click on the active tool must not release its button either.
            ToolBar.UpdateCmdUI();
            return true;
        }

        internal WFCTool GetActiveTool(WFCToolSet tools) =>
            activeTools.TryGetValue(tools, out WFCTool? tool) && tools.Contains(tool) ? tool : tools.DefaultTool;

        private void OnActiveToolChanged(WFCToolSet tools)
        {
            foreach (WFCView view in frame.GetViews(tools))
                view.ApplyTool(GetActiveTool(tools));
            if (tools != Tools)
                return;
            ToolBar.UpdateCmdUI();
            RaiseActiveToolChanged();
        }

        private void RaiseActiveToolChanged()
        {
            if (reportedTool == ActiveTool)
                return;
            reportedTool = ActiveTool;
            ActiveToolChanged?.Invoke(this, EventArgs.Empty);
        }

        private void ShowTools()
        {
            Register(Tools);
            manager.SwitchButtons(entry, setName!, Tools.Select(tool => tool.IsSeparator ? null : tool.CreateButton()));
            ToolBar.UpdateCmdUI();
        }

        private void Tools_Changed(object? sender, EventArgs e)
        {
            ShowTools();
            OnActiveToolChanged(Tools);
        }
    }
}
