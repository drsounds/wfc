using System.Runtime.CompilerServices;

namespace DrSounds.WFC
{
    /// <summary>
    /// A customizable visual manager that can also apply a style to window frames.
    /// </summary>
    /// <remarks>
    /// Override the color table, renderer, drawing methods, and window methods as needed, then install the style with
    /// <see cref="WFCVisualManager.SetDefaultManager(WFCVisualManager?)"/>. Window methods run on the window's UI thread.
    /// </remarks>
    public class WFCVisualStyle : WFCVisualManager
    {
        private sealed class WindowState
        {
            public WFCVisualStyle? Style;
        }

        private static readonly ConditionalWeakTable<Form, WindowState> windows = new();

        /// <summary>
        /// Applies the current style to a form. WFC calls this for its frames, dialogs, and MDI children; call it for
        /// other forms after configuring them, on their UI thread.
        /// </summary>
        /// <param name="window">The window to style.</param>
        public static void ApplyToWindow(Form window)
        {
            ArgumentNullException.ThrowIfNull(window);
            WFCVisualStyle? next = Current as WFCVisualStyle;
            if (!windows.TryGetValue(window, out WindowState? state))
            {
                if (next is null)
                    return;
                state = new WindowState();
                windows.Add(window, state);
                window.Disposed += WindowDisposed;
            }

            state.Style?.OnRemoveWindowStyle(window);
            state.Style = next;
            next?.OnApplyWindowStyle(window);
        }

        internal static void EnsureApplied(Form window)
        {
            WFCVisualStyle? current = Current as WFCVisualStyle;
            if (windows.TryGetValue(window, out WindowState? state) ? state.Style != current : current is not null)
                ApplyToWindow(window);
        }

        private static void WindowDisposed(object? sender, EventArgs e)
        {
            if (sender is Form window && windows.TryGetValue(window, out WindowState? state))
            {
                window.Disposed -= WindowDisposed;
                state.Style?.OnRemoveWindowStyle(window);
                windows.Remove(window);
            }
        }

        /// <summary>
        /// Applies the window's frame style. Called again after a manager or skin change; the previous application is removed
        /// first. The window can be a main frame, a dialog, or an MDI child.
        /// </summary>
        /// <param name="window">The window to style.</param>
        protected virtual void OnApplyWindowStyle(Form window)
        {
        }

        /// <summary>
        /// Removes changes and event handlers installed by <see cref="OnApplyWindowStyle"/>. The window may already be disposed.
        /// </summary>
        /// <param name="window">The window previously styled.</param>
        protected virtual void OnRemoveWindowStyle(Form window)
        {
        }
    }
}
