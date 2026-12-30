using System.ComponentModel;

namespace DrSounds.WFC
{
    /// <summary>The colors of <see cref="WFCVisualManagerOffice2010"/>.</summary>
    public enum WFCOffice2010Style
    {
        /// <summary>Silver, the default as in Office 2010.</summary>
        Silver,
        /// <summary>Blue.</summary>
        Blue,
        /// <summary>Black.</summary>
        Black
    }

    /// <summary>
    /// The look of Office 2010: softer bars than in Office 2007, and a pale yellow selection. MFC has no such class; the
    /// closest is <c>CMFCVisualManagerOffice2007</c>.
    /// </summary>
    public class WFCVisualManagerOffice2010 : WFCVisualManager
    {
        /// <summary>Initializes the visual manager with silver colors.</summary>
        public WFCVisualManagerOffice2010() : this(WFCOffice2010Style.Silver)
        {
        }

        /// <summary>Initializes the visual manager.</summary>
        /// <param name="style">The colors.</param>
        public WFCVisualManagerOffice2010(WFCOffice2010Style style)
        {
            if (!Enum.IsDefined(style))
                throw new InvalidEnumArgumentException(nameof(style), (int)style, typeof(WFCOffice2010Style));
            Style = style;
        }

        /// <summary>Gets the colors.</summary>
        public WFCOffice2010Style Style { get; }

        /// <inheritdoc/>
        protected override WFCColorTable CreateColorTable() => Style switch
        {
            WFCOffice2010Style.Blue => Create(
                menuBar: new(0xCFDDEE, 0xBBCEE6), text: 0x1E395B, toolBar: new(0xF2F7FD, 0xE3ECF8, 0xD5E2F2),
                toolBarText: 0x1E395B, border: 0x8BA0BC, separator: 0xA9BBD2, caption: new(0xDFE9F5, 0xC4D5EA),
                captionText: 0x1E395B, pane: 0xCFDDEE),
            WFCOffice2010Style.Black => Create(
                menuBar: new(0x7B7B7B, 0x5E5E5E), text: 0xFFFFFF, toolBar: new(0xCBCBCB, 0xBCBCBC, 0xACACAC),
                toolBarText: 0x000000, border: 0x3F3F3F, separator: 0x8A8A8A, caption: new(0xBEBEBE, 0xA0A0A0),
                captionText: 0x000000, pane: 0x717171),
            _ => Create(
                menuBar: new(0xF0F2F5, 0xE1E5EA), text: 0x3B3B3B, toolBar: new(0xFFFFFF, 0xF6F7F9, 0xE9ECF0),
                toolBarText: 0x3B3B3B, border: 0xB6BABF, separator: 0xC9CDD2, caption: new(0xF6F7F9, 0xDDE1E6),
                captionText: 0x3B3B3B, pane: 0xE9EDF1)
        };

        private static WFCThemeColorTable Create(WFCGradient menuBar, int text, WFCGradient toolBar, int toolBarText, int border,
            int separator, WFCGradient caption, int captionText, int pane) => new()
        {
            MenuBar = menuBar,
            MenuBarText = text,
            MenuBarSelectedText = 0x000000,
            ToolBar = toolBar,
            ToolBarText = toolBarText,
            ToolBarSelectedText = 0x000000,
            ToolBarBorder = border,
            Overflow = toolBar,
            SeparatorColor = separator,
            SeparatorShade = 0xF7F7F7,
            Grip = border,
            Selected = new(0xFFFCEA, 0xFEF3C0, 0xFDE78D),
            SelectedBorder = 0xEDC963,
            Pressed = new(0xF6D180, 0xFBDE8C, 0xFFE999),
            PressedBorder = 0xC28A30,
            Checked = new(0xFCE3A4, 0xFDDF8E, 0xFFE58A),
            MenuOpen = new(0xFFFFFF),
            Menu = 0xFFFFFF,
            Border = 0xA7ABB0,
            Margin = new(0xFFFFFF),
            MarginLine = 0xE2E4E7,
            StatusBar = menuBar,
            StatusBarText = text,
            ActiveCaption = new(0xFEF3C0, 0xFDE08A),
            InactiveCaption = caption,
            InactiveText = captionText,
            Pane = pane,
            PaneText = text,
            PaneLine = border,
            Rounded = true
        };
    }
}
