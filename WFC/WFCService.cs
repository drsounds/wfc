namespace DrSounds.WFC
{
    /// <summary>
    /// An aspect without a user interface that works for the rest of the application, such as a spelling checker or a
    /// connection to a server.
    /// </summary>
    /// <remarks>
    /// Describe what a service can do with interfaces, and find services by them:
    /// <c>App.Services.GetAll&lt;ISpellingChecker&gt;()</c>. Then a plugin can replace or add a service without the callers
    /// knowing its class.
    /// </remarks>
    public abstract class WFCService : WFCAspect
    {
        /// <summary>Gets whether the service has been started.</summary>
        public bool IsRunning { get; internal set; }

        /// <summary>
        /// Called when the application starts, before features add their user interface, or when the service is registered
        /// later.
        /// </summary>
        protected internal virtual void OnStart()
        {
        }

        /// <summary>Called when the application ends, or before the service is removed.</summary>
        protected internal virtual void OnStop()
        {
        }
    }

    /// <summary>Starts and stops the services of an application.</summary>
    /// <param name="app">The application.</param>
    public class WFCServiceManager(WFCApp app) : WFCAspectManager<WFCService>(app)
    {
        private bool started;

        /// <inheritdoc/>
        protected override void OnRegistered(WFCService aspect)
        {
            ArgumentNullException.ThrowIfNull(aspect);
            if (started)
                Start(aspect);
        }

        /// <inheritdoc/>
        protected override void OnUnregistering(WFCService aspect)
        {
            ArgumentNullException.ThrowIfNull(aspect);
            if (!aspect.IsRunning)
                return;
            aspect.IsRunning = false;
            aspect.OnStop();
        }

        internal void StartAll()
        {
            if (started)
                return;
            started = true;
            foreach (WFCService service in All.ToArray())
            {
                // The plugin of an earlier service that failed has been deactivated.
                if (service.App is not null && !service.IsRunning)
                    App.RunForPlugin(service, () => Start(service));
            }
        }

        internal override void Shutdown()
        {
            base.Shutdown();
            started = false;
        }

        private static void Start(WFCService service)
        {
            service.OnStart();
            service.IsRunning = true;
        }
    }
}
