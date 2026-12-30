namespace DrSounds.WFC
{
    /// <summary>
    /// The look of applications on Windows 7, such as WordPad, like the MFC <c>CMFCVisualManagerWindows7</c> class: light
    /// blue bars, and a glossy selection with rounded corners. It looks the same on every version of Windows.
    /// </summary>
    public class WFCVisualManagerWindows7 : WFCVisualManager
    {
        /// <inheritdoc/>
        protected override WFCColorTable CreateColorTable() => new WFCThemeColorTable
        {
            MenuBar = new(0xF5F8FC, 0xDFE8F3),
            MenuBarText = 0x1E395B,
            ToolBar = new(0xFAFCFE, 0xEAF1FA, 0xDCE7F5),
            ToolBarBorder = 0xB8C9DE,
            ToolBarText = 0x1E395B,
            Overflow = new(0xEAF1FA, 0xC9D9EC),
            SeparatorColor = 0xB8C9DE,
            Grip = 0x9FB4CE,
            Selected = new(0xFCFDFF, 0xE4EFFD, 0xD0E3FB),
            SelectedBorder = 0x84ACDD,
            Pressed = new(0xDCEAFB, 0xC6DCF7, 0xAECDF2),
            PressedBorder = 0x569DE5,
            Checked = new(0xEEF5FE, 0xDCEAFC, 0xC9DFF9),
            MenuSelected = new(0xF3F8FE, 0xE4EFFD, 0xD9E8FB),
            MenuSelectedBorder = 0xAECFF7,
            MenuOpen = new(0xDCEAFB, 0xE9F1FB, 0xF0F0F0),
            Menu = 0xF0F0F0,
            Border = 0x979797,
            Margin = new(0xF0F0F0),
            MarginLine = 0xE2E3E3,
            StatusBar = new(0xF1F5FB, 0xDFE8F3),
            StatusBarText = 0x1E395B,
            ActiveCaption = new(0xE4F0FC, 0xBFD9F5),
            ActiveText = 0x1E395B,
            InactiveCaption = new(0xF5F8FC, 0xE1E9F3),
            InactiveText = 0x1E395B,
            Pane = 0xEAF1F9,
            PaneText = 0x1E395B,
            PaneLine = 0xA3B8D1,
            Glossy = true,
            Rounded = true
        };
    }
}
