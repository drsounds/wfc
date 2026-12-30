namespace DrSounds.WFC
{
    /// <summary>
    /// Loads plugins from files, activates the enabled ones, and remembers the plugins that the user has disabled.
    /// </summary>
    /// <remarks>
    /// A plugin has the same rights as the application, and is not isolated from it. Only load plugins from folders that
    /// other users cannot write to.
    /// </remarks>
    public class WFCPluginManager : WFCAspectManager<WFCPlugin>
    {
        private readonly List<WFCPluginLoadError> loadErrors = new();

        /// <summary>Initializes the manager.</summary>
        /// <param name="app">The application.</param>
        public WFCPluginManager(WFCApp app) : base(app)
        {
        }

        /// <summary>
        /// Gets the folders that <see cref="LoadPlugins"/> reads, or an empty list for the defaults: <c>Plugins</c> next to
        /// the program, and <c>Plugins</c> in <see cref="WFCApp.ProfileDirectory"/>.
        /// </summary>
        public IList<string> Directories { get; } = new List<string>();

        /// <summary>Gets the files that <see cref="LoadPlugins"/> and <see cref="LoadDirectory"/> could not load.</summary>
        public IReadOnlyList<WFCPluginLoadError> LoadErrors => loadErrors;

        /// <summary>Gets whether the application loads plugins, so that the user can manage them.</summary>
        internal bool IsUsed { get; private set; }

        /// <summary>
        /// Loads all plugins from <see cref="Directories"/>. Call this in <see cref="WFCApp.InitInstance"/>, after adding
        /// the document templates of the application. Without this call, no files are loaded.
        /// </summary>
        /// <remarks>A plugin that fails does not stop the application. The Preferences dialog shows the reason.</remarks>
        public void LoadPlugins()
        {
            IsUsed = true;
            string[] directories = Directories.Count > 0
                ? Directories.ToArray()
                : [Path.Combine(AppContext.BaseDirectory, "Plugins"), Path.Combine(App.ProfileDirectory, "Plugins")];
            foreach (string directory in directories)
                LoadDirectory(directory);
            App.OnAspectsChanged();
        }

        /// <summary>
        /// Loads the plugins in a folder: every .dll file in it that uses WFC, and in every subfolder the .dll file with
        /// the name of the subfolder. Errors are added to <see cref="LoadErrors"/>.
        /// </summary>
        /// <param name="directory">The folder. If it does not exist, nothing is loaded.</param>
        public void LoadDirectory(string directory)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(directory);
            IsUsed = true;
            string[] files;
            try
            {
                if (!Directory.Exists(directory))
                    return;
                files = Directory.EnumerateFiles(directory, "*.dll").Where(WFCPluginLoader.UsesWfc)
                    .Concat(Directory.EnumerateDirectories(directory)
                        .Select(folder => Path.Combine(folder, $"{Path.GetFileName(folder)}.dll")).Where(File.Exists))
                    .Order(StringComparer.OrdinalIgnoreCase).ToArray();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                loadErrors.Add(new WFCPluginLoadError(directory, exception));
                return;
            }
            foreach (string file in files)
            {
                try
                {
                    Load(file);
                }
                catch (Exception exception)
                {
                    loadErrors.Add(new WFCPluginLoadError(file, WFCPluginLoader.Unwrap(exception)));
                }
            }
        }

        /// <summary>Loads all plugins of one file and activates those that the user has not disabled.</summary>
        /// <param name="filePath">The path of a .dll file.</param>
        /// <returns>The plugins. Check <see cref="WFCPlugin.Error"/> to see if they are active.</returns>
        /// <exception cref="InvalidOperationException">
        /// The file has no public class that derives from <see cref="WFCPlugin"/>, or a plugin with the same identifier is
        /// already registered.
        /// </exception>
        /// <remarks>
        /// The dependencies of the plugin are loaded from its folder, unless the application has them itself. The file stays
        /// in use until the application ends, also after the plugin is disabled.
        /// </remarks>
        public IReadOnlyList<WFCPlugin> Load(string filePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            IsUsed = true;
            WFCPlugin[] plugins = WFCPluginLoader.Load(Path.GetFullPath(filePath));
            if (plugins.FirstOrDefault(plugin => Get(plugin.Id) is not null) is { } duplicate)
                throw new InvalidOperationException($"A plugin with the identifier '{duplicate.Id}' is already registered.");
            foreach (WFCPlugin plugin in plugins)
                Register(plugin);
            return plugins;
        }

        /// <summary>
        /// Enables or disables a plugin and remembers the choice. If types of documents belong to the plugin, their open
        /// documents are closed.
        /// </summary>
        /// <param name="plugin">A registered plugin.</param>
        /// <param name="enabled">Whether to use the plugin.</param>
        /// <returns>
        /// <see langword="false"/> if the user cancelled when asked to save a document of the plugin, or if the plugin
        /// failed; see <see cref="WFCPlugin.Error"/>.
        /// </returns>
        /// <exception cref="ArgumentException"><paramref name="plugin"/> is not registered.</exception>
        public bool SetEnabled(WFCPlugin plugin, bool enabled)
        {
            ArgumentNullException.ThrowIfNull(plugin);
            if (!ReferenceEquals(Get(plugin.Id), plugin))
                throw new ArgumentException("The plugin is not registered.", nameof(plugin));
            if (!enabled && plugin.IsActive)
            {
                if (!App.ConfirmCloseDocuments(plugin))
                    return false;
                Deactivate(plugin);
            }
            plugin.IsEnabled = enabled;
            plugin.Error = null;
            if (enabled && !plugin.IsActive)
                Activate(plugin);
            App.PreferenceStore.SetPluginEnabled(plugin.Id, enabled);
            App.OnAspectsChanged();
            return !enabled || plugin.IsActive;
        }

        /// <inheritdoc/>
        protected override void OnRegistered(WFCPlugin aspect)
        {
            ArgumentNullException.ThrowIfNull(aspect);
            IsUsed = true;
            aspect.IsEnabled = App.PreferenceStore.IsPluginEnabled(aspect.Id);
            aspect.Error = null;
            if (aspect.IsEnabled)
                Activate(aspect);
        }

        /// <inheritdoc/>
        protected override void OnUnregistering(WFCPlugin aspect)
        {
            ArgumentNullException.ThrowIfNull(aspect);
            Deactivate(aspect);
        }

        /// <summary>Deactivates a plugin whose code failed, but leaves it enabled for the next time.</summary>
        internal void Fail(WFCPlugin plugin, Exception exception)
        {
            Deactivate(plugin);
            plugin.Error = WFCPluginLoader.Unwrap(exception);
        }

        internal override void Shutdown()
        {
            base.Shutdown();
            loadErrors.Clear();
            IsUsed = false;
        }

        private void Activate(WFCPlugin plugin)
        {
            WFCAspectContext context = new(App, plugin);
            plugin.Context = context;
            try
            {
                plugin.OnActivate(context);
            }
            catch (Exception exception)
            {
                plugin.Context = null;
                context.Undo();
                plugin.Error = WFCPluginLoader.Unwrap(exception);
            }
        }

        private static void Deactivate(WFCPlugin plugin)
        {
            if (plugin.Context is not { } context)
                return;
            WFCAspectContext.Try(plugin.OnDeactivate);
            plugin.Context = null;
            context.Undo();
        }
    }
}
