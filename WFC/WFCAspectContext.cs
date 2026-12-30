namespace DrSounds.WFC
{
    /// <summary>
    /// Receives what a <see cref="WFCConcept"/> or a <see cref="WFCPlugin"/> contributes to the application. Everything is
    /// recorded, and removed again when the concept or plugin is deactivated.
    /// </summary>
    public sealed class WFCAspectContext
    {
        private readonly Stack<Action> undo = new();
        private readonly List<WFCAspect> aspects = new();

        internal WFCAspectContext(WFCApp app, WFCAspect owner)
        {
            App = app;
            Owner = owner;
        }

        /// <summary>Gets the application.</summary>
        public WFCApp App { get; }

        /// <summary>Gets the concept or plugin that is being activated.</summary>
        public WFCAspect Owner { get; }

        /// <summary>Gets the plugin that contributes, or null for a concept of the application itself.</summary>
        public WFCPlugin? Plugin => Owner as WFCPlugin ?? Owner.Plugin;

        internal IReadOnlyList<WFCAspect> Aspects => aspects;

        /// <summary>
        /// Registers a service, feature, concept, or an aspect of another kind that the application has a manager for.
        /// </summary>
        /// <param name="aspect">The aspect.</param>
        /// <exception cref="InvalidOperationException">
        /// The application has no manager for the aspect, or already has one with the same identifier.
        /// </exception>
        public void Register(WFCAspect aspect)
        {
            ArgumentNullException.ThrowIfNull(aspect);
            if (aspect is WFCPlugin)
                throw new ArgumentException("A plugin cannot contain another plugin.", nameof(aspect));
            WFCAspectManager manager = App.FindAspectManager(aspect.GetType())
                ?? throw new InvalidOperationException($"The application has no manager for {aspect.GetType().FullName}.");
            WFCPlugin? previous = aspect.Plugin;
            aspect.Plugin = Plugin;
            try
            {
                manager.RegisterAspect(aspect);
            }
            catch
            {
                aspect.Plugin = previous;
                throw;
            }
            aspects.Add(aspect);
            undo.Push(() =>
            {
                aspects.Remove(aspect);
                manager.UnregisterAspect(aspect);
            });
        }

        /// <summary>
        /// Adds a type of document, like <see cref="WFCApp.AddDocTemplate"/>. The user is asked to save its open documents
        /// before a plugin is disabled.
        /// </summary>
        /// <param name="docTemplate">The template.</param>
        public void AddDocTemplate(WFCDocTemplate docTemplate)
        {
            App.AddDocTemplate(docTemplate);
            docTemplate.Plugin = Plugin;
            undo.Push(() => App.RemoveDocTemplate(docTemplate));
        }

        /// <summary>Adds an action that releases something, such as an event handler, on deactivation.</summary>
        /// <param name="action">The action.</param>
        public void OnUndo(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            undo.Push(action);
        }

        /// <summary>Removes everything, the last contribution first. One that fails does not stop the others.</summary>
        internal void Undo()
        {
            while (undo.TryPop(out Action? action))
                Try(action);
        }

        /// <summary>Runs clean-up code of an aspect, whose errors must not affect the rest of the application.</summary>
        internal static void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                System.Diagnostics.Trace.TraceWarning($"An aspect could not be removed cleanly: {exception}");
            }
        }
    }
}
