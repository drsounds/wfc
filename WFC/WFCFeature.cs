namespace DrSounds.WFC
{
    /// <summary>
    /// An aspect that adds something the user can see to the frame, such as menu commands, a toolbar, or a dockable pane.
    /// </summary>
    /// <remarks>
    /// Declare commands with <see cref="WFCAspect.RegisterCommand"/> and handle them in <see cref="WFCAspect.CommandMap"/>.
    /// </remarks>
    public abstract class WFCFeature : WFCAspect
    {
        /// <summary>
        /// Called when a frame opens, before the user's layout of toolbars and panes is restored, or when the feature is
        /// registered while a frame is open.
        /// </summary>
        /// <param name="context">
        /// Adds the user interface to the frame. It is removed again when the feature is.
        /// </param>
        protected internal virtual void OnAttachFrame(WFCFrameContext context)
        {
        }

        /// <summary>Called when a frame has closed, or before the feature is removed from an open frame.</summary>
        /// <param name="frame">The frame.</param>
        protected internal virtual void OnDetachFrame(WFCFrame frame)
        {
        }
    }

    /// <summary>Adds the features of an application to its frames.</summary>
    /// <param name="app">The application.</param>
    public class WFCFeatureManager(WFCApp app) : WFCAspectManager<WFCFeature>(app)
    {
        private readonly Dictionary<(WFCFeature Feature, WFCFrame Frame), WFCFrameContext> contexts = new();
        private readonly List<WFCFrame> frames = new();

        internal IReadOnlyList<WFCFrame> Frames => frames;

        /// <inheritdoc/>
        protected override void OnRegistered(WFCFeature aspect)
        {
            try
            {
                foreach (WFCFrame frame in frames)
                    Attach(aspect, frame);
            }
            catch
            {
                foreach (WFCFrame frame in frames)
                    Detach(aspect, frame);
                throw;
            }
        }

        /// <inheritdoc/>
        protected override void OnUnregistering(WFCFeature aspect)
        {
            foreach (WFCFrame frame in frames)
                Detach(aspect, frame);
        }

        internal void AttachFrame(WFCFrame frame)
        {
            if (frames.Contains(frame))
                return;
            WFCFeature[] features = All.ToArray();
            frames.Add(frame);
            foreach (WFCFeature feature in features)
            {
                if (feature.App is not null && !contexts.ContainsKey((feature, frame)))
                    App.RunForPlugin(feature, () => Attach(feature, frame));
            }
        }

        /// <summary>Forgets a closed frame, which disposes the user interface of the features itself.</summary>
        internal void DetachFrame(WFCFrame frame)
        {
            if (!frames.Remove(frame))
                return;
            foreach (WFCFeature feature in All.Reverse().ToArray())
            {
                if (contexts.Remove((feature, frame), out WFCFrameContext? context))
                {
                    WFCAspectContext.Try(() => feature.OnDetachFrame(frame));
                    context.FrameClosed();
                }
            }
        }

        private void Attach(WFCFeature feature, WFCFrame frame)
        {
            WFCFrameContext context = new(frame);
            try
            {
                feature.OnAttachFrame(context);
            }
            catch
            {
                context.Undo();
                throw;
            }
            contexts.Add((feature, frame), context);
        }

        private void Detach(WFCFeature feature, WFCFrame frame)
        {
            if (!contexts.Remove((feature, frame), out WFCFrameContext? context))
                return;
            WFCAspectContext.Try(() => feature.OnDetachFrame(frame));
            context.Undo();
        }
    }
}
