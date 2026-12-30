namespace DrSounds.WFC
{
    /// <summary>A menu item that an aspect adds to every menu of a frame.</summary>
    internal sealed record WFCMenuContribution(string Menu, Enum Command, string Text, Keys ShortcutKeys)
    {
        public List<ToolStripMenuItem> Items { get; } = new();
    }

    public partial class WFCFrame
    {
        private readonly List<WFCMenuContribution> menuContributions = new();
        /// <summary>The top-level menus that were created for contributions.</summary>
        private readonly HashSet<ToolStripMenuItem> contributedMenus = new();
        private bool hasPreferencesMenu;

        /// <summary>Opens the dialog where the user can manage plugins and change the preferences of aspects.</summary>
        public void ShowPreferencesDialog()
        {
            using WFCPreferencesDialog dialog = new(App);
            dialog.ShowDialog(this);
        }

        internal void AddMenuContribution(WFCMenuContribution contribution)
        {
            menuContributions.Add(contribution);
            foreach (MenuStrip menu in Menus)
                AddMenuItem(menu, contribution);
        }

        internal void RemoveMenuContribution(WFCMenuContribution contribution)
        {
            menuContributions.Remove(contribution);
            foreach (ToolStripMenuItem item in contribution.Items)
            {
                ToolStripMenuItem? parent = item.OwnerItem as ToolStripMenuItem;
                UnbindCommand(item);
                hookedItems.Remove(item);
                parent?.DropDownItems.Remove(item);
                item.Dispose();
                if (parent is { DropDownItems.Count: 0 } && contributedMenus.Remove(parent))
                {
                    parent.Owner?.Items.Remove(parent);
                    parent.Dispose();
                }
            }
            contribution.Items.Clear();
        }

        /// <summary>
        /// Adds <b>Tools > Preferences</b> when there is something to configure, unless the application has put the command
        /// in a menu itself.
        /// </summary>
        internal void UpdatePreferencesMenu()
        {
            if (hasPreferencesMenu || !App.HasPreferences
                || boundItems.Values.Any(binding => binding.CommandId == WFCCommandId.ToolsPreferences))
                return;
            hasPreferencesMenu = true;
            AddMenuContribution(new WFCMenuContribution("&Tools", WFCCommand.ToolsPreferences, "&Preferences...", Keys.None));
        }

        internal bool HasAccelerator(Keys keys) => accelerators.ContainsKey(keys);

        /// <summary>Removes and disposes a toolbar, and remembers where the user had it.</summary>
        internal void RemoveControlBar(WFCToolBar toolBar)
        {
            dockManager.Forget(toolBar);
            toolBar.Dispose();
        }

        /// <summary>Removes and disposes a pane, and remembers where the user had it.</summary>
        internal void RemovePane(WFCDockablePane pane)
        {
            paneManager.Forget(pane);
            pane.Dispose();
        }

        internal bool ConfirmCloseDocuments(Func<WFCDocTemplate, bool> predicate) => documentTemplates
            .Where(entry => predicate(entry.Value)).Select(entry => entry.Key).ToArray().All(ConfirmCloseDocument);

        /// <summary>Closes the documents of a template, which the user has already saved, and disposes its menu.</summary>
        internal void RemoveTemplate(WFCDocTemplate template)
        {
            foreach (WFCDocument document in documentTemplates.Where(entry => entry.Value == template)
                .Select(entry => entry.Key).ToArray())
                RemoveDocument(document);
            UpdateMenu();
            if (!templateMenus.Remove(template, out MenuStrip? menu) || menu is null || templateMenus.ContainsValue(menu))
                return;
            foreach (WFCMenuContribution contribution in menuContributions)
                contribution.Items.RemoveAll(item => GetRoot(item) == menu);
            contributedMenus.RemoveWhere(item => GetRoot(item) == menu);
            foreach (ToolStripItem item in boundItems.Keys.Where(item => GetRoot(item) == menu).ToArray())
                UnbindCommand(item);
            menu.Dispose();
        }

        private IEnumerable<MenuStrip> Menus => templateMenus.Values.Append(FrameMenu).OfType<MenuStrip>().Distinct();

        /// <summary>Adds the items of aspects to the menu of a document template.</summary>
        private void AddMenuContributions(MenuStrip menu)
        {
            foreach (WFCMenuContribution contribution in menuContributions)
                AddMenuItem(menu, contribution);
        }

        private void AddMenuItem(MenuStrip menuStrip, WFCMenuContribution contribution)
        {
            ToolStripMenuItem? menu = FindMenu(menuStrip, contribution.Menu);
            if (menu is null)
            {
                menu = new ToolStripMenuItem(contribution.Menu);
                contributedMenus.Add(menu);
                int index = menuStrip.Items.Cast<ToolStripItem>().ToList()
                    .FindIndex(item => ToMenuName(item.Text) is "WINDOW" or "HELP");
                menuStrip.Items.Insert(index < 0 ? menuStrip.Items.Count : index, menu);
            }
            contribution.Items.Add(AddMenuCommand(menu, contribution.Command, contribution.Text, contribution.ShortcutKeys));
        }

        private static ToolStripMenuItem? FindMenu(MenuStrip menuStrip, string text) => menuStrip.Items.OfType<ToolStripMenuItem>()
            .FirstOrDefault(item => ToMenuName(item.Text) == ToMenuName(text));

        private static string ToMenuName(string? text) => (text ?? string.Empty).Replace("&", string.Empty).Trim().ToUpperInvariant();
    }
}
