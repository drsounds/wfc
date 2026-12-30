using System.Diagnostics;
#if WINDOWS
using Timer = System.Windows.Forms.Timer;
#else
using Timer = Majorsilence.Forms.Timer;
#endif

namespace DrSounds.WFC
{
    /// <summary>
    /// Runs the animations of a view, like the MFC <c>CAnimationController</c> class. It calculates the curves itself,
    /// without the Windows Animation API, so that it also works on macOS and Linux.
    /// </summary>
    /// <remarks>
    /// Call <see cref="SetRelatedWnd"/> and <see cref="EnableAnimationTimerEventHandler"/> to redraw the view during an
    /// animation. Without the timer, call <see cref="UpdateAnimationManager"/> before each picture. An animation takes over
    /// the variables that an earlier one still moves, from their current value and velocity.
    /// </remarks>
    public class WFCAnimationController : IDisposable
    {
        // As often as Windows Forms timers can tick.
        private const int TimerInterval = 15;

        private readonly SortedDictionary<int, WFCAnimationGroup> groups = new();
        private readonly List<WFCStoryboard> storyboards = new();
        private Control? relatedWnd;
        private Timer? timer;
        private bool busy;

        /// <summary>Gets the moment when every animation starts, for <see cref="WFCBaseTransition.SetKeyframes"/>.</summary>
        /// <returns>The keyframe, which is the same for all groups.</returns>
        public static WFCBaseKeyFrame GetKeyframeStoryboardStart() => WFCBaseKeyFrame.StoryboardStart;

        /// <summary>Gets whether an animation is running or scheduled.</summary>
        public bool IsAnimationInProgress => storyboards.Count > 0;

        /// <summary>Sets the control that is redrawn during an animation.</summary>
        /// <param name="control">The control, usually the view, or null.</param>
        public void SetRelatedWnd(Control? control) => relatedWnd = control;

        /// <summary>
        /// Updates the values with a timer while an animation runs, and redraws the control of <see cref="SetRelatedWnd"/>.
        /// </summary>
        /// <param name="enable">Whether to use the timer. It is off by default, as in MFC.</param>
        public void EnableAnimationTimerEventHandler(bool enable = true)
        {
            if (!enable)
            {
                timer?.Dispose();
                timer = null;
            }
            else if (timer is null)
            {
                timer = new Timer { Interval = TimerInterval };
                timer.Tick += Timer_Tick;
                timer.Enabled = busy;
            }
        }

        /// <summary>Adds an object to the group of its <see cref="WFCAnimation.GroupId"/>, which is created if needed.</summary>
        /// <param name="animation">The object.</param>
        /// <returns>The group.</returns>
        /// <exception cref="InvalidOperationException">The object belongs to another controller.</exception>
        public WFCAnimationGroup AddAnimationObject(WFCAnimation animation)
        {
            ArgumentNullException.ThrowIfNull(animation);
            if (animation.Controller is not null && animation.Controller != this)
                throw new InvalidOperationException("The object belongs to another controller.");
            if (!groups.TryGetValue(animation.GroupId, out WFCAnimationGroup? group))
                groups.Add(animation.GroupId, group = new WFCAnimationGroup(animation.GroupId));
            if (animation.Controller is null)
            {
                animation.Controller = this;
                group.Add(animation);
            }
            return group;
        }

        /// <summary>Removes an object, which keeps its current value.</summary>
        /// <param name="animation">The object.</param>
        public void RemoveAnimationObject(WFCAnimation animation)
        {
            ArgumentNullException.ThrowIfNull(animation);
            if (animation.Controller != this)
                return;
            foreach (WFCAnimationVariable variable in animation.Variables)
                variable.Stop();
            Detach(animation);
        }

        /// <summary>Removes a group and its objects, which keep their current values.</summary>
        /// <param name="groupId">The identifier of the group.</param>
        public void RemoveAnimationGroup(int groupId)
        {
            if (FindAnimationGroup(groupId) is not { } group)
                return;
            foreach (WFCAnimation animation in group.Objects.ToArray())
                RemoveAnimationObject(animation);
            groups.Remove(groupId);
        }

        /// <summary>Removes all groups and their objects, which keep their current values.</summary>
        public void RemoveAllAnimationGroups()
        {
            foreach (int groupId in groups.Keys.ToArray())
                RemoveAnimationGroup(groupId);
        }

        /// <summary>Finds a group.</summary>
        /// <param name="groupId">The identifier of the group.</param>
        /// <returns>The group, or null if no object was added to it.</returns>
        public WFCAnimationGroup? FindAnimationGroup(int groupId) => groups.GetValueOrDefault(groupId);

        /// <summary>Creates a keyframe at the end of a transition.</summary>
        /// <param name="groupId">
        /// The group of the transition. A keyframe does not have to be stored in the group, unlike in MFC, so
        /// <c>new WFCKeyFrame(transition)</c> is the same.
        /// </param>
        /// <param name="transition">The transition.</param>
        /// <returns>The keyframe.</returns>
        public WFCKeyFrame CreateKeyframe(int groupId, WFCBaseTransition transition)
        {
            CheckGroup(groupId);
            return new WFCKeyFrame(transition);
        }

        /// <summary>Creates a keyframe after another one.</summary>
        /// <param name="groupId">The group of the other keyframe.</param>
        /// <param name="keyframe">The other keyframe, such as <see cref="GetKeyframeStoryboardStart"/>.</param>
        /// <param name="offset">The seconds after the other keyframe.</param>
        /// <returns>The keyframe.</returns>
        public WFCKeyFrame CreateKeyframe(int groupId, WFCBaseKeyFrame keyframe, double offset = 0)
        {
            CheckGroup(groupId);
            return new WFCKeyFrame(keyframe, offset);
        }

        /// <summary>Starts the transitions that were added to the objects of a group.</summary>
        /// <param name="groupId">The identifier of the group.</param>
        /// <param name="scheduleNow">False to wait until <see cref="ScheduleGroup"/> is called.</param>
        /// <returns>Whether the group exists.</returns>
        /// <exception cref="InvalidOperationException">A keyframe depends on itself or on a transition outside the group.</exception>
        public bool AnimateGroup(int groupId, bool scheduleNow = true)
        {
            if (FindAnimationGroup(groupId) is not { } group)
                return false;
            group.IsPrepared = true;
            return !scheduleNow || ScheduleGroup(groupId);
        }

        /// <summary>Starts a group after <see cref="AnimateGroup"/> was called without scheduling it.</summary>
        /// <param name="groupId">The identifier of the group.</param>
        /// <param name="time">The start on the clock of <see cref="GetTime"/>, or 0 to start now.</param>
        /// <returns>Whether the group exists and was prepared.</returns>
        /// <exception cref="InvalidOperationException">A keyframe depends on itself or on a transition outside the group.</exception>
        public bool ScheduleGroup(int groupId, double time = 0)
        {
            if (FindAnimationGroup(groupId) is not { IsPrepared: true } group)
                return false;
            group.IsPrepared = false;
            OnBeforeAnimationStart(group);
            WFCStoryboard storyboard = group.Schedule(time == 0 ? GetTime() : time);
            storyboards.Add(storyboard);
            OnAfterSchedule(group);
            SetStatus(storyboard, WFCStoryboardStatus.Scheduled);
            UpdateManagerStatus();
            return true;
        }

        /// <summary>
        /// Stops all animations. The objects keep their current values. This is
        /// <c>GetUIAnimationManager()->AbandonAllStoryboards()</c> in MFC.
        /// </summary>
        public void AbandonAllStoryboards()
        {
            WFCStoryboard[] abandoned = storyboards.ToArray();
            storyboards.Clear();
            foreach (WFCAnimationVariable variable in groups.Values.SelectMany(group => group.Variables))
                variable.Stop();
            foreach (WFCStoryboard storyboard in abandoned)
                SetStatus(storyboard, WFCStoryboardStatus.Cancelled);
            UpdateManagerStatus();
        }

        /// <summary>
        /// Calculates the values of all objects for the current time. The timer does this if it is enabled.
        /// </summary>
        public void UpdateAnimationManager()
        {
            double time = GetTime();
            // The overridable methods may start other animations, so nothing here may change while they run.
            List<(WFCAnimationGroup Group, WFCAnimation Animation, WFCAnimationVariable Variable, double Previous)> changed = new();
            foreach (WFCAnimationGroup group in groups.Values)
            {
                foreach (WFCAnimation animation in group.Objects)
                {
                    foreach (WFCAnimationVariable variable in animation.Variables)
                    {
                        double previous = variable.Value;
                        variable.Update(time);
                        if (variable.Value != previous)
                            changed.Add((group, animation, variable, previous));
                    }
                }
            }
            WFCStoryboard[] started = storyboards
                .Where(storyboard => storyboard.Status == WFCStoryboardStatus.Scheduled && storyboard.Start <= time).ToArray();
            WFCStoryboard[] ended = storyboards.Where(storyboard => storyboard.Start <= time && storyboard.End <= time).ToArray();
            storyboards.RemoveAll(ended.Contains);

            foreach (WFCStoryboard storyboard in started)
                SetStatus(storyboard, WFCStoryboardStatus.Playing);
            foreach ((WFCAnimationGroup group, WFCAnimation animation, WFCAnimationVariable variable, double previous) in changed)
                OnAnimationValueChanged(group, animation, variable, variable.Value, previous);
            foreach (WFCStoryboard storyboard in ended)
                SetStatus(storyboard, storyboard.IsTruncated ? WFCStoryboardStatus.Truncated : WFCStoryboardStatus.Finished);
            UpdateManagerStatus();
        }

        /// <summary>Gets the time of the animations, like <c>IUIAnimationTimer::GetTime</c>.</summary>
        /// <returns>Seconds that only increase. Override this to control the time, for example in a test.</returns>
        public virtual double GetTime() => (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;

        /// <summary>Called before an animation starts. Transitions can still be added.</summary>
        /// <param name="group">The group.</param>
        protected virtual void OnBeforeAnimationStart(WFCAnimationGroup group)
        {
        }

        /// <summary>Called after an animation is scheduled. The base implementation removes its transitions, as in MFC.</summary>
        /// <param name="group">The group.</param>
        protected virtual void OnAfterSchedule(WFCAnimationGroup group) => group.RemoveTransitions();

        /// <summary>
        /// Called when an animation starts, finishes, or is stopped. It is called for all groups, without
        /// <c>EnableStoryboardEventHandler</c>. You can start the next animation here.
        /// </summary>
        /// <param name="group">The group.</param>
        /// <param name="newStatus">The new status.</param>
        /// <param name="previousStatus">The status before.</param>
        protected virtual void OnStoryboardStatusChanged(WFCAnimationGroup group, WFCStoryboardStatus newStatus,
            WFCStoryboardStatus previousStatus)
        {
        }

        /// <summary>
        /// Called when the first animation starts and when the last one ends, without <c>EnableAnimationManagerEvent</c>.
        /// The base implementation redraws the related control.
        /// </summary>
        /// <param name="isBusy">Whether an animation is running or scheduled.</param>
        protected virtual void OnAnimationManagerStatusChanged(bool isBusy) => InvalidateRelatedWnd();

        /// <summary>
        /// Called for each value that an update has changed, without <c>EnableValueChangedEvent</c>. Compare
        /// <see cref="WFCAnimationVariable.Round"/> of both values for <c>OnAnimationIntegerValueChanged</c>.
        /// </summary>
        /// <param name="group">The group of the object.</param>
        /// <param name="animation">The object.</param>
        /// <param name="variable">The variable of the object.</param>
        /// <param name="newValue">The new value.</param>
        /// <param name="previousValue">The value before.</param>
        protected virtual void OnAnimationValueChanged(WFCAnimationGroup group, WFCAnimation animation,
            WFCAnimationVariable variable, double newValue, double previousValue)
        {
        }

        /// <summary>Called by the timer before it updates the values.</summary>
        protected virtual void OnAnimationTimerPreUpdate()
        {
        }

        /// <summary>Called by the timer after it has updated the values. The base implementation redraws the related control.</summary>
        protected virtual void OnAnimationTimerPostUpdate() => InvalidateRelatedWnd();

        /// <summary>Stops the timer.</summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>Stops the timer.</summary>
        /// <param name="disposing">Whether <see cref="Dispose()"/> was called.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
                EnableAnimationTimerEventHandler(false);
        }

        /// <summary>Takes an object out of its group without stopping it.</summary>
        internal void Detach(WFCAnimation animation)
        {
            FindAnimationGroup(animation.GroupId)?.Remove(animation);
            animation.Controller = null;
        }

        private void CheckGroup(int groupId)
        {
            if (!groups.ContainsKey(groupId))
                throw new ArgumentException($"No object was added to group {groupId}.", nameof(groupId));
        }

        private void SetStatus(WFCStoryboard storyboard, WFCStoryboardStatus status)
        {
            WFCStoryboardStatus previous = storyboard.Status;
            storyboard.Status = status;
            OnStoryboardStatusChanged(storyboard.Group, status, previous);
        }

        private void UpdateManagerStatus()
        {
            if (busy == IsAnimationInProgress)
                return;
            busy = IsAnimationInProgress;
            if (timer is not null)
                timer.Enabled = busy;
            OnAnimationManagerStatusChanged(busy);
        }

        private void InvalidateRelatedWnd()
        {
            if (relatedWnd is { IsDisposed: false })
                relatedWnd.Invalidate();
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            // The view was closed without disposing the controller.
            if (relatedWnd is { IsDisposed: true })
            {
                timer?.Stop();
                return;
            }
            OnAnimationTimerPreUpdate();
            UpdateAnimationManager();
            OnAnimationTimerPostUpdate();
        }
    }
}
