using System.ComponentModel;

namespace DrSounds.WFC
{
    /// <summary>
    /// The colors of <see cref="WFCVisualManagerOffice2007"/>, like the <c>Style</c> enumeration of the MFC class.
    /// </summary>
    public enum WFCOffice2007Style
    {
        /// <summary>Blue, the default (<c>Office2007_LunaBlue</c>).</summary>
        LunaBlue,
        /// <summary>Black (<c>Office2007_ObsidianBlack</c>).</summary>
        ObsidianBlack,
        /// <summary>Silver (<c>Office2007_Silver</c>).</summary>
        Silver,
        /// <summary>Aqua (<c>Office2007_Aqua</c>).</summary>
        Aqua
    }

    /// <summary>
    /// The look of Office 2007, like the MFC <c>CMFCVisualManagerOffice2007</c> class: a glossy golden selection. The class is
    /// for menus and toolbars; WFC has no ribbon.
    /// </summary>
    /// <remarks>
    /// Pass the style to the constructor, instead of calling <c>CMFCVisualManagerOffice2007::SetStyle</c>.
    /// </remarks>
    public class WFCVisualManagerOffice2007 : WFCVisualManager
    {
        /// <summary>Initializes the visual manager with blue colors.</summary>
        public WFCVisualManagerOffice2007() : this(WFCOffice2007Style.LunaBlue)
        {
        }

        /// <summary>Initializes the visual manager.</summary>
        /// <param name="style">The colors.</param>
        public WFCVisualManagerOffice2007(WFCOffice2007Style style)
        {
            if (!Enum.IsDefined(style))
                throw new InvalidEnumArgumentException(nameof(style), (int)style, typeof(WFCOffice2007Style));
            Style = style;
        }

        /// <summary>Gets the colors.</summary>
        public WFCOffice2007Style Style { get; }

        /// <inheritdoc/>
        protected override WFCColorTable CreateColorTable() => Style switch
        {
            WFCOffice2007Style.ObsidianBlack => Create(
                menuBar: 0x535353, menuBarText: 0xFFFFFF, toolBar: new(0xDCE1E7, 0xC6CCD4, 0xB4BBC5), toolBarText: 0x000000,
                border: 0x4C535C, separator: 0x9199A4, overflow: new(0xB2B7BF, 0x81888F, 0x51565C),
                statusBar: new(0x6A6A6A, 0x3E3E3E), statusBarText: 0xFFFFFF, caption: new(0xF0F1F2, 0xBDC1C6),
                captionText: 0x000000),
            WFCOffice2007Style.Silver => Create(
                menuBar: 0xD0D4DD, menuBarText: 0x4C535C, toolBar: new(0xF3F4F6, 0xE1E4EA, 0xC8CCD5), toolBarText: 0x4C535C,
                border: 0x9499A3, separator: 0xA5ABB6, overflow: new(0xD5D9E1, 0xAEB3BE, 0x7C8290),
                statusBar: new(0xE6E9EE, 0xC5CAD4), statusBarText: 0x4C535C, caption: new(0xF8F8F9, 0xC7CBD1),
                captionText: 0x4C535C),
            WFCOffice2007Style.Aqua => Create(
                menuBar: 0xC9DDE2, menuBarText: 0x205867, toolBar: new(0xEDF6F8, 0xD6E8EC, 0xB3D1D9), toolBarText: 0x205867,
                border: 0x6FA3B0, separator: 0x90BAC5, overflow: new(0xB5D5DD, 0x7FB0BD, 0x4B8595),
                statusBar: new(0xDDEBEF, 0xB4D0D8), statusBarText: 0x205867, caption: new(0xE8F3F6, 0xB9D5DC),
                captionText: 0x205867),
            _ => Create(
                menuBar: 0xBFDBFF, menuBarText: 0x15428B, toolBar: new(0xE3EFFF, 0xD2E4FE, 0xB1D3FF), toolBarText: 0x15428B,
                border: 0x6F9DD9, separator: 0x9AC6FF, overflow: new(0xA7CCFB, 0x86B0E5, 0x6593CF),
                statusBar: new(0xD7E5F7, 0xACC9EE), statusBarText: 0x15428B, caption: new(0xE3EFFF, 0xAFD2FF),
                captionText: 0x15428B)
        };

        private static WFCThemeColorTable Create(int menuBar, int menuBarText, WFCGradient toolBar, int toolBarText, int border,
            int separator, WFCGradient overflow, WFCGradient statusBar, int statusBarText, WFCGradient caption,
            int captionText) => new()
        {
            MenuBar = new(menuBar),
            MenuBarText = menuBarText,
            MenuBarSelectedText = 0x000000,
            ToolBar = toolBar,
            ToolBarText = toolBarText,
            ToolBarSelectedText = 0x000000,
            ToolBarBorder = border,
            Overflow = overflow,
            SeparatorColor = separator,
            Grip = border,
            Selected = new(0xFFFDEB, 0xFFEEB5, 0xFFD86B),
            SelectedBorder = 0xDBCE99,
            Pressed = new(0xE0A05C, 0xFDBA74, 0xFC9A3C),
            PressedBorder = 0x8B7654,
            Checked = new(0xFDDCA6, 0xFCC67F, 0xFDAA4C),
            MenuSelected = new(0xFFFDEB, 0xFFE9A2, 0xFFD767),
            MenuOpen = toolBar,
            Menu = 0xFAFAFA,
            Border = 0x868686,
            Margin = new(0xE9EEEE),
            MarginLine = 0xC5C5C5,
            StatusBar = statusBar,
            StatusBarText = statusBarText,
            ActiveCaption = new(0xFFF2C8, 0xFFD676),
            InactiveCaption = caption,
            InactiveText = captionText,
            Pane = menuBar,
            PaneText = menuBarText,
            PaneLine = border,
            Glossy = true,
            Rounded = true
        };
    }
}
