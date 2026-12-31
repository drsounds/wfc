namespace DrSounds.WFC
{
    /// <summary>The look of Visual Studio 2012: flat light-gray bars with a blue selection.</summary>
    public class WFCVisualManagerVS2012 : WFCVisualManager
    {
        /// <inheritdoc/>
        protected override WFCColorTable CreateColorTable() => new WFCThemeColorTable
        {
            MenuBar = new(0xF2F2F2),
            MenuBarText = 0x333333,
            ToolBar = new(0xF5F5F5, 0xEEEEEE, 0xE5E5E5),
            ToolBarBorder = 0xC8C8C8,
            ToolBarText = 0x333333,
            Overflow = new(0xE7E7E7, 0xD5D5D5),
            SeparatorColor = 0xC4C4C4,
            Grip = 0xA0A0A0,
            Selected = new(0xDCEBFA, 0xC7E0F4),
            SelectedBorder = 0x007ACC,
            Pressed = new(0xB9D7F1, 0x9CC8EC),
            PressedBorder = 0x007ACC,
            Checked = new(0xD4E7F7, 0xBBD8F0),
            MenuSelected = new(0xDCEBFA, 0xC7E0F4),
            MenuSelectedBorder = 0x9CC2E5,
            MenuOpen = new(0xFFFFFF),
            Menu = 0xFFFFFF,
            Border = 0xA6A6A6,
            Margin = new(0xF5F5F5, 0xE8E8E8),
            MarginLine = 0xD6D6D6,
            StatusBar = new(0xE6E6E6),
            StatusBarText = 0x333333,
            ActiveCaption = new(0xDCEBFA, 0xC7E0F4),
            ActiveText = 0x333333,
            InactiveCaption = new(0xEEEEEE),
            InactiveText = 0x666666,
            Pane = 0xF0F0F0,
            PaneText = 0x333333,
            PaneLine = 0xC8C8C8
        };
    }
}
