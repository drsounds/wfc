#if WINDOWS
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Timer = System.Windows.Forms.Timer;
#endif

namespace DrSounds.WFC
{
    /// <summary>The settings of all menus of the application, like the static members of the MFC <c>CMFCPopupMenu</c> class.</summary>
    /// <remarks>
    /// The menus, submenus, and context menus in a <see cref="WFCFrame"/> or a <see cref="WFCDialog"/> fade in and out by
    /// themselves. Call <see cref="EnableAnimation"/> for a menu that is not in one of these. On macOS and Linux, menus do
    /// not fade.
    /// </remarks>
    public static class WFCPopupMenu
    {
        private static WFCMenuAnimationType animationType;
        private static int animationDuration = 175;

        /// <summary>Sets how menus open and close, like <c>CMFCPopupMenu::SetAnimationType</c>.</summary>
        /// <param name="type">The animation. The default is <see cref="WFCMenuAnimationType.SystemDefault"/>.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="type"/> is not a member of the enumeration.</exception>
        public static void SetAnimationType(WFCMenuAnimationType type)
        {
            if (!Enum.IsDefined(type))
                throw new ArgumentOutOfRangeException(nameof(type));
            animationType = type;
        }

        /// <summary>Gets how menus open and close, like <c>CMFCPopupMenu::GetAnimationType</c>.</summary>
        /// <returns>The value of <see cref="SetAnimationType"/>.</returns>
        public static WFCMenuAnimationType GetAnimationType() => animationType;

        /// <summary>Sets how long a menu fades. MFC has <c>SetAnimationSpeed</c>, which is the time of one step.</summary>
        /// <param name="milliseconds">The duration. The default is 175.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="milliseconds"/> is not positive.</exception>
        public static void SetAnimationDuration(int milliseconds)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(milliseconds);
            animationDuration = milliseconds;
        }

        /// <summary>Gets how long a menu fades.</summary>
        /// <returns>The duration in milliseconds.</returns>
        public static int GetAnimationDuration() => animationDuration;

        /// <summary>
        /// Lets a menu fade, or the menus of the items of a menu bar or toolbar. This is only needed for a strip outside a
        /// <see cref="WFCFrame"/> or <see cref="WFCDialog"/>, and for a <see cref="ContextMenuStrip"/> that is shown from code.
        /// </summary>
        /// <param name="strip">The menu, menu bar, or toolbar.</param>
        public static void EnableAnimation(ToolStrip strip)
        {
            ArgumentNullException.ThrowIfNull(strip);
#if WINDOWS
            Attach(strip);
#endif
        }

#if WINDOWS
        /// <summary>The controls and items whose events are handled already.</summary>
        private static readonly ConditionalWeakTable<Component, object> attached = new();

        private static bool IsAnimationEnabled => animationType switch
        {
            WFCMenuAnimationType.SystemDefault =>
                SystemInformation.UIEffectsEnabled && SystemInformation.IsMenuAnimationEnabled,
            WFCMenuAnimationType.Fade => true,
            _ => false
        };

        /// <summary>Lets the menus of a window fade, including those of controls that are added later.</summary>
        internal static void Attach(Control control)
        {
            if (!attached.TryAdd(control, control))
                return;

            control.ContextMenuStripChanged += (_, _) => AttachContextMenu(control);
            AttachContextMenu(control);
            control.ControlAdded += (_, e) =>
            {
                if (e.Control is not null)
                    Attach(e.Control);
            };
            foreach (Control child in control.Controls)
                Attach(child);

            if (control is not ToolStrip strip)
                return;
            strip.ItemAdded += (_, e) =>
            {
                if (e.Item is not null)
                    Attach(e.Item);
            };
            foreach (ToolStripItem item in strip.Items)
                Attach(item);
            if (strip is ToolStripDropDown menu)
                _ = new Fader(menu);
            else
                Attach(strip.OverflowButton);
        }

        private static void AttachContextMenu(Control control)
        {
            if (control.ContextMenuStrip is { } menu)
                Attach(menu);
        }

        private static void Attach(ToolStripItem item)
        {
            // The menu of an item is created when it is first used, and can be replaced.
            if (item is ToolStripDropDownItem owner && attached.TryAdd(owner, owner))
                owner.DropDownOpening += (_, _) => Attach(owner.DropDown);
        }

        /// <summary>Fades one menu. Its events keep this object alive.</summary>
        private sealed class Fader
        {
            // As often as Windows Forms timers can tick.
            private const int TimerInterval = 15;

            private readonly ToolStripDropDown menu;
            private Timer? timer;
            private long started;

            public Fader(ToolStripDropDown menu)
            {
                this.menu = menu;
                menu.Opening += Menu_Opening;
                menu.Closing += Menu_Closing;
                menu.Disposed += (_, _) => StopTimer();
            }

            /// <summary>Whether the opacity of the menu is changed here.</summary>
            private bool IsFading => timer is not null;

            /// <summary>
            /// Whether the menu may fade. A menu that the application made transparent, or gave a shape, stays as it is, and
            /// so does a menu inside another window, such as in the designer.
            /// </summary>
            private bool CanFade => IsAnimationEnabled && menu.TopLevel && menu.Region is null
                && (IsFading || menu.Opacity >= 1);

            private void Menu_Opening(object? sender, CancelEventArgs e)
            {
                if (e.Cancel || !CanFade)
                {
                    Finish();
                    return;
                }
                StopTimer();
                started = 0;
                menu.Opacity = 0;
                // The first tick is after the menu was shown and drawn, or after another handler cancelled it.
                timer = new Timer { Interval = TimerInterval };
                timer.Tick += Timer_Tick;
                timer.Start();
            }

            private void Timer_Tick(object? sender, EventArgs e)
            {
                if (started == 0)
                    started = Stopwatch.GetTimestamp();
                double progress = Stopwatch.GetElapsedTime(started).TotalMilliseconds / animationDuration;
                if (progress >= 1 || !menu.Visible)
                    Finish();
                else
                    menu.Opacity = progress;
            }

            private void Menu_Closing(object? sender, ToolStripDropDownClosingEventArgs e)
            {
                // If another handler cancels this, a picture of the menu fades on top of the menu, which is invisible.
                if (!e.Cancel && menu.Visible && CanFade)
                    WFCMenuFadeOut.Start(menu, animationDuration);
            }

            private void Finish()
            {
                if (!IsFading)
                    return;
                StopTimer();
                menu.Opacity = 1;
            }

            private void StopTimer()
            {
                timer?.Dispose();
                timer = null;
            }
        }
#endif
    }
}
