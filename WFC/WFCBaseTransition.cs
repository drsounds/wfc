namespace DrSounds.WFC
{
    /// <summary>
    /// A change of a <see cref="WFCAnimationVariable"/> over time, like the MFC <c>CBaseTransition</c> class.
    /// </summary>
    /// <remarks>
    /// Transitions of the same variable run one after another. Call <see cref="SetKeyframes"/> to start or end one together
    /// with transitions of other variables. To define your own, override <see cref="CreateInterpolator"/>.
    /// </remarks>
    public abstract class WFCBaseTransition
    {
        /// <summary>Gets the variable that waits to be animated with this transition, or null.</summary>
        public WFCAnimationVariable? RelatedVariable { get; internal set; }

        /// <summary>Gets the keyframe where this transition starts, or null if it follows the previous one.</summary>
        public WFCBaseKeyFrame? StartKeyframe { get; private set; }

        /// <summary>Gets the keyframe where this transition ends, or null if it has its own duration.</summary>
        public WFCBaseKeyFrame? EndKeyframe { get; private set; }

        /// <summary>Starts this transition at a keyframe, like <c>CBaseTransition::SetKeyframes</c>.</summary>
        /// <param name="start">
        /// The start, such as <see cref="WFCAnimationController.GetKeyframeStoryboardStart"/>. Null removes both keyframes.
        /// </param>
        /// <param name="end">
        /// The end, or null to keep the duration of the transition. The time between the keyframes replaces the duration.
        /// If it is before the start, the variable keeps its value.
        /// </param>
        /// <exception cref="ArgumentNullException">There is an end without a start, which MFC ignores.</exception>
        public void SetKeyframes(WFCBaseKeyFrame? start = null, WFCBaseKeyFrame? end = null)
        {
            if (end is not null)
                ArgumentNullException.ThrowIfNull(start);
            StartKeyframe = start;
            EndKeyframe = end;
        }

        /// <summary>Creates the curve when the animation is scheduled, like <c>CBaseTransition::Create</c>.</summary>
        /// <param name="initialValue">The value of the variable when the transition starts.</param>
        /// <param name="initialVelocity">
        /// The velocity of the variable when the transition starts. It is not 0 after another transition or when this
        /// animation replaces a running one.
        /// </param>
        /// <param name="duration">The time between the keyframes, or null for the duration of the transition itself.</param>
        /// <returns>The curve.</returns>
        protected internal abstract WFCInterpolator CreateInterpolator(double initialValue, double initialVelocity, double? duration);

        internal static double CheckDuration(double duration)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(duration);
            return CheckFinite(duration, nameof(duration));
        }

        internal static double CheckPositive(double value, string name)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value, name);
            return CheckFinite(value, name);
        }

        internal static double CheckFinite(double value, string name) =>
            double.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(name, value, "The number must be finite.");
    }
}
