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

        /// <summary>
        /// Opens the dialog where the user can choose a tint and an accent for the colors of the application. The choice is
        /// saved in the user's <see cref="WFCApp.ProfileDirectory"/>, and used again when the application starts.
        /// </summary>
        /// <remarks><see cref="WFCCommand.ViewSkin"/> does the same.</remarks>
        public void ShowSkinDialog()
        {
            using WFCSkinDialog dialog = new(App);
            dialog.ShowDialog(this);
        }

        internal void NotifyChangeVisualManager()
        {
            UpdateThemedFrame();
            OnChangeVisualManager();
        }

#if WINDOWS
        /// <inheritdoc/>
        protected override void OnSystemColorsChanged(EventArgs e)
        {
            // The user may have turned high contrast on or off.
            WFCVisualManager.Apply();
            WFCVisualManager.NotifyFrames();
            base.OnSystemColorsChanged(e);
        }
#endif
    }
}
