namespace DrSounds.WFC
{
    public abstract partial class WFCApp
    {
        private readonly List<WFCAspectManager> aspectManagers = new();

        /// <summary>Initializes the application and its aspect managers.</summary>
        protected WFCApp()
        {
            PreferenceStore = new WFCPreferenceStore(this);
            aspectManagers.Add(Services = new WFCServiceManager(this));
            aspectManagers.Add(Features = new WFCFeatureManager(this));
            aspectManagers.Add(Concepts = new WFCConceptManager(this));
            aspectManagers.Add(Plugins = new WFCPluginManager(this));
        }

        /// <summary>Gets the services, which work without a user interface.</summary>
        public WFCServiceManager Services { get; }

        /// <summary>Gets the features, which add commands, toolbars, and panes to the frame.</summary>
        public WFCFeatureManager Features { get; }

        /// <summary>Gets the concepts, which group document types, services, and features of one area.</summary>
        public WFCConceptManager Concepts { get; }

        /// <summary>Gets the plugins, which the user can enable and disable.</summary>
        /// <remarks>Call <see cref="WFCPluginManager.LoadPlugins"/> in <see cref="InitInstance"/> to load .dll files.</remarks>
        public WFCPluginManager Plugins { get; }

        /// <summary>Gets all aspect managers, including those from <see cref="AddAspectManager"/>.</summary>
        public IReadOnlyList<WFCAspectManager> AspectManagers => aspectManagers.AsReadOnly();

        internal WFCPreferenceStore PreferenceStore { get; }

        /// <summary>Gets whether there is something to show in the Preferences dialog.</summary>
        internal bool HasPreferences => Plugins.IsUsed || AllAspects.Any(aspect => aspect.Preferences.Count > 0);

        internal IEnumerable<WFCAspect> AllAspects => aspectManagers.SelectMany(manager => manager.Aspects);

        /// <summary>
        /// Adds a manager for a kind of aspect that only this application knows, so that plugins can register such aspects.
        /// Call this in the constructor, or in <see cref="InitInstance"/> before the plugins are loaded.
        /// </summary>
        /// <param name="manager">The manager, which was created for this application.</param>
        /// <exception cref="InvalidOperationException">There already is a manager for the same kind of aspect.</exception>
        public void AddAspectManager(WFCAspectManager manager)
        {
            ArgumentNullException.ThrowIfNull(manager);
            if (manager.App != this)
                throw new ArgumentException("The manager belongs to another application.", nameof(manager));
            if (aspectManagers.Exists(candidate => candidate.AspectType == manager.AspectType))
                throw new InvalidOperationException($"There already is a manager for {manager.AspectType.Name}.");
            aspectManagers.Add(manager);
        }

        /// <summary>Gets the manager for a kind of aspect.</summary>
        /// <typeparam name="T">The kind of aspect.</typeparam>
        /// <returns>The manager, or null if there is none for exactly this type.</returns>
        public WFCAspectManager<T>? GetAspectManager<T>() where T : WFCAspect =>
            aspectManagers.OfType<WFCAspectManager<T>>().FirstOrDefault();

        /// <summary>Gets the manager for the most derived kind of aspect that a class belongs to.</summary>
        internal WFCAspectManager? FindAspectManager(Type aspectClass)
        {
            for (Type? type = aspectClass; type is not null; type = type.BaseType)
            {
                if (aspectManagers.Find(manager => manager.AspectType == type) is { } manager)
                    return manager;
            }
            return null;
        }

        /// <summary>Removes a document template and closes its documents without asking.</summary>
        internal void RemoveDocTemplate(WFCDocTemplate docTemplate)
        {
            if (!docTemplates.Remove(docTemplate))
                return;
            foreach (WFCFrame frame in Features.Frames)
                frame.RemoveTemplate(docTemplate);
        }

        /// <summary>Lets the user save the documents of a plugin.</summary>
        internal bool ConfirmCloseDocuments(WFCPlugin plugin) =>
            Features.Frames.All(frame => frame.ConfirmCloseDocuments(template => template.Plugin == plugin));

        /// <summary>
        /// Runs code of an aspect while the application starts. If the aspect belongs to a plugin, an error deactivates the
        /// plugin instead of stopping the application.
        /// </summary>
        internal void RunForPlugin(WFCAspect aspect, Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception) when (aspect.Plugin is not null)
            {
                Plugins.Fail(aspect.Plugin, exception);
            }
        }

        /// <summary>Called when a frame loads, before it restores the user's toolbars and panes.</summary>
        internal void AttachFrame(WFCFrame frame)
        {
            RestoreSkin();
            Services.StartAll();
            Features.AttachFrame(frame);
            frame.UpdatePreferencesMenu();
        }

        internal void OnAspectsChanged()
        {
            foreach (WFCFrame frame in Features.Frames)
                frame.UpdatePreferencesMenu();
        }

        private void DetachFrame(WFCFrame frame)
        {
            Features.DetachFrame(frame);
            if (Features.Frames.Count > 0)
                return;
            // The plugins first, because they remove their own aspects.
            foreach (WFCAspectManager manager in Enumerable.Reverse(aspectManagers).OrderBy(manager => manager is WFCPluginManager ? 0 : 1))
                manager.Shutdown();
        }
    }
}
