namespace DrSounds.WFC
{
    /// <summary>
    /// An aspect for a whole area of the application, such as contacts or accounting. When it is activated, it contributes
    /// the types of documents, services, and features that belong together.
    /// </summary>
    /// <remarks>Use a <see cref="WFCFeature"/> instead for a few commands or a pane.</remarks>
    public abstract class WFCConcept : WFCAspect
    {
        /// <summary>Called when the concept is registered. Contribute everything with the context.</summary>
        /// <param name="context">Records the contributions, which are removed with the concept.</param>
        protected internal abstract void OnActivate(WFCAspectContext context);

        /// <summary>Called before the contributions are removed, also when the application ends.</summary>
        protected internal virtual void OnDeactivate()
        {
        }
    }

    /// <summary>Activates the concepts of an application.</summary>
    /// <param name="app">The application.</param>
    public class WFCConceptManager(WFCApp app) : WFCAspectManager<WFCConcept>(app)
    {
        private readonly Dictionary<WFCConcept, WFCAspectContext> contexts = new();

        /// <inheritdoc/>
        protected override void OnRegistered(WFCConcept aspect)
        {
            ArgumentNullException.ThrowIfNull(aspect);
            WFCAspectContext context = new(App, aspect);
            try
            {
                aspect.OnActivate(context);
            }
            catch
            {
                context.Undo();
                throw;
            }
            contexts.Add(aspect, context);
        }

        /// <inheritdoc/>
        protected override void OnUnregistering(WFCConcept aspect)
        {
            ArgumentNullException.ThrowIfNull(aspect);
            WFCAspectContext.Try(aspect.OnDeactivate);
            if (contexts.Remove(aspect, out WFCAspectContext? context))
                context.Undo();
        }
    }
}
