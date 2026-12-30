namespace DrSounds.WFC
{
    public partial class WFCFrame
    {
        /// <summary>The menus of document templates, or null for templates without one.</summary>
        private readonly Dictionary<WFCDocTemplate, MenuStrip?> templateMenus = new();
        /// <summary>The menu of a document template that replaces the menu of the frame, or null.</summary>
        private MenuStrip? shownTemplateMenu;
        /// <summary>The menu of the frame while another one replaces it.</summary>
        private MenuStrip? hiddenFrameMenu;

        private MenuStrip? FrameMenu => shownTemplateMenu is null ? base.MainMenuStrip : hiddenFrameMenu;

        /// <summary>Creates the menus of the document templates, and hides those that were designed on the frame.</summary>
        private void InitializeTemplateMenus()
        {
            if (DesignMode || App is null)
                return;
            foreach (WFCDocTemplate template in App.DocTemplates)
                GetTemplateMenu(template);
        }

        private MenuStrip? GetTemplateMenu(WFCDocTemplate template)
        {
            if (templateMenus.TryGetValue(template, out MenuStrip? menu))
                return menu;
            menu = template.MenuFactory?.Invoke(this);
            if (ReferenceEquals(menu, FrameMenu))
                menu = null;
            else if (menu != shownTemplateMenu)
                menu?.Parent?.Controls.Remove(menu);
            bool isNew = menu is not null && !templateMenus.ContainsValue(menu);
            templateMenus.Add(template, menu);
            if (isNew)
                AddMenuContributions(menu!);
            return menu;
        }

        /// <summary>Shows the menu for the active document.</summary>
        private void UpdateMenu()
        {
            if (Disposing || IsDisposed)
                return;
            ShowTemplateMenu(ActiveDocument is { } document
                && documentTemplates.TryGetValue(document, out WFCDocTemplate? template) ? GetTemplateMenu(template) : null);
        }

        private void ShowTemplateMenu(MenuStrip? templateMenu)
        {
            if (ReferenceEquals(templateMenu, shownTemplateMenu))
                return;
            MenuStrip? previous = base.MainMenuStrip;
            if (shownTemplateMenu is null)
                hiddenFrameMenu = previous;
            shownTemplateMenu = templateMenu;
            MenuStrip? next = templateMenu ?? hiddenFrameMenu;

            SuspendLayout();
            try
            {
                if (previous is not null)
                    ToolStripManager.RevertMerge(previous);
                Control.ControlCollection siblings = previous?.Parent?.Controls ?? Controls;
                // Not only hidden, because Windows Forms would still handle the shortcuts of a hidden menu.
                siblings.Remove(previous);
                base.MainMenuStrip = next;
                if (next is not null)
                {
                    next.Visible = true;
#if !WINDOWS
                    WFCVisualManager.ApplyColors(next);
#endif
                    siblings.Add(next);
                }
            }
            finally
            {
                ResumeLayout(true);
            }
        }

        /// <summary>Gets whether an item belongs to the menu of a document template that is not active.</summary>
        private bool IsInHiddenTemplateMenu(ToolStripItem item) =>
            GetRoot(item) is MenuStrip menu && menu != shownTemplateMenu && templateMenus.ContainsValue(menu);

        private static ToolStrip? GetRoot(ToolStripItem item)
        {
            while (item.OwnerItem is { } ownerItem)
                item = ownerItem;
            return item.Owner;
        }

#if WINDOWS
        /// <inheritdoc/>
        protected override void OnMdiChildActivate(EventArgs e)
        {
            // The base class adds the list of windows and the buttons of a maximized window to the current menu.
            if (IsMdiContainer)
                UpdateMenu();
            base.OnMdiChildActivate(e);
        }
#endif

        private void DisposeMenus()
        {
            foreach (MenuStrip? menu in templateMenus.Values)
                menu?.Dispose();
            hiddenFrameMenu?.Dispose();
        }
    }
}
