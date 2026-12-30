namespace DrSounds.WFC
{
    /// <summary>The status of an animation, like <c>UI_ANIMATION_STORYBOARD_STATUS</c>.</summary>
    public enum WFCStoryboardStatus
    {
        /// <summary>The animation is not scheduled yet.</summary>
        Building = 0,

        /// <summary>The animation is scheduled and has not started.</summary>
        Scheduled = 1,

        /// <summary>The animation was stopped by <see cref="WFCAnimationController.AbandonAllStoryboards"/>.</summary>
        Cancelled = 2,

        /// <summary>The animation is running.</summary>
        Playing = 3,

        /// <summary>A newer animation has taken over all variables.</summary>
        Truncated = 4,

        /// <summary>The animation has finished.</summary>
        Finished = 5
    }

    /// <summary>A scheduled animation of a group.</summary>
    internal sealed class WFCStoryboard(WFCAnimationGroup group, double start)
    {
        private readonly Dictionary<WFCAnimationVariable, double> ends = new();
        private readonly HashSet<WFCAnimationVariable> trimmed = new();

        public WFCAnimationGroup Group => group;
        public double Start => start;
        public double End => ends.Count == 0 ? start : ends.Values.Max();
        public bool IsTruncated => ends.Count > 0 && trimmed.Count == ends.Count;
        public WFCStoryboardStatus Status { get; set; }

        public void SetEnd(WFCAnimationVariable variable, double end) => ends[variable] = end;

        /// <summary>Another storyboard animates the variable from a time on.</summary>
        public void Trim(WFCAnimationVariable variable, double time)
        {
            ends[variable] = Math.Max(start, time);
            trimmed.Add(variable);
        }
    }
}
