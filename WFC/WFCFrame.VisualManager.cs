namespace DrSounds.WFC
{
    public partial class WFCFrame
    {
        /// <summary>
        /// Called when the application has changed its <see cref="WFCVisualManager"/>, like
        /// <c>CFrameWndEx::OnChangeVisualManager</c>. The menus, toolbars, and panes have been updated already; override this
        /// to change your own controls.
        /// </summary>
        protected virtual void OnChangeVisualManager()
        {
        }

        internal void NotifyChangeVisualManager() => OnChangeVisualManager();

#if WINDOWS
        /// <inheritdoc/>
        protected override void OnSystemColorsChanged(EventArgs e)
        {
            // The user may have turned high contrast on or off.
            WFCVisualManager.Apply();
            base.OnSystemColorsChanged(e);
        }
#endif
    }
}
