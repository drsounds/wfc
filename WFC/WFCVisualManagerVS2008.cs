namespace DrSounds.WFC
{
    /// <summary>The look of Visual Studio 2008: pale blue bars with a warm selection.</summary>
    public class WFCVisualManagerVS2008 : WFCVisualManager
    {
        /// <inheritdoc/>
        protected override WFCColorTable CreateColorTable() => new WFCThemeColorTable
        {
            MenuBar = new(0xDCE8F4, 0xC4D6E8),
            MenuBarText = 0x1E395B,
            ToolBar = new(0xF5F8FC, 0xE2EBF5, 0xCEDDEC),
            ToolBarBorder = 0x9AAFC5,
            ToolBarText = 0x1E395B,
            Overflow = new(0xE5EEF7, 0xC4D6E8),
            SeparatorColor = 0xA8B9CC,
            Grip = 0x839BB5,
            Selected = new(0xFFF9E5, 0xFFE9A8, 0xFFD66E),
            SelectedBorder = 0xD7B85A,
            Pressed = new(0xF6D789, 0xF5BD54),
            PressedBorder = 0xC49A35,
            Checked = new(0xFBE7AF, 0xF3CC70),
            MenuSelected = new(0xFFF3CF, 0xFFE29A),
            MenuOpen = new(0xF7FAFD, 0xE0EAF5),
            Menu = 0xFFFFFF,
            Border = 0x8498AD,
            Margin = new(0xF3F6FA, 0xE3EAF2),
            MarginLine = 0xC9D3DE,
            StatusBar = new(0xDCE8F4, 0xC4D6E8),
            StatusBarText = 0x1E395B,
            ActiveCaption = new(0xD5E6F7, 0x9CBCE0),
            ActiveText = 0x1E395B,
            InactiveCaption = new(0xE8EDF3, 0xCFD8E3),
            InactiveText = 0x44566A,
            Pane = 0xE5ECF4,
            PaneText = 0x1E395B,
            PaneLine = 0x9AAFC5,
            Rounded = true
        };
    }
}
