namespace DrSounds.WFC
{
    /// <summary>
    /// The colors of a <see cref="WFCVisualManager"/>: those of Windows Forms for menus and toolbars, and more for text and
    /// for dockable panes. The defaults are the colors of Windows.
    /// </summary>
    /// <remarks>
    /// To make a theme of your own, derive from this class, and return it from
    /// <see cref="WFCVisualManager.CreateColorTable"/>.
    /// </remarks>
    public class WFCColorTable : ProfessionalColorTable
    {
        /// <summary>Gets the color of the text in the menu bar.</summary>
        public virtual Color MenuStripText => SystemColors.ControlText;

        /// <summary>Gets the color of the text in the menu bar while the mouse is over it.</summary>
        public virtual Color MenuStripSelectedText => MenuStripText;

        /// <summary>Gets the color of the text in open menus, also for a title in the menu bar whose menu is open.</summary>
        public virtual Color MenuText => SystemColors.ControlText;

        /// <summary>Gets the color of the text of the selected item in open menus.</summary>
        public virtual Color MenuSelectedText => MenuText;

        /// <summary>Gets the color of the text in toolbars.</summary>
        public virtual Color ToolStripText => SystemColors.ControlText;

        /// <summary>Gets the color of the text of a toolbar button that is checked, pressed, or under the mouse.</summary>
        public virtual Color ToolStripSelectedText => ToolStripText;

        /// <summary>Gets the color of the text in the status bar.</summary>
        public virtual Color StatusStripText => SystemColors.ControlText;

        /// <summary>Gets the color of the text of disabled menu items and buttons.</summary>
        public virtual Color DisabledText => SystemColors.GrayText;

        /// <summary>Gets the color of the text of disabled items in the menu bar, toolbars, and the status bar.</summary>
        public virtual Color ToolStripDisabledText => DisabledText;

        /// <summary>Gets the color of the text next to a toolbar in a rebar, or an empty color for that of the rebar.</summary>
        public virtual Color ToolStripPanelText => Color.Empty;

        /// <summary>
        /// Gets the color of the line between the images and the texts of a menu, or an empty color for no line.
        /// </summary>
        public virtual Color ImageMarginSeparator => Color.Empty;

        /// <summary>
        /// Gets whether buttons shine, as in Office 2007: the middle color is just above the center, and the end
        /// color just below it.
        /// </summary>
        public virtual bool GlossyButtons => false;

        /// <summary>Gets whether the selection of menu items and buttons has rounded corners.</summary>
        public virtual bool RoundedButtons => false;

        /// <summary>Gets the first color of the caption of the pane with the focus.</summary>
        public virtual Color ActiveCaptionGradientBegin => SystemColors.ActiveCaption;

        /// <summary>Gets the last color of the caption of the pane with the focus.</summary>
        public virtual Color ActiveCaptionGradientEnd => ActiveCaptionGradientBegin;

        /// <summary>Gets the color of the text in the caption of the pane with the focus.</summary>
        public virtual Color ActiveCaptionText => SystemColors.ActiveCaptionText;

        /// <summary>Gets the first color of the caption of other panes.</summary>
        public virtual Color InactiveCaptionGradientBegin => SystemColors.InactiveCaption;

        /// <summary>Gets the last color of the caption of other panes.</summary>
        public virtual Color InactiveCaptionGradientEnd => InactiveCaptionGradientBegin;

        /// <summary>Gets the color of the text in the caption of other panes.</summary>
        public virtual Color InactiveCaptionText => SystemColors.InactiveCaptionText;

        /// <summary>Gets the color of a caption button under the mouse.</summary>
        public virtual Color CaptionButtonSelected => SystemColors.ControlLight;

        /// <summary>Gets the color of a pressed caption button.</summary>
        public virtual Color CaptionButtonPressed => SystemColors.ControlDark;

        /// <summary>Gets the color of the symbol of a caption button that is pressed or under the mouse.</summary>
        public virtual Color CaptionButtonSelectedText => SystemColors.ControlText;

        /// <summary>Gets the color between and around panes, and behind their tabs.</summary>
        public virtual Color PaneBackground => SystemColors.Control;

        /// <summary>Gets the color of the lines around tabs.</summary>
        public virtual Color PaneBorder => SystemColors.ControlDark;

        /// <summary>Gets the color of the text on the tabs of panes.</summary>
        public virtual Color PaneTabText => SystemColors.ControlText;

        /// <summary>Gets the color of the selected tab of combined panes.</summary>
        public virtual Color PaneTabSelected => SystemColors.Window;

        /// <summary>Gets the color of the text on the selected tab.</summary>
        public virtual Color PaneTabSelectedText => SystemColors.ControlText;

        /// <summary>Gets the color of the tab of a pane that hides at the side of the frame.</summary>
        public virtual Color AutoHideTab => PaneBackground;

        /// <summary>Gets the color of that tab while its pane is open.</summary>
        public virtual Color AutoHideTabSelected => SystemColors.ControlLightLight;

        /// <summary>
        /// Gets the color of the title bar and the borders of a frame with <see cref="WFCFrame.UseThemedFrame"/> at the left.
        /// The default is that of the menu bar.
        /// </summary>
        public virtual Color FrameGradientBegin => MenuStripGradientBegin;

        /// <summary>Gets the color of the title bar and the borders of such a frame at the right.</summary>
        public virtual Color FrameGradientEnd => MenuStripGradientEnd;

        /// <summary>Gets the color of the text and the buttons in the title bar of such a frame.</summary>
        public virtual Color FrameText => MenuStripText;

        /// <summary>Gets the color of the text in the title bar while another window is active.</summary>
        public virtual Color InactiveFrameText =>
            WFCDrawing.Mix(FrameText, WFCDrawing.Mix(FrameGradientBegin, FrameGradientEnd));

        /// <summary>Gets the color of the line around such a frame.</summary>
        public virtual Color FrameBorder => WFCDrawing.Mix(FrameText, FrameGradientEnd);

        /// <summary>Gets the color of the line around such a frame while another window is active.</summary>
        public virtual Color InactiveFrameBorder => WFCDrawing.Mix(FrameBorder, FrameGradientEnd);

        /// <summary>Gets the radius of the corners of such a frame, in pixels at 96 DPI, or 0 for square corners.</summary>
        public virtual int FrameCornerRadius => 8;
    }

    /// <summary>Up to three colors from the top to the bottom, or from the left to the right.</summary>
    internal readonly record struct WFCGradient(Color Begin, Color Middle, Color End)
    {
        public WFCGradient(int begin, int middle, int end) : this(Rgb(begin), Rgb(middle), Rgb(end))
        {
        }

        public WFCGradient(int begin, int end) : this(Rgb(begin), WFCDrawing.Mix(Rgb(begin), Rgb(end)), Rgb(end))
        {
        }

        public WFCGradient(int color) : this(color, color, color)
        {
        }

        public static Color Rgb(int rgb) => Color.FromArgb(rgb >> 16 & 0xFF, rgb >> 8 & 0xFF, rgb & 0xFF);
    }

    /// <summary>The colors of a theme of WFC.</summary>
    internal sealed class WFCThemeColorTable : WFCColorTable
    {
        public WFCThemeColorTable() => UseSystemColors = false;

        public required WFCGradient MenuBar { get; init; }
        public int MenuBarText { get; init; }
        public int? MenuBarSelectedText { get; init; }
        public required WFCGradient ToolBar { get; init; }
        public required int ToolBarBorder { get; init; }
        public int ToolBarText { get; init; }
        public int? ToolBarSelectedText { get; init; }
        public required WFCGradient Overflow { get; init; }
        public required int SeparatorColor { get; init; }
        public int SeparatorShade { get; init; } = 0xFFFFFF;
        public required int Grip { get; init; }
        public required WFCGradient Selected { get; init; }
        public required int SelectedBorder { get; init; }
        public required WFCGradient Pressed { get; init; }
        public required int PressedBorder { get; init; }
        public required WFCGradient Checked { get; init; }
        /// <summary>The selected item of a menu, if it does not look like a button.</summary>
        public WFCGradient? MenuSelected { get; init; }
        public int? MenuSelectedBorder { get; init; }
        /// <summary>The title of an open menu.</summary>
        public required WFCGradient MenuOpen { get; init; }
        public required int Menu { get; init; }
        public required int Border { get; init; }
        public required WFCGradient Margin { get; init; }
        public int? MarginLine { get; init; }
        public required WFCGradient StatusBar { get; init; }
        public int StatusBarText { get; init; }
        public int Disabled { get; init; } = 0x8D8D8D;
        public required WFCGradient ActiveCaption { get; init; }
        public int ActiveText { get; init; }
        public required WFCGradient InactiveCaption { get; init; }
        public int InactiveText { get; init; }
        public required int Pane { get; init; }
        public int PaneText { get; init; }
        public required int PaneLine { get; init; }
        public bool Glossy { get; init; }
        public bool Rounded { get; init; }

        public override Color MenuStripGradientBegin => MenuBar.Begin;
        public override Color MenuStripGradientEnd => MenuBar.End;
        public override Color ToolStripPanelGradientBegin => MenuBar.Begin;
        public override Color ToolStripPanelGradientEnd => MenuBar.End;
        public override Color RaftingContainerGradientBegin => MenuBar.Begin;
        public override Color RaftingContainerGradientEnd => MenuBar.End;
        public override Color ToolStripContentPanelGradientBegin => MenuBar.Begin;
        public override Color ToolStripContentPanelGradientEnd => MenuBar.End;
        public override Color MenuStripText => Rgb(MenuBarText);
        public override Color MenuStripSelectedText => Rgb(MenuBarSelectedText ?? MenuBarText);
        public override Color ToolStripPanelText => Rgb(MenuBarText);

        public override Color ToolStripGradientBegin => ToolBar.Begin;
        public override Color ToolStripGradientMiddle => ToolBar.Middle;
        public override Color ToolStripGradientEnd => ToolBar.End;
        public override Color ToolStripBorder => Rgb(ToolBarBorder);
        public override Color ToolStripText => Rgb(ToolBarText);
        public override Color ToolStripSelectedText => Rgb(ToolBarSelectedText ?? ToolBarText);
        public override Color OverflowButtonGradientBegin => Overflow.Begin;
        public override Color OverflowButtonGradientMiddle => Overflow.Middle;
        public override Color OverflowButtonGradientEnd => Overflow.End;
        public override Color SeparatorDark => Rgb(SeparatorColor);
        public override Color SeparatorLight => Rgb(SeparatorShade);
        public override Color GripDark => Rgb(Grip);
        public override Color GripLight => Rgb(SeparatorShade);

        public override Color ButtonSelectedGradientBegin => Selected.Begin;
        public override Color ButtonSelectedGradientMiddle => Selected.Middle;
        public override Color ButtonSelectedGradientEnd => Selected.End;
        public override Color ButtonSelectedHighlight => Selected.Middle;
        public override Color ButtonSelectedBorder => Rgb(SelectedBorder);
        public override Color ButtonSelectedHighlightBorder => Rgb(SelectedBorder);
        public override Color ButtonPressedGradientBegin => Pressed.Begin;
        public override Color ButtonPressedGradientMiddle => Pressed.Middle;
        public override Color ButtonPressedGradientEnd => Pressed.End;
        public override Color ButtonPressedHighlight => Pressed.Middle;
        public override Color ButtonPressedBorder => Rgb(PressedBorder);
        public override Color ButtonPressedHighlightBorder => Rgb(PressedBorder);
        public override Color ButtonCheckedGradientBegin => Checked.Begin;
        public override Color ButtonCheckedGradientMiddle => Checked.Middle;
        public override Color ButtonCheckedGradientEnd => Checked.End;
        public override Color ButtonCheckedHighlight => Checked.Middle;
        public override Color ButtonCheckedHighlightBorder => Rgb(PressedBorder);
        public override Color CheckBackground => Checked.Middle;
        public override Color CheckSelectedBackground => Pressed.Middle;
        public override Color CheckPressedBackground => Pressed.Middle;

        public override Color MenuItemSelectedGradientBegin => (MenuSelected ?? Selected).Begin;
        public override Color MenuItemSelectedGradientEnd => (MenuSelected ?? Selected).End;
        public override Color MenuItemSelected => (MenuSelected ?? Selected).Middle;
        public override Color MenuItemBorder => Rgb(MenuSelectedBorder ?? SelectedBorder);
        public override Color MenuItemPressedGradientBegin => MenuOpen.Begin;
        public override Color MenuItemPressedGradientMiddle => MenuOpen.Middle;
        public override Color MenuItemPressedGradientEnd => MenuOpen.End;
        public override Color MenuBorder => Rgb(Border);
        public override Color ToolStripDropDownBackground => Rgb(Menu);
        public override Color ImageMarginGradientBegin => Margin.Begin;
        public override Color ImageMarginGradientMiddle => Margin.Middle;
        public override Color ImageMarginGradientEnd => Margin.End;
        public override Color ImageMarginRevealedGradientBegin => Margin.Begin;
        public override Color ImageMarginRevealedGradientMiddle => Margin.Middle;
        public override Color ImageMarginRevealedGradientEnd => Margin.End;
        public override Color ImageMarginSeparator => MarginLine is { } line ? Rgb(line) : Color.Empty;
        public override Color MenuText => Color.Black;

        public override Color StatusStripGradientBegin => StatusBar.Begin;
        public override Color StatusStripGradientEnd => StatusBar.End;
        public override Color StatusStripBorder => Rgb(ToolBarBorder);
        public override Color StatusStripText => Rgb(StatusBarText);
        public override Color DisabledText => Rgb(Disabled);

        public override bool GlossyButtons => Glossy;
        public override bool RoundedButtons => Rounded;

        public override Color ActiveCaptionGradientBegin => ActiveCaption.Begin;
        public override Color ActiveCaptionGradientEnd => ActiveCaption.End;
        public override Color ActiveCaptionText => Rgb(ActiveText);
        public override Color InactiveCaptionGradientBegin => InactiveCaption.Begin;
        public override Color InactiveCaptionGradientEnd => InactiveCaption.End;
        public override Color InactiveCaptionText => Rgb(InactiveText);
        public override Color CaptionButtonSelected => Selected.Middle;
        public override Color CaptionButtonPressed => Pressed.Middle;
        public override Color CaptionButtonSelectedText => Color.Black;
        public override Color PaneBackground => Rgb(Pane);
        public override Color PaneBorder => Rgb(PaneLine);
        public override Color PaneTabText => Rgb(PaneText);
        public override Color PaneTabSelected => Color.White;
        public override Color PaneTabSelectedText => Color.Black;
        public override Color AutoHideTab => ToolBar.Begin;
        public override Color AutoHideTabSelected => Color.White;

        private static Color Rgb(int rgb) => WFCGradient.Rgb(rgb);
    }
}
