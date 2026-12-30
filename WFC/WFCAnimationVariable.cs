namespace DrSounds.WFC
{
    /// <summary>One animated number, such as the left side of a rectangle, like the MFC <c>CAnimationVariable</c> class.</summary>
    public sealed class WFCAnimationVariable
    {
        // Times that differ less than this are the same moment.
        private const double Tolerance = 1e-9;

        /// <summary>A transition on the time line of the controller.</summary>
        private sealed record Segment(WFCStoryboard Storyboard, double Start, WFCInterpolator Interpolator)
        {
            public double End { get; private set; } = Start + Interpolator.Duration;
            public bool IsTrimmed { get; private set; }

            public void Trim(double time)
            {
                if (time >= End)
                    return;
                End = time;
                IsTrimmed = true;
            }
        }

        private readonly List<Segment> segments = new();
        private readonly List<WFCBaseTransition> transitions = new();
        private double defaultValue;

        /// <summary>Initializes a variable.</summary>
        /// <param name="defaultValue">The value before the first animation.</param>
        public WFCAnimationVariable(double defaultValue = 0)
        {
            this.defaultValue = Value = defaultValue;
        }

        /// <summary>Gets the value at the last update of the controller.</summary>
        public double Value { get; private set; }

        /// <summary>Gets the value rounded to the nearest integer, and up from the middle.</summary>
        public int IntegerValue => Round(Value);

        /// <summary>
        /// Gets or sets the value before the first animation. Setting it also sets <see cref="Value"/>, and stops the
        /// animation of this variable. As in MFC, the animation of the group counts as running until its time is over.
        /// </summary>
        public double DefaultValue
        {
            get => defaultValue;
            set
            {
                segments.Clear();
                defaultValue = Value = value;
            }
        }

        /// <summary>Gets the transitions for the next animation.</summary>
        public IReadOnlyList<WFCBaseTransition> Transitions => transitions;

        /// <summary>
        /// Adds a transition for the next animation, after those that were added before. It runs when the group is animated.
        /// </summary>
        /// <param name="transition">The transition.</param>
        /// <exception cref="InvalidOperationException">The transition already waits in a variable.</exception>
        public void AddTransition(WFCBaseTransition transition)
        {
            ArgumentNullException.ThrowIfNull(transition);
            if (transition.RelatedVariable is not null)
                throw new InvalidOperationException("The transition already belongs to a variable. Create one for each variable.");
            transition.RelatedVariable = this;
            transitions.Add(transition);
        }

        /// <summary>Removes the transitions that wait for the next animation. A running animation goes on.</summary>
        public void ClearTransitions()
        {
            foreach (WFCBaseTransition transition in transitions)
                transition.RelatedVariable = null;
            transitions.Clear();
        }

        /// <summary>Rounds a value to the nearest integer, and up from the middle.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The integer.</returns>
        public static int Round(double value) => (int)Math.Clamp(Math.Floor(value + 0.5), int.MinValue, int.MaxValue);

        /// <summary>Runs a transition from a time on, instead of what was scheduled for that time.</summary>
        /// <returns>The end of the transition.</returns>
        internal double Schedule(WFCStoryboard storyboard, WFCBaseTransition transition, double start, double? duration)
        {
            (double value, double velocity) = GetState(start, storyboard);
            for (int i = segments.Count - 1; i >= 0; i--)
            {
                Segment segment = segments[i];
                if (segment.End > start && segment.Storyboard != storyboard)
                    segment.Storyboard.Trim(this, start);
                if (segment.Start >= start)
                    segments.RemoveAt(i);
                else
                    segment.Trim(start);
            }
            Segment added = new(storyboard, start, transition.CreateInterpolator(value, velocity, duration));
            segments.Add(added);
            storyboard.SetEnd(this, added.End);
            return added.End;
        }

        /// <summary>Calculates the value at a time.</summary>
        internal void Update(double time)
        {
            Value = GetState(time, null).Value;
            segments.RemoveAll(segment => segment.End <= time);
        }

        /// <summary>Keeps the current value.</summary>
        internal void Stop() => segments.Clear();

        private (double Value, double Velocity) GetState(double time, WFCStoryboard? storyboard)
        {
            // Segments are in the order of their start.
            if (segments.FindLast(segment => segment.Start <= time + (segment.Storyboard == storyboard ? Tolerance : 0))
                is not { } current)
                return (Value, 0);
            // The end of an interrupted transition is before that of its curve.
            double length = current.IsTrimmed ? current.End - current.Start : current.Interpolator.Duration;
            double elapsed = time >= current.End ? length : Math.Clamp(time - current.Start, 0, length);
            // The next transition of the same animation continues with the velocity, unless there is a pause.
            bool moving = time < current.End || current.Storyboard == storyboard && time <= current.End + Tolerance;
            return (current.Interpolator.GetValue(elapsed), moving && length > 0 ? current.Interpolator.GetVelocity(elapsed) : 0);
        }
    }
}
