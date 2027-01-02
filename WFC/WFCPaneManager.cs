// These controls are only created by WFC, never in the designer.
#pragma warning disable WFO1000

#if WINDOWS
using Timer = System.Windows.Forms.Timer;
#else
using Timer = Majorsilence.Forms.Timer;
#endif

namespace DrSounds.WFC
{
    /// <summary>
    /// Docks, floats, combines, and hides the dockable panes of a frame, and saves their layout, like the panes part of
    /// the MFC <c>CDockingManager</c> class.
    /// </summary>
    internal sealed class WFCPaneManager : IDisposable
    {
        /// <summary>Where a dragged group would go.</summary>
        private sealed record DropTarget(Rectangle Preview, DockStyle Side, int Index, WFCPaneGroup? TabGroup,
            WFCPaneGroup? Neighbor);

        private sealed class PreviewWindow : Form
        {
            public PreviewWindow(Form owner)
            {
                Owner = owner;
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                BackColor = SystemColors.Highlight;
                Opacity = 0.35;
            }

            protected override bool ShowWithoutActivation => true;
        }

        /// <summary>The order of the sides in the saved layout. The left and right sides are outside the others.</summary>
        private static readonly DockStyle[] Sides = [DockStyle.Left, DockStyle.Right, DockStyle.Top, DockStyle.Bottom];

        private readonly Form frame;
        private readonly Control dragOwner;
        private readonly Func<Rectangle> dockArea;
        private readonly Func<Keys, bool> shortcut;
        private readonly Dictionary<DockStyle, WFCPaneSite> sites = new();
        private readonly Dictionary<DockStyle, WFCAutoHideBar> bars = new();
        private readonly List<WFCDockablePane> panes = new();
        private readonly List<WFCPaneGroup> floating = new();
        private readonly WFCPaneFlyout flyout = new();
        private readonly Timer flyoutTimer = new() { Interval = 100 };
        private readonly Timer hoverTimer = new() { Interval = 300 };
        private (WFCPaneGroup Group, WFCDockablePane Pane)? hovered;
        private int idleTicks;
        private WFCDockState? defaults;
        private WFCDockState? saved;
        private PreviewWindow? preview;
        private bool disposed;

        /// <param name="frame">The frame.</param>
        /// <param name="dragOwner">A control of the frame that captures the mouse while the user drags a pane.</param>
        /// <param name="dockArea">Gets the area of the frame inside its toolbars, where panes and documents are.</param>
        /// <param name="shortcut">Executes a shortcut of the frame.</param>
        public WFCPaneManager(Form frame, Control dragOwner, Func<Rectangle> dockArea, Func<Keys, bool> shortcut)
        {
            this.frame = frame;
            this.dragOwner = dragOwner;
            this.dockArea = dockArea;
            this.shortcut = shortcut;
            foreach (DockStyle side in Sides)
            {
                WFCPaneSite site = new(side);
                sites.Add(side, site);
                bars.Add(side, new WFCAutoHideBar(this, site));
            }
            flyoutTimer.Tick += FlyoutTimer_Tick;
            hoverTimer.Tick += HoverTimer_Tick;
        }

        /// <summary>Gets the controls that the frame must contain.</summary>
        public IEnumerable<Control> FrameControls => sites.Values.Cast<Control>().Concat(bars.Values);

        public IReadOnlyList<WFCDockablePane> Panes => panes;

        /// <summary>Gets the pane that has the focus.</summary>
        public WFCDockablePane? FocusedPane => panes.Find(pane => pane.IsPaneVisible && pane.ContainsFocus);

        /// <summary>Gets the pane that is open from the side of the frame.</summary>
        public WFCDockablePane? FlyoutPane => flyout.Group?.ActivePane;

        public WFCPaneSite GetSite(DockStyle side) => sites.TryGetValue(side, out WFCPaneSite? site)
            ? site
            : throw new ArgumentException("A pane can only be docked to a single side.", nameof(side));

        public bool ExecuteShortcut(Keys keys) => shortcut(keys);

        #region Docking

        public void Dock(WFCDockablePane pane, DockStyle side)
        {
            WFCPaneSite site = GetSite(side);
            Register(pane);
            Detach(pane);
            WFCPaneGroup group = CreateGroup(pane);
            Size size = pane.DockSize;
            group.Length = site.IsVertical ? size.Height : size.Width;
            if (!site.DockedGroups.Any())
                site.Thickness = Math.Max(site.MinimumPaneSize, site.IsVertical ? size.Width : size.Height);
            site.Insert(int.MaxValue, group);
            Changed(group);
            Added(pane);
        }

        public void DockAfter(WFCDockablePane pane, WFCDockablePane previous)
        {
            if (pane == previous)
                throw new ArgumentException("A pane cannot be docked after itself.", nameof(previous));
            if (previous.Manager != this || previous.Group is not { PaneSite: { } site } previousGroup)
                throw new ArgumentException("The other pane is not docked in this frame.", nameof(previous));
            Register(pane);
            Detach(pane);
            WFCPaneGroup group = CreateGroup(pane);
            group.AutoHide = previousGroup.AutoHide;
            group.AutoHideSize = previousGroup.AutoHideSize;
            // As in MFC, the panes share the space of the other one.
            previousGroup.Length = Math.Max(1, previousGroup.Length / 2);
            group.Length = previousGroup.Length;
            site.Insert(site.Groups.ToList().IndexOf(previousGroup) + 1, group);
            Changed(group);
            Added(pane);
        }

        public void Attach(WFCDockablePane pane, WFCDockablePane target)
        {
            if (pane == target)
                return;
            if (target.Manager != this || target.Group is not { } group)
                throw new ArgumentException("The other pane is not in this frame.", nameof(target));
            Register(pane);
            Detach(pane);
            group.Add(pane);
            Changed(group);
            Added(pane);
        }

        public void Float(WFCDockablePane pane, Rectangle bounds)
        {
            Register(pane);
            Detach(pane);
            WFCPaneGroup group = CreateGroup(pane);
            MakeFloating(group, bounds);
            Changed(group);
            Added(pane);
        }

        public void Show(WFCDockablePane pane, bool show, bool activate)
        {
            pane.IsPaneVisible = show;
            if (pane.Group is not { } group)
                return;
            if (show && activate)
                group.Select(pane);
            Changed(group);
            if (!show)
            {
                if (flyout.Group == group && !group.HasVisiblePanes)
                    HideFlyout();
                return;
            }
            if (!activate)
                return;
            if (group.AutoHide && group.PaneSite is not null)
            {
                ShowFlyout(group, pane, true);
            }
            else
            {
                group.FloatingFrame?.Activate();
                group.FocusActivePane();
            }
        }

        /// <summary>Removes a pane, and remembers its layout in case the application adds it again.</summary>
        public void Forget(WFCDockablePane pane)
        {
            if (pane.Manager != this)
                return;
            if (defaults is not null && pane.Group is { } group)
            {
                saved ??= new WFCDockState();
                saved.PaneGroups ??= new();
                foreach (WFCPaneGroupState state in saved.PaneGroups)
                    state.Panes?.RemoveAll(entry => entry.Name == pane.StateName);
                saved.PaneGroups.RemoveAll(state => state.Panes is null or { Count: 0 });
                saved.PaneGroups.Add(Capture(group, [pane]));
                foreach (WFCPaneGroupState state in defaults.PaneGroups!)
                    state.Panes.RemoveAll(entry => entry.Name == pane.StateName);
                defaults.PaneGroups.RemoveAll(state => state.Panes.Count == 0);
            }
            WFCPaneGroup? previous = pane.Group;
            Detach(pane);
            if (previous is { Panes.Count: > 0 })
                Changed(previous);
            panes.Remove(pane);
            pane.Manager = null;
        }

        public void SetAutoHide(WFCPaneGroup group, bool autoHide)
        {
            if (group.PaneSite is not { } site || group.AutoHide == autoHide)
                return;
            if (flyout.Group == group)
                HideFlyout();
            if (autoHide)
                group.AutoHideSize = site.Thickness;
            group.AutoHide = autoHide;
            Changed(group);
        }

        /// <summary>Floats a docked group, or docks a floating group where it was, like a double-click on the caption.</summary>
        public void ToggleDocking(WFCPaneGroup group)
        {
            if (group.FloatingFrame is not null)
            {
                if (!group.AllowsSide(group.LastSide))
                    return;
                DockGroup(group, group.LastSide, group.LastIndex);
            }
            else if (group.PaneSite is not null && !group.AutoHide && group.CanFloat)
            {
                MakeFloating(group, group.FloatBounds ?? DefaultFloatBounds(group, group.RectangleToScreen(group.ClientRectangle).Location));
            }
            Changed(group);
        }

        /// <summary>Shows changes of a group in its site, its floating window, or the tabs at its side.</summary>
        public void GroupChanged(WFCPaneGroup group)
        {
            if (disposed)
                return;
            if (group.PaneSite is { } site)
            {
                site.UpdateSite();
                bars[site.Dock].UpdateBar();
            }
            group.FloatingFrame?.UpdateFrame();
        }

        /// <summary>Shows floating windows that had to wait for the frame.</summary>
        public void FrameShown()
        {
            foreach (WFCPaneGroup group in floating)
                group.FloatingFrame?.ShowFrame(group.HasVisiblePanes);
        }

        private void Changed(WFCPaneGroup group) => GroupChanged(group);

        private void Register(WFCDockablePane pane)
        {
            ArgumentNullException.ThrowIfNull(pane);
            if (pane.Manager == this)
                return;
            if (pane.Manager is not null)
                throw new ArgumentException("The pane belongs to another frame.", nameof(pane));
            string name = pane.Name.Length > 0 ? pane.Name : pane.Text.Length > 0 ? pane.Text : "Pane";
            string uniqueName = name;
            for (int i = 2; panes.Exists(candidate => candidate.StateName == uniqueName); i++)
                uniqueName = $"{name} {i}";
            pane.StateName = uniqueName;
            pane.Manager = this;
            pane.DockSize = pane.Size;
            // A pane from the designer is a control of the frame.
            pane.Parent?.Controls.Remove(pane);
            panes.Add(pane);
        }

        private WFCPaneGroup CreateGroup(WFCDockablePane pane)
        {
            WFCPaneGroup group = new(this) { Font = frame.Font };
            group.Add(pane);
            return group;
        }

        /// <summary>Removes a pane from its group, and the group if it becomes empty.</summary>
        private void Detach(WFCDockablePane pane)
        {
            if (pane.Group is not { } group)
                return;
            group.Remove(pane);
            if (group.Panes.Count == 0)
                DisposeGroup(group);
        }

        private void DisposeGroup(WFCPaneGroup group)
        {
            Undock(group);
            group.Dispose();
        }

        /// <summary>Takes a group out of its site or floating window, but keeps it.</summary>
        private void Undock(WFCPaneGroup group)
        {
            if (flyout.Group == group)
                HideFlyout();
            if (group.PaneSite is { } site)
            {
                group.LastSide = site.Dock;
                group.LastIndex = site.Groups.ToList().IndexOf(group);
                if (!group.AutoHide && group.Visible)
                    group.DockedSize = group.Size;
                site.Remove(group);
                bars[site.Dock].UpdateBar();
            }
            if (group.FloatingFrame is { } floatingFrame)
            {
                floating.Remove(group);
                group.FloatingFrame = null;
                floatingFrame.Release();
            }
        }

        private void MakeFloating(WFCPaneGroup group, Rectangle bounds)
        {
            Undock(group);
            group.AutoHide = false;
            group.Dock = DockStyle.None;
            WFCPaneFrame floatingFrame = new(frame, this, group);
            group.FloatingFrame = floatingFrame;
            floating.Add(group);
            floatingFrame.Bounds = bounds with { Location = WFCDockManager.KeepOnScreen(bounds.Location) };
            group.FloatBounds = floatingFrame.Bounds;
            floatingFrame.ShowFrame(group.HasVisiblePanes);
        }

        private void DockGroup(WFCPaneGroup group, DockStyle side, int index)
        {
            Size size = group.DockedSize ?? group.Size;
            WFCPaneSite site = sites[side];
            // The index counts the group if it is already in the site.
            int oldIndex = site.Groups.ToList().IndexOf(group);
            if (oldIndex >= 0 && oldIndex < index)
                index--;
            Undock(group);
            if (!site.DockedGroups.Any())
                site.Thickness = DockedThickness(group, site);
            if (group.Length <= 0 || site.DockedGroups.Any())
                group.Length = site.DockedGroups.Any()
                    ? (int)site.DockedGroups.Average(other => Math.Max(1, other.Length))
                    : Math.Max(1, site.IsVertical ? size.Height : size.Width);
            group.AutoHide = false;
            site.Insert(index, group);
        }

        /// <summary>
        /// Gets the thickness of a side where the user docks a group: the size it had when it was docked, but at most a
        /// half of the frame.
        /// </summary>
        private int DockedThickness(WFCPaneGroup group, WFCPaneSite site)
        {
            Size size = group.DockedSize ?? group.Size;
            Rectangle area = dockArea();
            int limit = Math.Max(site.MinimumPaneSize, (site.IsVertical ? area.Width : area.Height) / 2);
            return Math.Clamp(site.IsVertical ? size.Width : size.Height, site.MinimumPaneSize, limit);
        }

        /// <summary>Gets bounds for a floating window with the size that the group has.</summary>
        private Rectangle DefaultFloatBounds(WFCPaneGroup group, Point location)
        {
            Size size = group.Size;
            if (size.Width < 50 || size.Height < 50)
                size = group.ActivePane?.DockSize ?? new Size(200, 200);
            int caption = WFCPlatform.ToolWindowCaptionHeight + 2 * SystemInformation.FrameBorderSize.Height;
            return new Rectangle(location, new Size(Math.Max(size.Width, 100), Math.Max(size.Height, 60) + caption));
        }

        /// <summary>Places a pane that the application adds after the frame has loaded where the user had it.</summary>
        private void Added(WFCDockablePane pane)
        {
            if (defaults is null || defaults.PaneGroups!.Exists(group => group.Panes.Exists(entry => entry.Name == pane.StateName)))
                return;
            defaults.PaneGroups.Add(Capture(pane.Group!, [pane]));
            if (saved?.PaneGroups?.Find(group => group.Panes.Exists(entry => entry.Name == pane.StateName)) is not { } state)
                return;

            WFCPaneState entry = state.Panes.Find(candidate => candidate.Name == pane.StateName)!;
            pane.IsPaneVisible = entry.Visible;
            // Join a pane of the same group that is already in the frame.
            if (state.Panes.Select(other => panes.Find(candidate => candidate != pane && candidate.StateName == other.Name))
                .FirstOrDefault(other => other?.Group is not null) is { Group: { } existing })
            {
                Detach(pane);
                existing.Add(pane, state.Panes.IndexOf(entry));
                if (state.Active == pane.StateName)
                    existing.Select(pane);
                Changed(existing);
                return;
            }
            Detach(pane);
            WFCPaneGroup group = Build(state, [pane]);
            Changed(group);
        }

        #endregion

        #region Menu

        /// <summary>Adds an item for each pane that shows or hides it.</summary>
        public void AddMenuItems(ToolStripItemCollection items)
        {
            // The toolbox is listed with the toolbars.
            foreach (WFCDockablePane pane in panes.Where(pane => pane is not WFCToolBoxPane))
            {
                ToolStripMenuItem item = new(pane.Text.Replace("&", "&&")) { Checked = pane.IsPaneVisible };
                item.Click += (_, _) => Show(pane, !pane.IsPaneVisible, !pane.IsPaneVisible);
                items.Add(item);
            }
        }

        #endregion

        #region Auto hide

        /// <summary>Opens a pane that hides automatically over the documents.</summary>
        public void ShowFlyout(WFCPaneGroup group, WFCDockablePane pane, bool activate)
        {
            if (group.PaneSite is not { } site)
                return;
            hoverTimer.Stop();
            if (flyout.Group != group)
            {
                HideFlyout();
                site.Controls.Remove(group);
                group.InFlyout = true;
                flyout.Open(group, site.Dock);
            }
            group.Select(pane);
            WFCAutoHideBar bar = bars[site.Dock];
            // The window is only in the frame while it is open, in front of everything else.
            if (flyout.Parent is null && bar.Parent is { } parent)
                parent.Controls.Add(flyout);
            flyout.Place(bar.Bounds);
            flyout.Visible = true;
            flyout.BringToFront();
            bar.Invalidate();
            idleTicks = 0;
            flyoutTimer.Start();
            if (activate)
                group.FocusActivePane();
        }

        public void HideFlyout()
        {
            flyoutTimer.Stop();
            WFCPaneGroup? group = flyout.Close();
            flyout.Parent?.Controls.Remove(flyout);
            if (group is null)
                return;
            group.InFlyout = false;
            if (group.PaneSite is { } site)
            {
                site.Controls.Add(group);
                site.UpdateSite();
                bars[site.Dock].Invalidate();
            }
        }

        /// <summary>Opens a pane after the pointer has rested on its tab.</summary>
        public void HoverAutoHide(WFCPaneGroup? group, WFCDockablePane? pane)
        {
            if (group is null || pane is null)
            {
                hovered = null;
                hoverTimer.Stop();
                return;
            }
            if (hovered is { } current && current.Pane == pane)
                return;
            hovered = (group, pane);
            hoverTimer.Stop();
            if (FlyoutPane != pane)
                hoverTimer.Start();
        }

        private void HoverTimer_Tick(object? sender, EventArgs e)
        {
            hoverTimer.Stop();
            if (hovered is not { } item || item.Group.PaneSite is not { } site)
                return;
            if (bars[site.Dock].ItemAt(Cursor.Position)?.Pane == item.Pane)
                ShowFlyout(item.Group, item.Pane, false);
        }

        /// <summary>Closes the open pane when it has neither the focus nor the pointer, as MFC does.</summary>
        private void FlyoutTimer_Tick(object? sender, EventArgs e)
        {
            if (flyout.Group is not { } group || group.PaneSite is not { } site)
            {
                flyoutTimer.Stop();
                return;
            }
            Point point = Cursor.Position;
            if (group.ContainsFocus || flyout.IsResizing || flyout.RectangleToScreen(flyout.ClientRectangle).Contains(point) ||
                bars[site.Dock].ItemAt(point)?.Group == group)
            {
                idleTicks = 0;
                return;
            }
            if (++idleTicks >= 6)
                HideFlyout();
        }

        #endregion

        #region Dragging

        /// <summary>Lets the user drag a group, or one of its tabs, to another place.</summary>
        /// <param name="group">The group.</param>
        /// <param name="tab">The pane whose tab was pressed, or null for the caption.</param>
        /// <param name="start">The screen position where the button was pressed.</param>
        public void StartDrag(WFCPaneGroup group, WFCDockablePane? tab, Point start)
        {
            if (group.AutoHide)
                return;
            WFCDockState original = CaptureState();
            Rectangle startBounds = group.FloatingFrame?.Bounds ?? group.RectangleToScreen(group.ClientRectangle);
            Size floatSize = group.FloatingFrame?.Size ?? group.FloatBounds?.Size ?? DefaultFloatBounds(group, Point.Empty).Size;
            Size offset = new(Math.Clamp(start.X - startBounds.X, 0, Math.Max(0, floatSize.Width - 30)),
                Math.Clamp(start.Y - startBounds.Y, 0, WFCPlatform.ToolWindowCaptionHeight));
            WFCPaneGroup? dragged = null;
            DropTarget? target = null;

            WFCMouseDrag.Start(dragOwner, DragTo, completed =>
            {
                HidePreview();
                if (!completed)
                    Apply(original);
                else if (dragged is not null)
                    Drop(dragged, target, original);
            });

            void DragTo(Point point)
            {
                if (dragged is null)
                {
                    dragged = group;
                    // A tab leaves its group, unless it is the only one.
                    if (tab is { CanFloat: true } && group.VisiblePanes.Skip(1).Any())
                    {
                        Detach(tab);
                        dragged = CreateGroup(tab);
                        dragged.LastSide = group.PaneSite?.Dock ?? group.LastSide;
                        dragged.Length = group.Length;
                        dragged.DockedSize = group.PaneSite is not null ? group.Size : group.DockedSize;
                        Changed(group);
                    }
                    if (dragged.CanFloat && dragged.FloatingFrame is null)
                    {
                        Rectangle bounds = new(point - offset, floatSize);
                        MakeFloating(dragged, bounds);
                        Changed(dragged);
                    }
                }
                if (dragged.FloatingFrame is { } floatingFrame)
                    floatingFrame.Location = point - offset;
                // As in MFC, Ctrl prevents docking.
                target = Control.ModifierKeys.HasFlag(Keys.Control) ? null : FindTarget(point, dragged);
                ShowPreview(target?.Preview);
            }
        }

        private void Drop(WFCPaneGroup dragged, DropTarget? target, WFCDockState original)
        {
            if (target is null)
            {
                // A group that cannot float returns to its place.
                if (dragged.FloatingFrame is null)
                    Apply(original);
                return;
            }
            if (target.TabGroup is { } tabGroup)
            {
                WFCDockablePane? active = dragged.ActivePane;
                foreach (WFCDockablePane pane in dragged.Panes.ToArray())
                {
                    dragged.Remove(pane);
                    tabGroup.Add(pane);
                }
                DisposeGroup(dragged);
                if (active is not null)
                    tabGroup.Select(active);
                Changed(tabGroup);
                tabGroup.FocusActivePane();
                return;
            }
            DockGroup(dragged, target.Side, target.Index);
            if (target.Neighbor is { } neighbor)
            {
                neighbor.Length = Math.Max(1, neighbor.Length / 2);
                dragged.Length = neighbor.Length;
            }
            Changed(dragged);
            dragged.FocusActivePane();
        }

        /// <summary>Finds where a group would go if it were dropped at a screen point.</summary>
        private DropTarget? FindTarget(Point point, WFCPaneGroup dragged)
        {
            // Floating windows are in front of the frame.
            IEnumerable<WFCPaneGroup> candidates = floating.Where(group => group != dragged && group.HasVisiblePanes &&
                    group.FloatingFrame is { Visible: true })
                .Concat(Sides.SelectMany(side => sites[side].DockedGroups).Where(group => group != dragged && group.Visible));
            foreach (WFCPaneGroup group in candidates)
            {
                Rectangle client = group.RectangleToScreen(group.ClientRectangle);
                Rectangle bounds = group.FloatingFrame?.Bounds ?? client;
                if (!bounds.Contains(point))
                    continue;
                if (group.PaneSite is { } groupSite && !dragged.AllowsSide(groupSite.Dock))
                    return null;
                // The caption of a floating window is outside the group.
                if (group.IsInHeader(group.PointToClient(point)) || point.Y < client.Top)
                    return new DropTarget(bounds, DockStyle.None, 0, group, null);
                if (group.PaneSite is not { } site)
                    return null;
                // Before or after the group, along its side.
                bool first = site.IsVertical ? point.Y < bounds.Y + bounds.Height / 2 : point.X < bounds.X + bounds.Width / 2;
                Rectangle half = site.IsVertical
                    ? new Rectangle(bounds.X, first ? bounds.Y : bounds.Y + bounds.Height / 2, bounds.Width, bounds.Height / 2)
                    : new Rectangle(first ? bounds.X : bounds.X + bounds.Width / 2, bounds.Y, bounds.Width / 2, bounds.Height);
                int index = site.Groups.ToList().IndexOf(group) + (first ? 0 : 1);
                return new DropTarget(half, site.Dock, index, null, group);
            }

            Rectangle area = frame.RectangleToScreen(dockArea());
            if (!area.Contains(point))
                return null;
            int edge = dragOwner.LogicalToDeviceUnits(32);
            foreach (DockStyle side in Sides)
            {
                WFCPaneSite site = sites[side];
                // Next to the documents if the side has panes, which are handled above, or else at the edge of the frame.
                Rectangle edges = site.Visible ? site.RectangleToScreen(site.ClientRectangle) : area;
                int distance = side switch
                {
                    DockStyle.Left => site.Visible ? point.X - edges.Right : point.X - area.Left,
                    DockStyle.Right => site.Visible ? edges.Left - point.X : area.Right - point.X,
                    DockStyle.Top => site.Visible ? point.Y - edges.Bottom : point.Y - area.Top,
                    _ => site.Visible ? edges.Top - point.Y : area.Bottom - point.Y
                };
                if (distance < 0 || distance >= edge || !dragged.AllowsSide(side))
                    continue;
                if (site.Visible)
                    return new DropTarget(edges, side, int.MaxValue, null, null);
                int thickness = DockedThickness(dragged, site);
                Rectangle strip = side switch
                {
                    DockStyle.Left => new Rectangle(area.Left, area.Top, thickness, area.Height),
                    DockStyle.Right => new Rectangle(area.Right - thickness, area.Top, thickness, area.Height),
                    DockStyle.Top => new Rectangle(area.Left, area.Top, area.Width, thickness),
                    _ => new Rectangle(area.Left, area.Bottom - thickness, area.Width, thickness)
                };
                return new DropTarget(strip, side, int.MaxValue, null, null);
            }
            return null;
        }

        private void ShowPreview(Rectangle? bounds)
        {
            if (bounds is not { } rectangle)
            {
                HidePreview();
                return;
            }
            preview ??= new PreviewWindow(frame);
            preview.Bounds = rectangle;
            if (!preview.Visible)
                preview.Show();
        }

        private void HidePreview() => preview?.Hide();

        #endregion

        #region Saving

        /// <summary>Records the application's layout, which panes return to when the user resets the layout.</summary>
        public void RecordDefaults() => defaults = CaptureState();

        /// <summary>Remembers a loaded layout for panes that the application adds later.</summary>
        public void Loaded(WFCDockState state) => saved = state;

        /// <summary>Adds the layout of the panes to a saved state.</summary>
        public void Capture(WFCDockState state)
        {
            WFCDockState panesState = CaptureState();
            state.PaneGroups = panesState.PaneGroups;
            state.PaneSites = panesState.PaneSites;
        }

        /// <summary>Adds the panes of a saved state that the application has not added this time.</summary>
        public void KeepSaved(WFCDockState state)
        {
            if (saved?.PaneGroups is null || state.PaneGroups is null)
                return;
            state.PaneGroups.AddRange(saved.PaneGroups
                .Select(group => new WFCPaneGroupState
                {
                    Panes = group.Panes.Where(entry => !panes.Exists(pane => pane.StateName == entry.Name)).ToList(),
                    Side = group.Side,
                    Floating = group.Floating,
                    AutoHide = group.AutoHide,
                    Length = group.Length,
                    AutoHideSize = group.AutoHideSize,
                    FloatX = group.FloatX,
                    FloatY = group.FloatY,
                    FloatWidth = group.FloatWidth,
                    FloatHeight = group.FloatHeight
                })
                .Where(group => group.Panes.Count > 0));
        }

        private WFCDockState CaptureState()
        {
            WFCDockState state = new() { PaneGroups = new(), PaneSites = new() };
            foreach (DockStyle side in Sides)
            {
                state.PaneGroups.AddRange(sites[side].Groups.Select(group => Capture(group, group.Panes)));
                state.PaneSites.Add(new WFCPaneSiteState { Side = side, Thickness = ToLogical(sites[side].Thickness) });
            }
            state.PaneGroups.AddRange(floating.Select(group => Capture(group, group.Panes)));
            return state;
        }

        private WFCPaneGroupState Capture(WFCPaneGroup group, IEnumerable<WFCDockablePane> members)
        {
            Rectangle bounds = group.FloatingFrame?.Bounds ?? group.FloatBounds ?? Rectangle.Empty;
            return new WFCPaneGroupState
            {
                Panes = members.Select(pane => new WFCPaneState { Name = pane.StateName, Visible = pane.IsPaneVisible }).ToList(),
                Active = group.ActivePane?.StateName,
                Side = group.PaneSite?.Dock ?? group.LastSide,
                Floating = group.FloatingFrame is not null,
                AutoHide = group.AutoHide,
                Length = ToLogical(group.Length),
                AutoHideSize = ToLogical(group.AutoHideSize),
                FloatX = bounds.X,
                FloatY = bounds.Y,
                FloatWidth = ToLogical(bounds.Width),
                FloatHeight = ToLogical(bounds.Height)
            };
        }

        /// <summary>Moves the panes to the places of a saved layout. Panes that it does not have keep their defaults.</summary>
        public void Apply(WFCDockState state)
        {
            if (state.PaneGroups is null)
                return;
            WFCDockState current = CaptureState();
            HideFlyout();

            HashSet<string> placed = new();
            List<(WFCPaneGroupState State, List<WFCDockablePane> Panes)> groups = new();
            foreach (WFCPaneGroupState group in state.PaneGroups
                .Concat(defaults?.PaneGroups ?? [])
                .Concat(current.PaneGroups!))
            {
                List<WFCDockablePane> members = new();
                foreach (WFCPaneState entry in group.Panes ?? [])
                {
                    if (entry?.Name is { } name && placed.Add(name) && panes.Find(pane => pane.StateName == name) is { } pane)
                    {
                        pane.IsPaneVisible = entry.Visible;
                        members.Add(pane);
                    }
                }
                if (members.Count > 0)
                    groups.Add((group, members));
            }

            frame.SuspendLayout();
            try
            {
                foreach (WFCDockablePane pane in panes)
                    Detach(pane);
                foreach (WFCPaneSiteState site in state.PaneSites ?? [])
                {
                    if (site is not null && sites.TryGetValue(site.Side, out WFCPaneSite? paneSite))
                        paneSite.Thickness = ToDevice(site.Thickness);
                }
                foreach ((WFCPaneGroupState group, List<WFCDockablePane> members) in groups)
                    Build(group, members);
                foreach (WFCPaneSite site in sites.Values)
                {
                    site.UpdateSite();
                    bars[site.Dock].UpdateBar();
                }
            }
            finally
            {
                frame.ResumeLayout(true);
            }
        }

        /// <summary>Creates a group of a saved layout.</summary>
        private WFCPaneGroup Build(WFCPaneGroupState state, IEnumerable<WFCDockablePane> members)
        {
            WFCPaneGroup group = new(this) { Font = frame.Font };
            foreach (WFCDockablePane pane in members)
            {
                group.Add(pane);
                if (pane.StateName == state.Active)
                    group.Select(pane);
            }
            DockStyle side = sites.ContainsKey(state.Side) ? state.Side : DockStyle.Left;
            group.LastSide = side;
            group.Length = Math.Max(1, ToDevice(state.Length));
            group.AutoHideSize = ToDevice(state.AutoHideSize);
            if (state.FloatWidth > 0 && state.FloatHeight > 0)
                group.FloatBounds = new Rectangle(state.FloatX, state.FloatY, ToDevice(state.FloatWidth), ToDevice(state.FloatHeight));
            if (state.Floating)
            {
                MakeFloating(group, group.FloatBounds ?? DefaultFloatBounds(group, new Point(state.FloatX, state.FloatY)));
            }
            else
            {
                group.AutoHide = state.AutoHide;
                sites[side].Insert(int.MaxValue, group);
            }
            return group;
        }

        private int ToLogical(int value) => (int)((long)value * 96 / frame.DeviceDpi);

        private int ToDevice(int value) => (int)Math.Clamp((long)value * frame.DeviceDpi / 96, 0, 32767);

        #endregion

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            flyoutTimer.Dispose();
            hoverTimer.Dispose();
            preview?.Dispose();
            foreach (WFCPaneGroup group in floating.ToArray())
                group.FloatingFrame?.Dispose();
            foreach (WFCDockablePane pane in panes)
                pane.Dispose();
            flyout.Dispose();
        }
    }
}
