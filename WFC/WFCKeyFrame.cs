namespace DrSounds.WFC
{
    /// <summary>
    /// A moment in an animation, like the MFC <c>CBaseKeyFrame</c> class. It is either a <see cref="WFCKeyFrame"/> or
    /// <see cref="WFCAnimationController.GetKeyframeStoryboardStart"/>.
    /// </summary>
    public class WFCBaseKeyFrame
    {
        internal WFCBaseKeyFrame()
        {
        }

        /// <summary>The start of every animation.</summary>
        internal static WFCBaseKeyFrame StoryboardStart { get; } = new();
    }

    /// <summary>
    /// The moment when a transition ends, or a time after another keyframe, like the MFC <c>CKeyFrame</c> class. Pass it to
    /// <see cref="WFCBaseTransition.SetKeyframes"/> of the transitions that start or end at this moment.
    /// </summary>
    public class WFCKeyFrame : WFCBaseKeyFrame
    {
        /// <summary>Initializes a keyframe at the end of a transition.</summary>
        /// <param name="transition">The transition, which must belong to the same group.</param>
        public WFCKeyFrame(WFCBaseTransition transition)
        {
            ArgumentNullException.ThrowIfNull(transition);
            Transition = transition;
        }

        /// <summary>Initializes a keyframe after another one.</summary>
        /// <param name="keyframe">The other keyframe.</param>
        /// <param name="offset">The seconds after the other keyframe.</param>
        public WFCKeyFrame(WFCBaseKeyFrame keyframe, double offset = 0)
        {
            ArgumentNullException.ThrowIfNull(keyframe);
            ArgumentOutOfRangeException.ThrowIfNegative(offset);
            ExistingKeyframe = keyframe;
            Offset = WFCBaseTransition.CheckFinite(offset, nameof(offset));
        }

        /// <summary>Gets the transition that ends at this keyframe, or null.</summary>
        public WFCBaseTransition? Transition { get; }

        /// <summary>Gets the keyframe before this one, or null.</summary>
        public WFCBaseKeyFrame? ExistingKeyframe { get; }

        /// <summary>Gets the seconds after <see cref="ExistingKeyframe"/>.</summary>
        public double Offset { get; }
    }
}
