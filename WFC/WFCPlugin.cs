namespace DrSounds.WFC
{
    /// <summary>
    /// A group of concepts, features, services, and document types that the user can enable and disable together, usually
    /// from a .dll file. It takes the place of an application in Bungalow.
    /// </summary>
    /// <remarks>
    /// To load a plugin from a file, make the class public and give it a public constructor without parameters. The
    /// application loads it with <see cref="WFCPluginManager.LoadPlugins"/>.
    /// </remarks>
    public abstract class WFCPlugin : WFCAspect
    {
        /// <summary>Gets the version for the user. The default is the version of the assembly.</summary>
        public virtual string Version => GetType().Assembly.GetName().Version?.ToString(3) ?? string.Empty;

        /// <summary>Gets the file that the plugin was loaded from, or null if the application created it.</summary>
        public string? FilePath { get; internal set; }

        /// <summary>Gets whether the user wants to use the plugin. Change it with <see cref="WFCPluginManager.SetEnabled"/>.</summary>
        public bool IsEnabled { get; internal set; } = true;

        /// <summary>Gets whether the contributions of the plugin are in the application.</summary>
        public bool IsActive => Context is not null;

        /// <summary>Gets why an enabled plugin is not active, or null if it did not fail.</summary>
        public Exception? Error { get; internal set; }

        internal WFCAspectContext? Context { get; set; }

        /// <summary>Called when the plugin is enabled. Contribute everything with the context.</summary>
        /// <param name="context">Records the contributions, which are removed when the plugin is disabled.</param>
        protected internal abstract void OnActivate(WFCAspectContext context);

        /// <summary>Called before the contributions are removed, also when the application ends.</summary>
        protected internal virtual void OnDeactivate()
        {
        }
    }

    /// <summary>A plugin file that could not be loaded.</summary>
    /// <param name="FilePath">The file or folder.</param>
    /// <param name="Exception">The reason.</param>
    public sealed record WFCPluginLoadError(string FilePath, Exception Exception);
}
