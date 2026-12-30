using System.ComponentModel;

namespace DrSounds.WFC
{
    /// <summary>The colors of <see cref="WFCVisualManagerOffice2003"/>, which are those of the themes of Windows XP.</summary>
    public enum WFCOffice2003Style
    {
        /// <summary>Blue, the default.</summary>
        Blue,
        /// <summary>Olive green.</summary>
        Olive,
        /// <summary>Silver.</summary>
        Silver
    }

    /// <summary>
    /// The look of Office 2003, like the MFC <c>CMFCVisualManagerOffice2003</c> class: toolbars with gradients, and an orange
    /// selection.
    /// </summary>
    /// <remarks>MFC takes the colors from the theme of Windows XP. Here you choose them.</remarks>
    public class WFCVisualManagerOffice2003 : WFCVisualManager
    {
        /// <summary>Initializes the visual manager with blue colors.</summary>
        public WFCVisualManagerOffice2003() : this(WFCOffice2003Style.Blue)
        {
        }

        /// <summary>Initializes the visual manager.</summary>
        /// <param name="style">The colors.</param>
        public WFCVisualManagerOffice2003(WFCOffice2003Style style)
        {
            if (!Enum.IsDefined(style))
                throw new InvalidEnumArgumentException(nameof(style), (int)style, typeof(WFCOffice2003Style));
            Style = style;
        }

        /// <summary>Gets the colors.</summary>
        public WFCOffice2003Style Style { get; }

        /// <inheritdoc/>
        protected override WFCColorTable CreateColorTable() => Style switch
        {
            WFCOffice2003Style.Olive => Create(
                menuBar: new(0xD9D9A7, 0xF2F1E4), toolBar: new(0xFFFFED, 0xCEDCA7, 0xB5C48F),
                overflow: new(0xBACC96, 0x8DA06B, 0x60776B), border: 0x60805C, separator: 0x608058, light: 0xF4F7DE,
                grip: 0x515E33, selectedBorder: 0x3F5D38, menuOpen: new(0xEDF0D6, 0xB5C48F), menu: 0xF4F4EE,
                menuBorder: 0x758D5E),
            WFCOffice2003Style.Silver => Create(
                menuBar: new(0xD7D7E5, 0xF3F3F7), toolBar: new(0xF9F9FF, 0xE1E2EC, 0x9391B0),
                overflow: new(0xBAB9CE, 0x9C9BB4, 0x767492), border: 0x7C7C94, separator: 0x6E6D8F, light: 0xFFFFFF,
                grip: 0x545475, selectedBorder: 0x4B4B6F, menuOpen: new(0xE8E9F2, 0xACAAC2), menu: 0xFDFAFF,
                menuBorder: 0x7C7C94),
            _ => Create(
                menuBar: new(0x9EBEF5, 0xC4DAFA), toolBar: new(0xE3EFFF, 0xCBE1FC, 0x7BA4E0),
                overflow: new(0x7FB1FA, 0x527FD0, 0x003591), border: 0x3B619C, separator: 0x6A8CCB, light: 0xF1F9FF,
                grip: 0x274176, selectedBorder: 0x000080, menuOpen: new(0xE3EFFF, 0x7BA4E0), menu: 0xF6F6F6,
                menuBorder: 0x002D96)
        };

        private static WFCThemeColorTable Create(WFCGradient menuBar, WFCGradient toolBar, WFCGradient overflow, int border,
            int separator, int light, int grip, int selectedBorder, WFCGradient menuOpen, int menu, int menuBorder) => new()
        {
            MenuBar = menuBar,
            ToolBar = toolBar,
            ToolBarBorder = border,
            Overflow = overflow,
            SeparatorColor = separator,
            SeparatorShade = light,
            Grip = grip,
            Selected = new(0xFFFFDE, 0xFFE1AC, 0xFFCB88),
            SelectedBorder = selectedBorder,
            Pressed = new(0xFE803E, 0xFFB16D, 0xFFDF9A),
            PressedBorder = selectedBorder,
            Checked = new(0xFFDF9A, 0xFFC374, 0xFFA64C),
            MenuSelected = new(0xFFEEC2),
            MenuOpen = menuOpen,
            Menu = menu,
            Border = menuBorder,
            Margin = toolBar,
            StatusBar = menuBar,
            ActiveCaption = new(0xFFDF9A, 0xFFC374, 0xFFA64C),
            InactiveCaption = toolBar,
            Pane = ToRgb(menuBar.End),
            PaneLine = border
        };

        private static int ToRgb(Color color) => color.ToArgb() & 0xFFFFFF;
    }
}
