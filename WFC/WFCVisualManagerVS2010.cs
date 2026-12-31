namespace DrSounds.WFC
{
    /// <summary>The look of Visual Studio 2010: blue-gray bars with an orange selection.</summary>
    public class WFCVisualManagerVS2010 : WFCVisualManager
    {
        /// <inheritdoc/>
        protected override WFCColorTable CreateColorTable() => new WFCThemeColorTable
        {
            MenuBar = new(0xD5DCE5, 0xBCC7D4),
            MenuBarText = 0x202B38,
            ToolBar = new(0xF4F6F8, 0xE1E6EC, 0xCCD4DE),
            ToolBarBorder = 0x9AA7B5,
            ToolBarText = 0x202B38,
            Overflow = new(0xD9E0E8, 0xAEBAC8),
            SeparatorColor = 0xA8B3C0,
            Grip = 0x8593A2,
            Selected = new(0xFFF6E7, 0xFFE0A6, 0xFFC65C),
            SelectedBorder = 0xD49A37,
            Pressed = new(0xF8D38D, 0xF5B84E),
            PressedBorder = 0xC48A2C,
            Checked = new(0xFBE6B8, 0xF2CB7A),
            MenuSelected = new(0xFFF1D1, 0xFFD987),
            MenuOpen = new(0xF8F9FA, 0xE4E8ED),
            Menu = 0xFFFFFF,
            Border = 0x778696,
            Margin = new(0xF1F3F5, 0xE0E5EA),
            MarginLine = 0xC8D0D8,
            StatusBar = new(0xD5DCE5, 0xBCC7D4),
            StatusBarText = 0x202B38,
            ActiveCaption = new(0xDDE5EE, 0xB9C8D8),
            ActiveText = 0x202B38,
            InactiveCaption = new(0xE6EAEE, 0xD1D8E0),
            InactiveText = 0x3E4A57,
            Pane = 0xE3E8ED,
            PaneText = 0x202B38,
            PaneLine = 0x9AA7B5
        };
    }
}
