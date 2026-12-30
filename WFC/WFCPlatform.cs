#if WINDOWS
global using WFCHost = System.Windows.Forms.Control;
#else
global using WFCHost = System.ComponentModel.Component;
#endif

namespace DrSounds.WFC
{
    /// <summary>
    /// The differences between Windows Forms and Majorsilence.Forms, which WFC uses on macOS and Linux. There a
    /// <see cref="Form"/> is not a <see cref="Control"/>, so <c>WFCHost</c> is the type of anything that holds a document.
    /// </summary>
    internal static class WFCPlatform
    {
#if WINDOWS
        /// <summary>The height of the caption of a floating toolbar.</summary>
        public static int ToolWindowCaptionHeight => SystemInformation.ToolWindowCaptionHeight;

        /// <summary>Occurs when the application has handled its messages.</summary>
        public static event EventHandler Idle
        {
            add => Application.Idle += value;
            remove => Application.Idle -= value;
        }

        public static void AddDisposed(ToolStripItem item, EventHandler handler) => item.Disposed += handler;
        public static void RemoveDisposed(ToolStripItem item, EventHandler handler) => item.Disposed -= handler;
#else
        public static int ToolWindowCaptionHeight => SystemInformation.CaptionHeight;

        private const int IdleInterval = 100;
        private static EventHandler? idle;
        private static Majorsilence.Forms.Timer? idleTimer;

        /// <summary>Occurs regularly, because Majorsilence.Forms does not raise Application.Idle by itself.</summary>
        public static event EventHandler Idle
        {
            add
            {
                Application.Idle += value;
                idle += value;
                if (idleTimer is not null)
                    return;
                idleTimer = new Majorsilence.Forms.Timer { Interval = IdleInterval };
                idleTimer.Tick += (_, e) => idle?.Invoke(null, e);
                idleTimer.Start();
            }
            remove
            {
                Application.Idle -= value;
                idle -= value;
                if (idle is not null)
                    return;
                idleTimer?.Dispose();
                idleTimer = null;
            }
        }

        // Majorsilence.Forms does not tell when an item is disposed. The references then live as long as the frame.
        public static void AddDisposed(ToolStripItem item, EventHandler handler)
        {
        }

        public static void RemoveDisposed(ToolStripItem item, EventHandler handler)
        {
        }

        extension(System.ComponentModel.Component host)
        {
            /// <summary>The document of a host.</summary>
            public object? Tag => host is Form form ? form.Tag : ((Control)host).Tag;

            public Control.ControlCollection Controls => host is Form form ? form.Controls : ((Control)host).Controls;

            public string Text
            {
                get => host is Form form ? form.Text : ((Control)host).Text;
                set
                {
                    if (host is Form form)
                        form.Text = value;
                    else
                        ((Control)host).Text = value;
                }
            }
        }
#endif
    }
}
