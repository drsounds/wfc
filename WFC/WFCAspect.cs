namespace DrSounds.WFC
{
    /// <summary>
    /// The base class of everything that extends an application: services, features, concepts, and plugins. An aspect has
    /// an identity, a title, and an icon, handles commands, and is registered with a
    /// <see cref="WFCAspectManager{T}"/>.
    /// </summary>
    /// <remarks>
    /// Aspects are optional. An application that does not use them behaves as if they did not exist. Derive a class from
    /// this one, and a manager from <see cref="WFCAspectManager{T}"/>, to let plugins contribute a kind of object that
    /// only your application knows, such as an import filter.
    /// </remarks>
    public abstract class WFCAspect : IWFCCommandTarget
    {
        private readonly List<WFCPreference> preferences = new();
        private string? title;

        /// <summary>
        /// Gets the identifier, which is unique among the aspects of the same manager. The default is the full name of the
        /// class.
        /// </summary>
        /// <remarks>
        /// Preferences, disabled plugins, and commands on the user's toolbars are saved with it, so do not change it in a
        /// new version. Override it with a constant if several instances of the class are registered.
        /// </remarks>
        public virtual string Id => GetType().FullName ?? GetType().Name;

        /// <summary>Gets or sets the title, which the user sees. The default is the name of the class.</summary>
        public string Title
        {
            get => title ?? GetType().Name;
            set => title = value;
        }

        /// <summary>Gets or sets a description for the user.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the icon, or null for none.</summary>
        public Icon? Icon { get; set; }

        /// <summary>Gets the application, or null while the aspect is not registered.</summary>
        public WFCApp? App { get; internal set; }

        /// <summary>Gets the plugin that registered this aspect, or null if the application did.</summary>
        public WFCPlugin? Plugin { get; internal set; }

        /// <summary>Gets the settings that the user can change in the Preferences dialog.</summary>
        public IReadOnlyList<WFCPreference> Preferences => preferences;

        /// <summary>
        /// Gets the commands that this aspect handles while it is registered. They come last on the command route, after
        /// the view, the document, the frame, and the application.
        /// </summary>
        protected WFCCommandMap CommandMap { get; } = new();

        /// <inheritdoc/>
        public virtual bool OnCmdMsg(WFCCommandMessage message) => CommandMap.Dispatch(message);

        /// <summary>Called after a manager has added the aspect.</summary>
        /// <param name="manager">The manager.</param>
        protected internal virtual void OnRegister(WFCAspectManager manager)
        {
        }

        /// <summary>Called before a manager removes the aspect, also when the application ends.</summary>
        protected internal virtual void OnUnregister()
        {
        }

        /// <summary>
        /// Gets a command whose number belongs to this aspect, so that it does not collide with the commands of the
        /// application and of other plugins. The number is the same every time the application runs.
        /// </summary>
        /// <param name="name">The name of the command, which is unique in this aspect.</param>
        /// <returns>The command, for <see cref="CommandMap"/>, menus, and toolbars.</returns>
        protected WFCCommand RegisterCommand(string name)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            return (WFCCommand)WFCCommandId.Register($"{Id}/{name}");
        }

        /// <summary>Adds a setting to the Preferences dialog. Call this in the constructor.</summary>
        /// <typeparam name="T"><see cref="bool"/>, <see cref="int"/>, <see cref="string"/>, or an enum.</typeparam>
        /// <param name="key">The name that the value is saved with, which is unique in this aspect.</param>
        /// <param name="title">The title for the user.</param>
        /// <param name="defaultValue">The value until the user chooses another one.</param>
        /// <param name="description">A description for the user.</param>
        /// <returns>The setting, whose <see cref="WFCPreference{T}.Value"/> is saved when it changes.</returns>
        protected WFCPreference<T> AddPreference<T>(string key, string title, T defaultValue, string description = "")
            where T : notnull
        {
            ArgumentException.ThrowIfNullOrEmpty(key);
            if (preferences.Exists(preference => preference.Key == key))
                throw new ArgumentException($"The aspect already has a preference '{key}'.", nameof(key));
            WFCPreference<T> preference = new(this, key, title, defaultValue, description);
            preferences.Add(preference);
            return preference;
        }

        /// <inheritdoc/>
        public override string ToString() => Title;
    }
}
