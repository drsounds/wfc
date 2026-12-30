namespace DrSounds.WFC
{
    /// <summary>
    /// The look of Visual Studio 2005 on Windows XP, like the MFC <c>CMFCVisualManagerVS2005</c> class: sand-colored bars and a
    /// blue selection.
    /// </summary>
    public class WFCVisualManagerVS2005 : WFCVisualManager
    {
        /// <inheritdoc/>
        protected override WFCColorTable CreateColorTable() => new WFCThemeColorTable
        {
            MenuBar = new(0xE5E5D7, 0xF4F2E8),
            ToolBar = new(0xFAF9F5, 0xF0EEE2, 0xD7D3BC),
            ToolBarBorder = 0xA3A37C,
            Overflow = new(0xF3F2F0, 0xE2E1DB, 0x929276),
            SeparatorColor = 0xC5C2B8,
            Grip = 0xC1BEB3,
            Selected = new(0xC1D2EE),
            SelectedBorder = 0x316AC5,
            Pressed = new(0x98B5E2),
            PressedBorder = 0x316AC5,
            Checked = new(0xE1E6E8),
            MenuOpen = new(0xFBFBF9, 0xF7F5EF),
            Menu = 0xFCFCF9,
            Border = 0x8A867A,
            Margin = new(0xFEFEFB, 0xECE7E0, 0xBDBDA3),
            StatusBar = new(0xECE9D8),
            Disabled = 0xACA899,
            ActiveCaption = new(0x3B80ED, 0x316AC5),
            ActiveText = 0xFFFFFF,
            InactiveCaption = new(0xD8D5C4, 0xCCC5BA),
            Pane = 0xECE9D8,
            PaneText = 0x716F64,
            PaneLine = 0xACA899
        };
    }
}
