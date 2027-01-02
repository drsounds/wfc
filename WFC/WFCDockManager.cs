using System.Text.Json;
using System.Text.Json.Serialization;

namespace DrSounds.WFC
{
    /// <summary>A bar that belongs to a frame.</summary>
    internal sealed class WFCBarEntry(string name, string title, WFCReBarBand band)
    {
        public string Name { get; } = name;
        public WFCReBarBand Band { get; } = band;
        public WFCToolBar? ToolBar => Band.ToolBar;
        public bool IsUserDefined { get; init; }
        public string Title => ToolBar is { Title.Length: > 0 } toolBar ? toolBar.Title : title;

        /// <summary>Whether the user has changed the buttons.</summary>
        public bool Customized { get; set; }

        /// <summary>The application's buttons, or null until they have been recorded.</summary>
        public List<string>? DefaultButtons { get; set; }

        public Dictionary<string, WFCCommandDefinition> Definitions { get; } = new();
        public WFCBarState? DefaultPlacement { get; set; }

        // Where the bar returns to when the user docks it by double-clicking.
        public DockStyle LastSide { get; set; } = DockStyle.Top;
        public int LastIndex { get; set; } = int.MaxValue;
        public bool LastBreak { get; set; } = true;
        /// <summary>The layout of the toolbox, or null for other bars.</summary>
        public WFCToolBoxLayout? ToolBoxLayout { get; set; }

        /// <summary>The pane of the toolbox, which shows its buttons if it is a list.</summary>
        public WFCToolBoxPane? ToolBoxPane { get; init; }

        /// <summary>The name of the set of tools that the toolbox shows.</summary>
        public string ToolSet { get; set; } = string.Empty;

        /// <summary>The buttons of the sets of tools that the user has changed.</summary>
        public Dictionary<string, List<string>> ToolSets { get; set; } = new();

        public int FloatWidth { get; set; }
        public Point? FloatLocation { get; set; }
    }

    /// <summary>A button that can be placed on toolbars.</summary>
    internal sealed class WFCCommandDefinition
    {
        public required string Key { get; init; }
        public required string Category { get; init; }
        public required WFCToolBarButton Button { get; init; }

        /// <summary>The only instance of an item that cannot be recreated, such as a combo box.</summary>
        public ToolStripItem? Item { get; init; }

        public WFCToolBarCtrl.ButtonData? ItemData { get; init; }

        public string DisplayName
        {
            get
            {
                string name = string.IsNullOrEmpty(Button.ToolTipText) ? Button.Text : Button.ToolTipText;
                if (name.Length == 0)
                    name = Item?.AccessibleName ?? Item?.Name ?? string.Empty;
                return name.Length > 0 ? name.Replace("&", string.Empty) : $"Command {Button.CommandId}";
            }
        }

        public override string ToString() => DisplayName;
    }

    /// <summary>Docks, floats, customizes, and saves the bars of a frame, like the MFC <c>CDockingManager</c> class.</summary>
    internal sealed class WFCDockManager : IMessageFilter, IDisposable
    {
        private static readonly DockStyle[] Sides = [DockStyle.Top, DockStyle.Bottom, DockStyle.Left, DockStyle.Right];
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly Form frame;
        private readonly Action<WFCToolBarCommandEventArgs> command;
        private readonly Action<WFCToolBarUpdateEventArgs> updateCommand;
        private readonly Action<WFCToolBarUpdateEventArgs, bool> finishUpdate;
        private readonly Dictionary<DockStyle, WFCReBar> reBars = new();
        private readonly List<WFCBarEntry> entries = new();
        private readonly List<WFCCommandDefinition> frameCommands = new();
        private WFCDockState? savedState;
        private WFCDockState? defaultState;
        private bool showToolTips = true;
        private WFCCustomizeDialog? dialog;

        public WFCDockManager(Form frame, Action<WFCToolBarCommandEventArgs> command,
            Action<WFCToolBarUpdateEventArgs> updateCommand, Action<WFCToolBarUpdateEventArgs, bool> finishUpdate)
        {
            this.frame = frame;
            this.command = command;
            this.updateCommand = updateCommand;
            this.finishUpdate = finishUpdate;
            foreach (DockStyle side in Sides)
                reBars.Add(side, new WFCReBar { Dock = side, BandDragStarting = StartBandDrag });
            Application.AddMessageFilter(this);
        }

        /// <summary>Occurs when the bars or their visibility change while the customize dialog is open.</summary>
        public event EventHandler? BarsChanged;

        public IReadOnlyList<WFCBarEntry> Entries => entries;

        /// <summary>Gets or sets the dockable panes, which are saved and listed with the bars.</summary>
        public WFCPaneManager? Panes { get; set; }

        public bool AllowCustomization { get; set; } = true;

        public bool Locked
        {
            get => reBars[DockStyle.Top].Locked;
            set
            {
                foreach (WFCReBar reBar in reBars.Values)
                    reBar.Locked = value;
            }
        }

        public bool ShowToolTips
        {
            get => showToolTips;
            set
            {
                if (showToolTips == value)
                    return;
                showToolTips = value;
                foreach (WFCBarEntry entry in entries)
                {
                    if (entry.ToolBar is { } toolBar)
                        toolBar.ToolBarCtrl.ShowItemToolTips = value;
                }
            }
        }

        public WFCReBar GetReBar(DockStyle side) => reBars.TryGetValue(side, out WFCReBar? reBar)
            ? reBar
            : throw new ArgumentException("A bar can only be docked to a single side.", nameof(side));

        #region Docking

        /// <summary>Adds the bar to the frame if necessary and docks it in a new row.</summary>
        public WFCReBarBand Dock(WFCToolBar toolBar, DockStyle side) => Dock(GetOrAdd(toolBar), side);

        public WFCReBarBand Dock(Control control, string title, DockStyle side)
        {
            _ = GetReBar(side);
            WFCBarEntry entry = entries.Find(candidate => candidate.Band.Child == control)
                ?? Add(new WFCReBarBand(control, null), title, title);
            return Dock(entry, side);
        }

        /// <summary>Docks a toolbar in the same row as another one.</summary>
        public WFCReBarBand DockAfter(WFCToolBar toolBar, WFCToolBar previous)
        {
            if (toolBar == previous)
                throw new ArgumentException("A toolbar cannot be docked after itself.", nameof(previous));
            if (Find(previous)?.Band is not { ReBar: { } reBar } previousBand)
                throw new ArgumentException("The other toolbar is not docked in this frame.", nameof(previous));

            WFCBarEntry entry = GetOrAdd(toolBar);
            Undock(entry);
            entry.Band.Break = false;
            entry.Band.Length = 0;
            reBar.InsertBand(reBar.Bands.ToList().IndexOf(previousBand) + 1, entry.Band);
            Added(entry);
            return entry.Band;
        }

        /// <summary>Removes a toolbar from the frame without disposing it.</summary>
        public void Remove(WFCToolBar toolBar)
        {
            if (Find(toolBar) is not { } entry)
                return;
            Undock(entry);
            toolBar.ToolBarCtrl.Parent?.Controls.Remove(toolBar.ToolBarCtrl);
            entries.Remove(entry);
            defaultState?.Bars.RemoveAll(bar => bar.Name == entry.Name);
            toolBar.DockManager = null;
        }

        /// <summary>Removes a toolbar, and remembers its layout in case the application adds it again.</summary>
        public void Forget(WFCToolBar toolBar)
        {
            if (Find(toolBar) is not { } entry)
                return;
            if (defaultState is not null)
            {
                savedState ??= new WFCDockState { PaneGroups = new() };
                savedState.Bars.RemoveAll(bar => bar.Name == entry.Name);
                savedState.Bars.Add(Capture(entry));
            }
            Remove(toolBar);
            BarsChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Float(WFCToolBar toolBar, Point location)
        {
            WFCBarEntry entry = GetOrAdd(toolBar);
            Float(entry, location, 0);
            Added(entry);
        }

        public void Show(WFCToolBar toolBar, bool show)
        {
            if (Find(toolBar) is { } entry)
            {
                entry.Band.Visible = show;
                BarsChanged?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                toolBar.ToolBarCtrl.Visible = show;
            }
        }

        /// <summary>Shows floating windows that had to wait for the frame.</summary>
        public void FrameShown()
        {
            foreach (WFCBarEntry entry in entries.Where(entry => entry.Band.Visible))
                entry.Band.MiniFrame?.ShowBar(true);
            Panes?.FrameShown();
        }

        private WFCReBarBand Dock(WFCBarEntry entry, DockStyle side)
        {
            WFCReBar reBar = GetReBar(side);
            Undock(entry);
            entry.Band.Break = true;
            entry.Band.Length = 0;
            reBar.InsertBand(reBar.Bands.Count, entry.Band);
            Added(entry);
            return entry.Band;
        }

        private WFCBarEntry? Find(WFCToolBar toolBar) => entries.Find(entry => entry.ToolBar == toolBar);

        private WFCBarEntry GetOrAdd(WFCToolBar toolBar)
        {
            if (Find(toolBar) is { } existing)
                return existing;
            WFCBarEntry entry = Add(new WFCReBarBand(toolBar.ToolBarCtrl, toolBar),
                toolBar.Name.Length > 0 ? toolBar.Name : toolBar.Title, "Toolbar");
            Attach(toolBar, entry);
            return entry;
        }

        private WFCBarEntry Add(WFCReBarBand band, string name, string title, WFCToolBoxPane? pane = null)
        {
            if (name.Length == 0)
                name = title.Length > 0 ? title : "Bar";
            string uniqueName = name;
            for (int i = 2; entries.Exists(entry => entry.Name == uniqueName); i++)
                uniqueName = $"{name} {i}";
            WFCBarEntry entry = new(uniqueName, title, band) { ToolBoxPane = pane };
            entries.Add(entry);
            return entry;
        }

        private void Attach(WFCToolBar toolBar, WFCBarEntry entry)
        {
            toolBar.DockManager = this;
            if (!showToolTips)
                toolBar.ToolBarCtrl.ShowItemToolTips = false;
            toolBar.ToolBarCtrl.DropDown += (_, e) =>
            {
                if (FindSource(entry, e.CommandId) is { } source && source != entry)
                    source.ToolBar!.ToolBarCtrl.RaiseDropDown(e);
            };
        }

        /// <summary>Restores the saved layout of a bar that the application adds after the frame has loaded.</summary>
        private void Added(WFCBarEntry entry)
        {
            if (defaultState is null || entry.DefaultPlacement is not null)
                return;
            RecordDefaults(entry);
            entry.DefaultPlacement = Capture(entry);
            defaultState.Bars.Add(entry.DefaultPlacement);
            if (savedState?.Bars.Find(bar => bar.Name == entry.Name) is not { } saved)
                return;
            WFCDockState state = Capture();
            int index = state.Bars.FindIndex(bar => bar.Name == entry.Name);
            state.Bars[index] = saved;
            Apply(state);
        }

        private void Undock(WFCBarEntry entry)
        {
            WFCReBarBand band = entry.Band;
            if (band.ReBar is { } reBar)
            {
                entry.LastSide = reBar.Dock;
                entry.LastIndex = reBar.Bands.ToList().IndexOf(band);
                entry.LastBreak = band.Break;
                reBar.DetachBand(band);
            }
            else if (band.MiniFrame is { } miniFrame)
            {
                entry.FloatLocation = miniFrame.Location;
                band.MiniFrame = null;
                miniFrame.Release();
            }
            else if (band.Pane is { } pane)
            {
                bool visible = band.Visible;
                band.Pane = null;
                band.Visible = visible;
                pane.Detach();
                pane.ShowPane(false);
                band.Child.Visible = visible;
                // The application or a saved layout shows it as a toolbar again.
                ApplyToolBoxLayout(entry, WFCToolBoxLayout.TwoColumns);
            }
        }

        private void Float(WFCBarEntry entry, Point location, int width)
        {
            WFCReBarBand band = entry.Band;
            if (band.MiniFrame is null)
            {
                Undock(entry);
                WFCMiniFrame miniFrame = new(frame, band, entry.Title, StartBandDrag, DockAgain);
                band.MiniFrame = miniFrame;
                miniFrame.Fit(width);
                miniFrame.Location = location;
                miniFrame.ShowBar(band.Visible);
            }
            else
            {
                band.MiniFrame.Location = location;
            }
            entry.FloatLocation = location;
        }

        private void DockAgain(WFCReBarBand band) => DockAgain(entries.Find(candidate => candidate.Band == band)!);

        private void DockAgain(WFCBarEntry entry)
        {
            WFCReBarBand band = entry.Band;
            WFCReBar reBar = reBars[entry.LastSide];
            Undock(entry);
            int index = Math.Min(entry.LastIndex, reBar.Bands.Count);
            band.Break = entry.LastBreak;
            reBar.InsertBand(index, band);
        }

        private void StartBandDrag(WFCReBarBand band, Point start)
        {
            WFCBarEntry entry = entries.Find(candidate => candidate.Band == band)!;
            WFCDockState original = Capture();
            int grabOffset = band.ReBar is { } reBar
                ? reBar.IsVertical
                    ? reBar.PointToClient(start).Y - band.Bounds.Y
                    : reBar.PointToClient(start).X - band.Bounds.X
                : start.X - band.MiniFrame!.Left;

            // The top rebar never moves, unlike the window that shows the band.
            WFCMouseDrag.Start(reBars[DockStyle.Top], DragTo, completed =>
            {
                if (!completed)
                    Apply(original);
            });

            void DragTo(Point point)
            {
                // As in MFC, Ctrl prevents docking.
                WFCReBar? target = null;
                if (!Locked && !Control.ModifierKeys.HasFlag(Keys.Control))
                {
                    target = reBars.Values
                        .Where(candidate => band.CanDockAt(candidate.Dock) && candidate.GetDockZone().Contains(point))
                        .OrderByDescending(candidate => candidate == band.ReBar)
                        .FirstOrDefault();
                }
                if (target is not null)
                {
                    if (band.ReBar != target)
                    {
                        // The length was measured in the old direction or window.
                        Undock(entry);
                        band.Length = 0;
                    }
                    target.DragBand(band, point, grabOffset);
                }
                else if (band.AllowFloating)
                {
                    Float(entry, FloatLocation(point), 0);
                }
            }

            Point FloatLocation(Point point)
            {
                int width = band.MiniFrame?.Width ?? band.Bounds.Width;
                return new Point(point.X - Math.Clamp(grabOffset, 0, Math.Max(0, Math.Min(width, 200) - 30)),
                    point.Y - WFCPlatform.ToolWindowCaptionHeight / 2 - SystemInformation.FrameBorderSize.Height);
            }
        }

        #endregion

        #region Toolbox

        /// <summary>Adds a toolbox with its default layout at the left side.</summary>
        public WFCBarEntry AddToolBox(WFCToolBar toolBar, WFCToolBoxPane pane)
        {
            WFCBarEntry entry = Add(new WFCReBarBand(toolBar.ToolBarCtrl, toolBar), toolBar.Name, toolBar.Title, pane);
            Attach(toolBar, entry);
            entry.DefaultButtons = new List<string>();
            ApplyToolBoxLayout(entry, WFCToolBoxLayout.TwoColumns);
            Dock(entry, DockStyle.Left);
            return entry;
        }

        /// <param name="side">The new side of a toolbar, or none to keep it where it is.</param>
        public void SetToolBoxLayout(WFCBarEntry entry, WFCToolBoxLayout layout, DockStyle side)
        {
            Point? floating = entry.Band.MiniFrame?.Location;
            Undock(entry);
            ApplyToolBoxLayout(entry, layout);
            if (layout == WFCToolBoxLayout.List)
            {
                ShowInPane(entry);
            }
            else if (floating is { } location && side == DockStyle.None)
            {
                Float(entry, location, 0);
            }
            else
            {
                if (side != DockStyle.None && side != entry.LastSide)
                {
                    entry.LastSide = side;
                    entry.LastIndex = int.MaxValue;
                    entry.LastBreak = true;
                }
                entry.Band.Length = 0;
                DockAgain(entry);
            }
            BarsChanged?.Invoke(this, EventArgs.Empty);
        }

        private static void ApplyToolBoxLayout(WFCBarEntry entry, WFCToolBoxLayout layout)
        {
            entry.ToolBoxLayout = layout;
            entry.ToolBar!.ToolBarCtrl.GridColumns = layout switch
            {
                WFCToolBoxLayout.TwoColumns => 2,
                WFCToolBoxLayout.List => 1,
                _ => 0
            };
        }

        private static void ShowInPane(WFCBarEntry entry)
        {
            bool visible = entry.Band.Visible;
            entry.ToolBoxPane!.Attach(entry.ToolBar!.ToolBarCtrl);
            entry.ToolBoxPane.ShowPane(visible);
            entry.Band.Pane = entry.ToolBoxPane;
        }

        /// <summary>Makes a button available that the toolbox can show.</summary>
        public void DefineButton(WFCBarEntry entry, WFCToolBarButton button, string? category)
        {
            string key = KeyOf(button.CommandId);
            entry.Definitions[key] = new WFCCommandDefinition
            {
                Key = key,
                Category = category is null ? entry.Title : $"{entry.Title}: {category}",
                Button = button
            };
        }

        /// <summary>Shows another set of tools, with the changes that the user made to it.</summary>
        /// <param name="entry">The toolbox.</param>
        /// <param name="name">The name of the set.</param>
        /// <param name="buttons">The buttons of the application, where null is a separator.</param>
        public void SwitchButtons(WFCBarEntry entry, string name, IEnumerable<WFCToolBarButton?> buttons)
        {
            entry.ToolSets = CaptureToolSets(entry);
            entry.ToolSet = name;
            entry.DefaultButtons = new List<string>();
            WFCToolBarCtrl ctrl = entry.ToolBar!.ToolBarCtrl;
            ctrl.SuspendLayout();
            try
            {
                // Tools of two sets can have the same identifier but different images, so no button is used again.
                SetButtons(entry, []);
                foreach (WFCToolBarButton? button in buttons)
                {
                    string key = button is null ? WFCToolBarCtrl.SeparatorKey : KeyOf(button.CommandId);
                    if (button is not null)
                    {
                        entry.Definitions[key] = new WFCCommandDefinition
                        {
                            Key = key,
                            Category = entry.Definitions.GetValueOrDefault(key)?.Category ?? entry.Title,
                            Button = button
                        };
                    }
                    entry.DefaultButtons.Add(key);
                }
                RestoreToolSet(entry);
            }
            finally
            {
                ctrl.ResumeLayout();
            }
        }

        private void RestoreToolSet(WFCBarEntry entry)
        {
            List<string>? changed = entry.ToolSets.GetValueOrDefault(entry.ToolSet);
            SetButtons(entry, changed?.Where(key => key is not null) ?? entry.DefaultButtons!);
            entry.Customized = changed is not null;
        }

        private static Dictionary<string, List<string>> CaptureToolSets(WFCBarEntry entry)
        {
            Dictionary<string, List<string>> sets = new(entry.ToolSets);
            if (entry.Customized)
                sets[entry.ToolSet] = GetButtons(entry.ToolBar!);
            else
                sets.Remove(entry.ToolSet);
            return sets;
        }

        /// <summary>Fills the menu of the toolbox.</summary>
        public void FillToolBoxMenu(ToolStripItemCollection items, WFCBarEntry entry)
        {
            ClearMenu(items);
            AddLayoutItems(items, entry);
            items.Add(new ToolStripSeparator());
            items.Add(new ToolStripMenuItem("Hide", null, (_, _) => Show(entry.ToolBar!, false)));
            if (AllowCustomization)
                items.Add(new ToolStripMenuItem("Customize...", null, (_, _) => ShowCustomizeDialog()));
        }

        private void AddLayoutItems(ToolStripItemCollection items, WFCBarEntry entry)
        {
            bool vertical = entry.Band.ReBar?.IsVertical == true;
            Add("Two Columns", WFCToolBoxLayout.TwoColumns, DockStyle.None, true);
            Add("List", WFCToolBoxLayout.List, DockStyle.None, true);
            Add("Horizontal Toolbar", WFCToolBoxLayout.SingleRow, DockStyle.Top, !vertical);
            Add("Vertical Toolbar", WFCToolBoxLayout.SingleRow, DockStyle.Left, vertical);

            void Add(string text, WFCToolBoxLayout layout, DockStyle side, bool sameSide)
            {
                bool current = entry.ToolBoxLayout == layout && sameSide;
                ToolStripMenuItem item = new(text) { Checked = current };
                item.Click += (_, _) =>
                {
                    if (!current)
                        SetToolBoxLayout(entry, layout, side);
                };
                items.Add(item);
            }
        }

        private static void ClearMenu(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items.Cast<ToolStripItem>().ToArray())
            {
                items.Remove(item);
                item.Dispose();
            }
        }

        #endregion

        #region Commands

        /// <summary>Adds commands that the user can place on toolbars.</summary>
        public void AddCommands(string category, IEnumerable<WFCToolBarButton> buttons)
        {
            foreach (WFCToolBarButton button in buttons.Where(button => button.CommandId != 0))
            {
                string key = KeyOf(button.CommandId);
                if (!frameCommands.Exists(definition => definition.Key == key))
                    frameCommands.Add(new WFCCommandDefinition { Key = key, Category = category, Button = button });
            }
        }

        /// <summary>Gets each command once.</summary>
        public IReadOnlyList<WFCCommandDefinition> GetCommands() => frameCommands
            .Concat(entries.Where(entry => !entry.IsUserDefined).SelectMany(entry => entry.Definitions.Values)
                .Where(definition => definition.Button.CommandId != 0 || definition.Item is not null))
            .DistinctBy(definition => definition.Key)
            .ToList();

        /// <summary>Sends a command to the toolbar that defines it, and then to the frame.</summary>
        public void RouteCommand(WFCToolBar toolBar, WFCToolBarCommandEventArgs e)
        {
            (FindSource(Find(toolBar), e.CommandId)?.ToolBar ?? toolBar).RaiseCommand(e);
            if (!e.Handled)
                command(e);
        }

        /// <summary>Updates a button from the frame, and then from the toolbar that defines it.</summary>
        public void RouteUpdate(WFCToolBar toolBar, WFCToolBarUpdateEventArgs e)
        {
            WFCToolBar source = FindSource(Find(toolBar), e.CommandId)?.ToolBar ?? toolBar;
            updateCommand(e);
            source.RaiseUpdateCommandUI(e);
            finishUpdate(e, toolBar.ToolBarCtrl.GetData(e.Item).Command is not null && !source.HasCommandHandlers);
        }

        private static string KeyOf(int commandId) =>
            commandId.ToString(System.Globalization.CultureInfo.InvariantCulture);

        private WFCBarEntry? FindSource(WFCBarEntry? entry, int commandId)
        {
            string key = KeyOf(commandId);
            // Until the defaults are recorded, a toolbar only has its own buttons.
            if (entry is null || entry.DefaultButtons is null || entry.Definitions.ContainsKey(key))
                return entry;
            return entries.Find(candidate => candidate.Definitions.ContainsKey(key));
        }

        private WFCCommandDefinition? FindDefinition(WFCBarEntry entry, string key) =>
            entry.Definitions.GetValueOrDefault(key)
            ?? frameCommands.Find(definition => definition.Key == key)
            ?? entries.Select(candidate => candidate.Definitions.GetValueOrDefault(key))
                .FirstOrDefault(definition => definition is not null);

        /// <summary>Remembers the application's buttons, so that they can be restored and used on other toolbars.</summary>
        private static void RecordDefaults(WFCBarEntry entry)
        {
            if (entry.DefaultButtons is not null || entry.ToolBar is not { } toolBar)
                return;
            WFCToolBarCtrl ctrl = toolBar.ToolBarCtrl;
            entry.DefaultButtons = new List<string>();
            for (int i = 0; i < ctrl.Items.Count; i++)
            {
                ToolStripItem item = (ToolStripItem)ctrl.Items[i];
                if (item is not ToolStripSeparator)
                {
                    WFCToolBarCtrl.ButtonData data = ctrl.GetData(item);
                    if (data.CommandId == 0 || entry.Definitions.ContainsKey(KeyOf(data.CommandId)))
                        data.Key = $"{entry.Name}#{i}";
                    bool canCopy = WFCToolBarCtrl.CanCopy(item);
                    string key = ctrl.GetKey(item);
                    entry.Definitions.Add(key, new WFCCommandDefinition
                    {
                        Key = key,
                        Category = entry.Title,
                        Button = ctrl.GetPortableButton(i),
                        Item = canCopy ? null : item,
                        ItemData = canCopy ? null : data
                    });
                }
                entry.DefaultButtons.Add(ctrl.GetKey(item));
            }
        }

        private static List<string> GetButtons(WFCToolBar toolBar) =>
            toolBar.ToolBarCtrl.Items.Cast<ToolStripItem>().Select(toolBar.ToolBarCtrl.GetKey).ToList();

        private void SetButtons(WFCBarEntry entry, IEnumerable<string> keys)
        {
            WFCToolBarCtrl ctrl = entry.ToolBar!.ToolBarCtrl;
            ctrl.SuspendLayout();
            try
            {
                List<(string Key, ToolStripItem Item, WFCToolBarCtrl.ButtonData Data)> old = new();
                foreach (ToolStripItem item in ctrl.Items.Cast<ToolStripItem>().ToArray())
                    old.Add((ctrl.GetKey(item), item, ctrl.Detach(item)));

                foreach (string key in keys)
                {
                    int index = old.FindIndex(button => button.Key == key);
                    if (index >= 0)
                    {
                        ctrl.Attach(ctrl.Items.Count, old[index].Item, old[index].Data);
                        old.RemoveAt(index);
                    }
                    else
                    {
                        InsertNew(entry, ctrl.Items.Count, key);
                    }
                }

                foreach ((_, ToolStripItem item, _) in old)
                    DisposeUnlessUnique(item);
            }
            finally
            {
                ctrl.ResumeLayout();
            }
        }

        private void InsertNew(WFCBarEntry entry, int index, string key)
        {
            WFCToolBarCtrl ctrl = entry.ToolBar!.ToolBarCtrl;
            if (key == WFCToolBarCtrl.SeparatorKey)
            {
                ctrl.InsertButton(index, WFCToolBarButton.Separator());
            }
            else if (FindDefinition(entry, key) is { } definition)
            {
                if (definition.Item is { } item)
                {
                    int oldIndex = ctrl.Items.IndexOf(item);
                    (item.Owner as WFCToolBarCtrl)?.Detach(item);
                    ctrl.Attach(oldIndex >= 0 && oldIndex < index ? index - 1 : index, item, definition.ItemData!);
                }
                else
                {
                    ctrl.InsertButton(index, definition.Button);
                    if (key != KeyOf(definition.Button.CommandId))
                        ctrl.GetData((ToolStripItem)ctrl.Items[index]).Key = key;
                }
            }
        }

        private void DisposeUnlessUnique(ToolStripItem item)
        {
            if (!entries.Exists(entry => entry.Definitions.Values.Any(definition => definition.Item == item)))
                item.Dispose();
        }

        #endregion

        #region Customization

        public bool IsCustomizing => dialog is not null;

        public void ShowCustomizeDialog()
        {
            if (dialog is not null)
            {
                dialog.Activate();
                return;
            }
            dialog = new WFCCustomizeDialog(this);
            dialog.FormClosed += (_, _) => dialog = null;
            // The toolbars must stay visible as targets for dragged commands.
            Rectangle area = Screen.FromControl(frame)!.WorkingArea;
            int top = frame.RectangleToScreen(new Rectangle(0, reBars[DockStyle.Top].Bottom, 1, 1)).Y + dialog.LogicalToDeviceUnits(40);
            dialog.Location = new Point(
                Math.Clamp(frame.Left + (frame.Width - dialog.Width) / 2, area.Left, Math.Max(area.Left, area.Right - dialog.Width)),
                Math.Clamp(top, area.Top, Math.Max(area.Top, area.Bottom - dialog.Height)));
            dialog.Show(frame);
        }

        /// <summary>Fills a menu with the bars and the customization commands.</summary>
        public void FillMenu(ToolStripItemCollection items)
        {
            ClearMenu(items);
            foreach (WFCBarEntry entry in entries)
            {
                ToolStripMenuItem item = new(entry.Title.Replace("&", "&&")) { Checked = entry.Band.Visible };
                item.Click += (_, _) =>
                {
                    entry.Band.Visible = !entry.Band.Visible;
                    BarsChanged?.Invoke(this, EventArgs.Empty);
                };
                items.Add(item);
            }
            if (entries.Count > 0)
                items.Add(new ToolStripSeparator());
            // As in the MFC menu of toolbars and docking windows.
            if (Panes is { } panes && panes.Panes.Any(pane => pane is not WFCToolBoxPane))
            {
                panes.AddMenuItems(items);
                items.Add(new ToolStripSeparator());
            }
            foreach (WFCBarEntry entry in entries.Where(entry => entry.ToolBoxLayout is not null))
            {
                ToolStripMenuItem layoutItem = new($"{entry.Title.Replace("&", "&&")} Layout");
                AddLayoutItems(layoutItem.DropDownItems, entry);
                items.Add(layoutItem);
            }
            ToolStripMenuItem lockItem = new("Lock the Toolbars") { Checked = Locked };
            lockItem.Click += (_, _) => Locked = !Locked;
            items.Add(lockItem);
            if (AllowCustomization)
                items.Add(new ToolStripMenuItem("Customize...", null, (_, _) => ShowCustomizeDialog()));
        }

        public WFCBarEntry CreateUserToolBar(string title)
        {
            WFCBarEntry entry = AddUserToolBar($"User-{Guid.NewGuid():N}", title);
            Dock(entry, DockStyle.Top);
            BarsChanged?.Invoke(this, EventArgs.Empty);
            return entry;
        }

        public void RenameUserToolBar(WFCBarEntry entry, string title)
        {
            entry.ToolBar!.Title = title;
            if (entry.Band.MiniFrame is { } miniFrame)
                miniFrame.Text = title;
            BarsChanged?.Invoke(this, EventArgs.Empty);
        }

        public void DeleteUserToolBar(WFCBarEntry entry)
        {
            RemoveUserToolBar(entry);
            BarsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Restores the application's buttons of a toolbar.</summary>
        public void ResetButtons(WFCBarEntry entry)
        {
            if (entry.DefaultButtons is not { } buttons)
                return;
            SetButtons(entry, buttons);
            entry.Customized = false;
        }

        /// <summary>Restores the application's toolbars and their positions, and deletes the user's toolbars.</summary>
        public void ResetAll()
        {
            if (defaultState is not null)
                Apply(defaultState);
            BarsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Drags a command from the customize dialog to a toolbar.</summary>
        public void StartCommandDrag(WFCCommandDefinition definition) =>
            StartButtonDrag((target, index) => PlaceCommand(target, index, definition), null);

        internal void PlaceCommand(WFCBarEntry target, int index, WFCCommandDefinition definition)
        {
            foreach (WFCBarEntry owner in entries.Where(entry => definition.Item is { } item && item.Owner == entry.Band.Child))
                owner.Customized = true;
            InsertNew(target, index, definition.Key);
            target.Customized = true;
        }

        internal void MoveButton(WFCBarEntry source, ToolStripItem item, WFCBarEntry target, int index, bool copy)
        {
            WFCToolBarCtrl ctrl = source.ToolBar!.ToolBarCtrl;
            int oldIndex = ctrl.Items.IndexOf(item);
            if (copy && WFCToolBarCtrl.CanCopy(item))
            {
                InsertNew(target, index, ctrl.GetKey(item));
            }
            else if (source == target)
            {
                if (index == oldIndex || index == oldIndex + 1)
                    return;
                ctrl.MoveButton(oldIndex, index > oldIndex ? index - 1 : index);
            }
            else
            {
                InsertNew(target, index, ctrl.GetKey(item));
                source.Customized = true;
                if (item.Owner == ctrl)
                    ctrl.DeleteButton(oldIndex);
            }
            target.Customized = true;
        }

        internal void RemoveButton(WFCBarEntry entry, ToolStripItem item)
        {
            entry.ToolBar!.ToolBarCtrl.Detach(item);
            DisposeUnlessUnique(item);
            entry.Customized = true;
        }

        private void StartButtonDrag(Action<WFCBarEntry, int> drop, Action? remove)
        {
            WFCToolBarCtrl? marked = null;
            WFCMouseDrag.Start(reBars[DockStyle.Top], point =>
            {
                WFCToolBarCtrl? ctrl = FindDropTarget(point, out int index)?.ToolBar!.ToolBarCtrl;
                if (marked is not null && marked != ctrl)
                    marked.InsertionMark = -1;
                marked = ctrl;
                if (ctrl is not null)
                    ctrl.InsertionMark = index;
                Cursor.Current = ctrl is not null ? Cursors.Hand : Cursors.No;
            }, completed =>
            {
                if (marked is not null)
                    marked.InsertionMark = -1;
                Cursor.Current = Cursors.Default;
                if (!completed)
                    return;
                if (FindDropTarget(Cursor.Position, out int index) is { } target)
                    drop(target, index);
                else
                    remove?.Invoke();
            });
        }

        private WFCBarEntry? FindDropTarget(Point point, out int index)
        {
            index = -1;
            if (dialog is not null && dialog.Bounds.Contains(point))
                return null;
            foreach (WFCBarEntry entry in entries
                .Where(entry => entry.ToolBar is not null && entry.Band.Visible)
                .OrderByDescending(entry => entry.Band.IsFloating))
            {
                WFCReBarBand band = entry.Band;
                bool hit = band.MiniFrame is { } miniFrame ? miniFrame.Bounds.Contains(point)
                    : band.Pane is { } pane ? pane.Visible && pane.RectangleToScreen(pane.ClientRectangle).Contains(point)
                    : band.ReBar is { } reBar && band.Bounds.Contains(reBar.PointToClient(point));
                if (!hit)
                    continue;
                index = GetInsertionIndex(entry.ToolBar!.ToolBarCtrl, point);
                return entry;
            }
            return null;
        }

        private static int GetInsertionIndex(WFCToolBarCtrl ctrl, Point screenPoint)
        {
            Point point = ctrl.PointToClient(screenPoint);
            int end = 0;
            for (int i = 0; i < ctrl.Items.Count; i++)
            {
                ToolStripItem item = (ToolStripItem)ctrl.Items[i];
                if (!WFCToolBarCtrl.IsOnToolBar(item))
                    continue;
                Rectangle bounds = item.Bounds;
                bool before = ctrl.LayoutStyle switch
                {
                    _ when ctrl.GridColumns == 1 => point.Y < bounds.Y + bounds.Height / 2,
                    ToolStripLayoutStyle.VerticalStackWithOverflow => point.Y < bounds.Y + bounds.Height / 2,
                    ToolStripLayoutStyle.Flow => point.Y < bounds.Y ||
                        (point.Y < bounds.Bottom && point.X < bounds.X + bounds.Width / 2),
                    _ => point.X < bounds.X + bounds.Width / 2
                };
                if (before)
                    return i;
                end = i + 1;
            }
            return end;
        }

        /// <summary>
        /// Makes clicks on toolbars edit them instead of choosing commands while the customize dialog is open. As in
        /// MFC, buttons can also be dragged with Alt at any time.
        /// </summary>
        public bool PreFilterMessage(ref Message m)
        {
            const int WM_LBUTTONDOWN = 0x0201;
            const int WM_LBUTTONDBLCLK = 0x0203;
            const int WM_RBUTTONDOWN = 0x0204;
            const int WM_RBUTTONUP = 0x0205;

            if (frame.Site is { DesignMode: true })
                return false;
            bool left = m.Msg is WM_LBUTTONDOWN or WM_LBUTTONDBLCLK;
            bool right = m.Msg is WM_RBUTTONDOWN or WM_RBUTTONUP;
            if (!left && !(right && IsCustomizing))
                return false;
            if (!IsCustomizing && !(AllowCustomization && Control.ModifierKeys.HasFlag(Keys.Alt)))
                return false;

            // A hosted control such as a combo box has its own windows inside the toolbar.
            Control? control = Control.FromChildHandle(m.HWnd);
            while (control is not null and not WFCToolBarCtrl)
                control = control.Parent;
            if (control is not WFCToolBarCtrl ctrl || entries.Find(candidate => candidate.Band.Child == ctrl) is not { } entry)
                return false;

            Point point = ctrl.PointToClient(Cursor.Position);
            if (ctrl.Items.Cast<ToolStripItem>()
                .FirstOrDefault(item => WFCToolBarCtrl.IsOnToolBar(item) && item.Bounds.Contains(point)) is not { } target)
                return IsCustomizing && left;

            if (left)
                StartButtonDrag(
                    (bar, index) => MoveButton(entry, target, bar, index, Control.ModifierKeys.HasFlag(Keys.Control)),
                    () => RemoveButton(entry, target));
            else if (m.Msg == WM_RBUTTONUP)
                ShowButtonMenu(entry, target, point);
            return true;
        }

        private void ShowButtonMenu(WFCBarEntry entry, ToolStripItem item, Point point)
        {
            WFCToolBarCtrl ctrl = entry.ToolBar!.ToolBarCtrl;
            int index = ctrl.Items.IndexOf(item);
            ContextMenuStrip menu = new();
            WFCPopupMenu.EnableAnimation(menu);
            menu.Items.Add("Delete", null, (_, _) => RemoveButton(entry, item));
            if (item is not ToolStripSeparator && index > 0)
            {
                bool startsGroup = ctrl.Items[index - 1] is ToolStripSeparator;
                ToolStripMenuItem group = new("Begin a Group") { Checked = startsGroup };
                group.Click += (_, _) =>
                {
                    if (startsGroup)
                        ctrl.DeleteButton(index - 1);
                    else
                        ctrl.InsertButton(index, WFCToolBarButton.Separator());
                    entry.Customized = true;
                };
                menu.Items.Add(group);
            }
            // The click is raised after the menu closes, so it cannot be disposed immediately.
            menu.Closed += (_, _) => ctrl.BeginInvoke(menu.Dispose);
            menu.Show(ctrl, point);
        }

        private WFCBarEntry AddUserToolBar(string name, string title)
        {
            WFCToolBar toolBar = new() { Name = name, Title = title };
            WFCBarEntry entry = new(name, title, new WFCReBarBand(toolBar.ToolBarCtrl, toolBar))
            {
                IsUserDefined = true,
                Customized = true,
                DefaultButtons = new List<string>(),
                DefaultPlacement = new WFCBarState { Name = name }
            };
            entries.Add(entry);
            Attach(toolBar, entry);
            return entry;
        }

        private void RemoveUserToolBar(WFCBarEntry entry)
        {
            Undock(entry);
            entry.Band.Child.Parent?.Controls.Remove(entry.Band.Child);
            WFCToolBarCtrl ctrl = entry.ToolBar!.ToolBarCtrl;
            foreach (ToolStripItem item in ctrl.Items.Cast<ToolStripItem>().ToArray())
            {
                ctrl.Detach(item);
                DisposeUnlessUnique(item);
            }
            entries.Remove(entry);
            entry.ToolBar.Dispose();
        }

        #endregion

        #region Saving

        /// <summary>Records the application's layout and then loads the user's layout.</summary>
        public void Initialize(string? path)
        {
            foreach (WFCBarEntry entry in entries)
                RecordDefaults(entry);
            Panes?.RecordDefaults();
            defaultState = Capture();
            foreach (WFCBarEntry entry in entries)
                entry.DefaultPlacement = defaultState.Bars.Find(bar => bar.Name == entry.Name);
            if (path is not null)
                Load(path);
        }

        /// <summary>Loads a layout. Missing and unreadable files are ignored, so that they cannot stop the application.</summary>
        public bool Load(string path)
        {
            WFCDockState? state;
            try
            {
                if (!File.Exists(path))
                    return false;
                state = JsonSerializer.Deserialize<WFCDockState>(File.ReadAllText(path), JsonOptions);
            }
            catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
            {
                return false;
            }
            if (state is not { Version: WFCDockState.CurrentVersion, Bars: not null })
                return false;

            state.Bars = state.Bars.Where(bar => bar is { Name.Length: > 0 }).DistinctBy(bar => bar.Name).ToList();
            savedState = state;
            Apply(state);
            if (Panes is { } panes)
            {
                panes.Loaded(state);
                panes.Apply(state);
                foreach (WFCBarEntry entry in entries.Where(entry => entry.ToolBoxLayout is not null && entry.Band.Pane is null))
                    entry.ToolBoxPane!.ShowPane(false);
            }
            return true;
        }

        /// <summary>Saves the layout.</summary>
        /// <exception cref="IOException">The file cannot be written.</exception>
        /// <exception cref="UnauthorizedAccessException">The file cannot be written.</exception>
        public void Save(string path)
        {
            WFCDockState state = Capture();
            // Keep the layout of bars that the application has not added this time.
            if (savedState is not null)
                state.Bars.AddRange(savedState.Bars.Where(saved =>
                    saved.UserTitle is null && !state.Bars.Exists(bar => bar.Name == saved.Name)));
            if (Panes is { } panes)
            {
                panes.Capture(state);
                panes.KeepSaved(state);
            }
            path = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temporaryPath = $"{path}.{Environment.ProcessId}.tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(state, JsonOptions));
            File.Move(temporaryPath, path, true);
        }

        private WFCDockState Capture()
        {
            WFCDockState state = new()
            {
                Locked = Locked,
                ShowToolTips = ShowToolTips,
                StatusBar = (frame as WFCFrame)?.StatusBar?.VisibleRequested
            };
            state.Bars.AddRange(Sides
                .SelectMany(side => reBars[side].Bands)
                .Select(band => entries.Find(entry => entry.Band == band))
                .Concat(entries.Where(entry => entry.Band.IsFloating || entry.Band.Pane is not null))
                .Where(entry => entry is not null)
                .Select(entry => Capture(entry!)));
            return state;
        }

        private WFCBarState Capture(WFCBarEntry entry)
        {
            WFCReBarBand band = entry.Band;
            Point location = band.MiniFrame?.Location ?? entry.FloatLocation ?? Point.Empty;
            return new WFCBarState
            {
                Name = entry.Name,
                UserTitle = entry.IsUserDefined ? entry.Title : null,
                Visible = band.Visible,
                Floating = band.IsFloating,
                Side = band.ReBar?.Dock ?? entry.LastSide,
                Break = band.ReBar is null ? entry.LastBreak : band.Break,
                Length = band.Length * 96 / frame.DeviceDpi,
                FloatX = location.X,
                FloatY = location.Y,
                FloatWidth = (band.MiniFrame?.ClientSize.Width ?? 0) * 96 / frame.DeviceDpi,
                Buttons = entry.ToolBoxLayout is null && entry.Customized && entry.ToolBar is { } toolBar ? GetButtons(toolBar) : null,
                ToolBoxLayout = entry.ToolBoxLayout,
                ToolSets = entry.ToolBoxLayout is not null && CaptureToolSets(entry) is { Count: > 0 } sets ? sets : null
            };
        }

        private void Apply(WFCDockState state)
        {
            frame.SuspendLayout();
            try
            {
                foreach (WFCBarEntry entry in entries.Where(entry => entry.IsUserDefined &&
                    !state.Bars.Exists(bar => bar.Name == entry.Name)).ToArray())
                    RemoveUserToolBar(entry);
                foreach (WFCBarState bar in state.Bars.Where(bar => bar.UserTitle is not null &&
                    !entries.Exists(entry => entry.Name == bar.Name)))
                    AddUserToolBar(bar.Name, bar.UserTitle!);

                List<(WFCBarEntry Entry, WFCBarState State)> bars = new();
                foreach (WFCBarState bar in state.Bars)
                {
                    if (entries.Find(entry => entry.Name == bar.Name) is { } entry)
                        bars.Add((entry, bar));
                }
                // Bars that are new in this version of the application keep the position it gave them.
                bars.AddRange(entries
                    .Where(entry => !bars.Exists(bar => bar.Entry == entry))
                    .Select(entry => (entry, entry.DefaultPlacement ?? Capture(entry)))
                    .ToArray());

                foreach ((WFCBarEntry entry, WFCBarState bar) in bars)
                    Undock(entry);
                foreach ((WFCBarEntry entry, WFCBarState bar) in bars)
                    Place(entry, bar);

                // Restoring the application's buttons first returns single items such as combo boxes to their toolbars.
                foreach ((WFCBarEntry entry, _) in bars.Where(bar => bar.State.Buttons is null && bar.Entry.Customized))
                    ResetButtons(entry);
                foreach ((WFCBarEntry entry, WFCBarState bar) in bars)
                {
                    if (entry.ToolBoxLayout is not null)
                    {
                        entry.ToolSets = new(bar.ToolSets?.Where(set => set.Value is not null) ?? []);
                        RestoreToolSet(entry);
                        continue;
                    }
                    if (bar.Buttons is null || entry.ToolBar is null)
                        continue;
                    SetButtons(entry, bar.Buttons.Where(key => key is not null));
                    entry.Customized = true;
                }
                Locked = state.Locked;
                ShowToolTips = state.ShowToolTips;
                if (state.StatusBar is { } visible && frame is WFCFrame { StatusBar: { } statusBar })
                    statusBar.Visible = visible;
            }
            finally
            {
                frame.ResumeLayout(true);
            }
        }

        private void Place(WFCBarEntry entry, WFCBarState state)
        {
            WFCReBarBand band = entry.Band;
            DockStyle side = reBars.ContainsKey(state.Side) ? state.Side : DockStyle.Top;
            band.Visible = state.Visible;
            band.Break = state.Break;
            band.Length = (int)Math.Clamp((long)state.Length * frame.DeviceDpi / 96, 0, 32767);
            entry.LastSide = side;
            entry.LastBreak = state.Break;
            entry.LastIndex = int.MaxValue;
            Point location = new(state.FloatX, state.FloatY);
            if (entry.ToolBoxLayout is { } current)
                ApplyToolBoxLayout(entry, state.ToolBoxLayout is { } layout && Enum.IsDefined(layout) ? layout : current);
            if (entry.ToolBoxLayout == WFCToolBoxLayout.List)
            {
                ShowInPane(entry);
            }
            else if (state.Floating)
            {
                int width = (int)Math.Clamp((long)state.FloatWidth * frame.DeviceDpi / 96, 0, 32767);
                Float(entry, KeepOnScreen(location), width);
            }
            else
            {
                reBars[side].InsertBand(reBars[side].Bands.Count, band);
            }
        }

        /// <summary>Moves a saved position into view, because its screen may no longer be connected.</summary>
        internal static Point KeepOnScreen(Point location)
        {
            Rectangle area = Screen.FromPoint(location)!.WorkingArea;
            if (area.IntersectsWith(new Rectangle(location.X + 40, location.Y, 40, 20)))
                return location;
            return new Point(Math.Clamp(location.X, area.Left, Math.Max(area.Left, area.Right - 60)),
                Math.Clamp(location.Y, area.Top, Math.Max(area.Top, area.Bottom - 40)));
        }

        #endregion

        public void Dispose()
        {
            Application.RemoveMessageFilter(this);
            dialog?.Dispose();
            Panes?.Dispose();
            foreach (WFCBarEntry entry in entries)
            {
                foreach (WFCCommandDefinition definition in entry.Definitions.Values)
                    definition.Item?.Dispose();
                entry.ToolBar?.Dispose();
                entry.Band.Child.Dispose();
                entry.Band.MiniFrame?.Dispose();
            }
        }
    }
}
