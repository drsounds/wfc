using System.Diagnostics.CodeAnalysis;

namespace DrSounds.WFC
{
    /// <summary>
    /// The base class of all managers, for code that does not know the kind of aspect. Derive from
    /// <see cref="WFCAspectManager{T}"/> instead of this class.
    /// </summary>
    public abstract class WFCAspectManager
    {
        private protected WFCAspectManager(WFCApp app)
        {
            ArgumentNullException.ThrowIfNull(app);
            App = app;
        }

        /// <summary>Gets the application.</summary>
        public WFCApp App { get; }

        /// <summary>Gets the kind of aspect that this manager accepts.</summary>
        public abstract Type AspectType { get; }

        /// <summary>Gets the registered aspects in registration order.</summary>
        public abstract IReadOnlyList<WFCAspect> Aspects { get; }

        internal abstract void RegisterAspect(WFCAspect aspect);
        internal abstract void UnregisterAspect(WFCAspect aspect);

        /// <summary>Removes all aspects, the last one first, when the application ends.</summary>
        internal virtual void Shutdown()
        {
            foreach (WFCAspect aspect in Aspects.Reverse().ToArray())
                WFCAspectContext.Try(() => UnregisterAspect(aspect));
        }
    }

    /// <summary>
    /// A registry of one kind of aspect. <see cref="WFCServiceManager"/>, <see cref="WFCFeatureManager"/>,
    /// <see cref="WFCConceptManager"/>, and <see cref="WFCPluginManager"/> derive from it.
    /// </summary>
    /// <typeparam name="T">The kind of aspect.</typeparam>
    /// <param name="app">The application.</param>
    /// <remarks>
    /// Override <see cref="OnRegistered"/> and <see cref="OnUnregistering"/> to connect aspects to the running
    /// application. Add a manager of your own with <see cref="WFCApp.AddAspectManager"/>.
    /// </remarks>
    public class WFCAspectManager<T>(WFCApp app) : WFCAspectManager(app) where T : WFCAspect
    {
        private readonly List<T> aspects = new();

        /// <inheritdoc/>
        public override Type AspectType => typeof(T);

        /// <inheritdoc/>
        public override IReadOnlyList<WFCAspect> Aspects => aspects;

        /// <summary>Gets the registered aspects in registration order.</summary>
        public IReadOnlyList<T> All => aspects.AsReadOnly();

        /// <summary>Registers an aspect.</summary>
        /// <param name="aspect">The aspect.</param>
        /// <exception cref="InvalidOperationException">
        /// The aspect is already registered, or another one with the same <see cref="WFCAspect.Id"/> is.
        /// </exception>
        /// <remarks>If the aspect throws an exception while it starts, it is removed again.</remarks>
        public void Register(T aspect)
        {
            ArgumentNullException.ThrowIfNull(aspect);
            if (aspect.App is not null)
                throw new InvalidOperationException($"'{aspect.Title}' is already registered.");
            if (TryGet(aspect.Id, out _))
                throw new InvalidOperationException($"Another {typeof(T).Name} with the identifier '{aspect.Id}' is already registered.");
            aspect.App = App;
            aspects.Add(aspect);
            try
            {
                aspect.OnRegister(this);
                OnRegistered(aspect);
            }
            catch
            {
                Remove(aspect);
                throw;
            }
            App.OnAspectsChanged();
        }

        /// <summary>Removes an aspect.</summary>
        /// <param name="aspect">The aspect.</param>
        /// <returns>Whether the aspect was registered.</returns>
        public bool Unregister(T aspect)
        {
            ArgumentNullException.ThrowIfNull(aspect);
            if (!aspects.Contains(aspect))
                return false;
            try
            {
                OnUnregistering(aspect);
            }
            finally
            {
                try
                {
                    aspect.OnUnregister();
                }
                finally
                {
                    Remove(aspect);
                    App.OnAspectsChanged();
                }
            }
            return true;
        }

        /// <summary>Removes an aspect.</summary>
        /// <param name="id">The <see cref="WFCAspect.Id"/> of the aspect.</param>
        /// <returns>Whether the aspect was registered.</returns>
        public bool Unregister(string id) => TryGet(id, out T? aspect) && Unregister(aspect);

        /// <summary>Gets an aspect by its identifier.</summary>
        /// <param name="id">The <see cref="WFCAspect.Id"/> of the aspect.</param>
        /// <returns>The aspect, or null if there is none.</returns>
        public T? Get(string id) => aspects.Find(aspect => aspect.Id == id);

        /// <summary>Gets an aspect by its identifier.</summary>
        /// <param name="id">The <see cref="WFCAspect.Id"/> of the aspect.</param>
        /// <param name="aspect">Receives the aspect.</param>
        /// <returns>Whether there is one.</returns>
        public bool TryGet(string id, [NotNullWhen(true)] out T? aspect) => (aspect = Get(id)) is not null;

        /// <summary>Gets the first aspect that has a capability.</summary>
        /// <typeparam name="TCapability">An interface or class that the aspect implements.</typeparam>
        /// <returns>The aspect, or null if there is none.</returns>
        public TCapability? GetFirst<TCapability>() where TCapability : class => aspects.OfType<TCapability>().FirstOrDefault();

        /// <summary>Gets all aspects that have a capability.</summary>
        /// <typeparam name="TCapability">An interface or class that the aspects implement.</typeparam>
        /// <returns>The aspects in registration order.</returns>
        public IReadOnlyList<TCapability> GetAll<TCapability>() where TCapability : class =>
            aspects.OfType<TCapability>().ToArray();

        /// <summary>Called after an aspect was added. If this throws an exception, the aspect is removed again.</summary>
        /// <param name="aspect">The aspect.</param>
        protected virtual void OnRegistered(T aspect)
        {
        }

        /// <summary>Called before an aspect is removed.</summary>
        /// <param name="aspect">The aspect.</param>
        protected virtual void OnUnregistering(T aspect)
        {
        }

        internal override void RegisterAspect(WFCAspect aspect) => Register((T)aspect);
        internal override void UnregisterAspect(WFCAspect aspect) => Unregister((T)aspect);

        private void Remove(T aspect)
        {
            aspects.Remove(aspect);
            aspect.App = null;
        }
    }
}
