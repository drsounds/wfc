namespace DrSounds.WFC
{
    /// <summary>
    /// Objects that are animated together, like the MFC <c>CAnimationGroup</c> class. The controller creates it for the
    /// first object with its <see cref="WFCAnimation.GroupId"/>.
    /// </summary>
    public sealed class WFCAnimationGroup
    {
        private readonly List<WFCAnimation> objects = new();

        internal WFCAnimationGroup(int groupId)
        {
            GroupId = groupId;
        }

        /// <summary>Gets the identifier of the group.</summary>
        public int GroupId { get; }

        /// <summary>Gets the objects in the group.</summary>
        public IReadOnlyList<WFCAnimation> Objects => objects;

        /// <summary>Whether <see cref="WFCAnimationController.AnimateGroup"/> was called without scheduling the animation.</summary>
        internal bool IsPrepared { get; set; }

        internal IEnumerable<WFCAnimationVariable> Variables => objects.SelectMany(item => item.Variables);

        /// <summary>Removes the transitions that wait for the next animation. A running animation goes on.</summary>
        public void RemoveTransitions()
        {
            foreach (WFCAnimation item in objects)
                item.ClearTransitions();
        }

        internal void Add(WFCAnimation item) => objects.Add(item);

        internal void Remove(WFCAnimation item) => objects.Remove(item);

        /// <summary>Puts the waiting transitions on the time lines of their variables.</summary>
        internal WFCStoryboard Schedule(double start)
        {
            // Find mistakes before anything changes.
            Dictionary<WFCBaseTransition, WFCBaseTransition?> previous = new();
            foreach (WFCAnimationVariable variable in Variables)
            {
                WFCBaseTransition? last = null;
                // As in MFC, transitions with keyframes come after the others.
                foreach (WFCBaseTransition transition in variable.Transitions.OrderBy(item => item.StartKeyframe is not null))
                {
                    previous.Add(transition, last);
                    last = transition;
                }
            }
            List<WFCBaseTransition> order = new();
            HashSet<WFCBaseTransition> visited = new();
            HashSet<WFCBaseTransition> visiting = new();
            foreach (WFCBaseTransition transition in previous.Keys)
                Visit(transition);

            WFCStoryboard storyboard = new(this, start);
            Dictionary<WFCBaseTransition, double> ends = new();
            foreach (WFCBaseTransition transition in order)
            {
                double from = transition.StartKeyframe is { } first ? TimeOf(first)
                    : previous[transition] is { } before ? ends[before] : start;
                double? duration = transition.EndKeyframe is { } last ? TimeOf(last) - from : null;
                ends[transition] = duration < 0 ? from
                    : transition.RelatedVariable!.Schedule(storyboard, transition, from, duration);
            }
            return storyboard;

            void Visit(WFCBaseTransition transition)
            {
                if (visited.Contains(transition))
                    return;
                if (!previous.TryGetValue(transition, out WFCBaseTransition? before))
                    throw new InvalidOperationException("A keyframe depends on a transition that was not added to an object of the same group.");
                if (!visiting.Add(transition))
                    throw new InvalidOperationException("The keyframes of the group depend on each other in a circle.");
                if (before is not null)
                    Visit(before);
                VisitKeyframe(transition.StartKeyframe);
                VisitKeyframe(transition.EndKeyframe);
                visited.Add(transition);
                order.Add(transition);
            }

            void VisitKeyframe(WFCBaseKeyFrame? keyframe)
            {
                while (keyframe is WFCKeyFrame { ExistingKeyframe: { } existing })
                    keyframe = existing;
                if (keyframe is WFCKeyFrame { Transition: { } transition })
                    Visit(transition);
            }

            double TimeOf(WFCBaseKeyFrame keyframe) => keyframe is not WFCKeyFrame item ? start
                : item.Transition is { } transition ? ends[transition] : TimeOf(item.ExistingKeyframe!) + item.Offset;
        }
    }
}
