namespace DrSounds.WFC
{
    /// <summary>How menus open and close, like the MFC <c>CMFCPopupMenu::ANIMATION_TYPE</c> enumeration.</summary>
    public enum WFCMenuAnimationType
    {
        /// <summary>Menus fade, unless the user has turned off the animation of menus in Windows.</summary>
        SystemDefault,
        /// <summary>Menus appear and disappear at once.</summary>
        None,
        /// <summary>Menus always fade in and out.</summary>
        Fade
    }
}
