namespace DrSounds.WFC
{
    /// <summary>
    /// The colors of a theme with the colors of a <see cref="WFCSkin"/>. The gradients keep the shape that they have in the
    /// theme, and text turns black or white where it would not be readable.
    /// </summary>
    internal sealed class WFCSkinColorTable : WFCColorTable
    {
        /// <summary>The least contrast of text, from the Web Content Accessibility Guidelines.</summary>
        private const double ReadableContrast = 4.5;
        /// <summary>How light toolbars and their buttons are at least, because most images are dark.</summary>
        private const double BarLightness = 0.8;
        private const double ButtonLightness = 0.75;
        /// <summary>How much darker or lighter a gradient behind text can become, so that one text color suits all of it.</summary>
        private const double ButtonRange = 0.07;
        private const double GradientRange = 0.12;
        /// <summary>How light the edge of menus is at least. The menus themselves stay as they are.</summary>
        private const double MenuLightness = 0.9;

        private readonly WFCColorTable theme;
        private readonly WFCSkin skin;

        public WFCSkinColorTable(WFCColorTable theme, WFCSkin skin)
        {
            this.theme = theme;
            this.skin = skin;
            UseSystemColors = false;
        }

        public override Color MenuStripGradientBegin => Window(theme.MenuStripGradientBegin);
        public override Color MenuStripGradientEnd => Window(theme.MenuStripGradientEnd);
        public override Color ToolStripPanelGradientBegin => Window(theme.ToolStripPanelGradientBegin);
        public override Color ToolStripPanelGradientEnd => Window(theme.ToolStripPanelGradientEnd);
        public override Color RaftingContainerGradientBegin => Window(theme.RaftingContainerGradientBegin);
        public override Color RaftingContainerGradientEnd => Window(theme.RaftingContainerGradientEnd);
        public override Color ToolStripContentPanelGradientBegin => Window(theme.ToolStripContentPanelGradientBegin);
        public override Color ToolStripContentPanelGradientEnd => Window(theme.ToolStripContentPanelGradientEnd);
        public override Color StatusStripGradientBegin => Window(theme.StatusStripGradientBegin);
        public override Color StatusStripGradientEnd => Window(theme.StatusStripGradientEnd);
        public override Color PaneBackground => Window(theme.PaneBackground);
        public override Color FrameGradientBegin => Window(theme.FrameGradientBegin);
        public override Color FrameGradientEnd => Window(theme.FrameGradientEnd);
        public override Color GripDark => WindowLine(theme.GripDark);
        public override Color GripLight => WindowLine(theme.GripLight);
        public override Color StatusStripBorder => WindowLine(theme.StatusStripBorder);
        public override Color PaneBorder => WindowLine(theme.PaneBorder);
        public override Color MenuBorder => WindowLine(theme.MenuBorder);
        public override Color ToolStripGradientBegin => Bar(theme.ToolStripGradientBegin);
        public override Color ToolStripGradientMiddle => Bar(theme.ToolStripGradientMiddle);
        public override Color ToolStripGradientEnd => Bar(theme.ToolStripGradientEnd);
        public override Color OverflowButtonGradientBegin => Bar(theme.OverflowButtonGradientBegin);
        public override Color OverflowButtonGradientMiddle => Bar(theme.OverflowButtonGradientMiddle);
        public override Color OverflowButtonGradientEnd => Bar(theme.OverflowButtonGradientEnd);
        public override Color InactiveCaptionGradientBegin => Bar(theme.InactiveCaptionGradientBegin);
        public override Color InactiveCaptionGradientEnd => Bar(theme.InactiveCaptionGradientEnd);
        public override Color ToolStripBorder => Bar(theme.ToolStripBorder);
        public override Color SeparatorDark => Bar(theme.SeparatorDark);
        public override Color SeparatorLight => Bar(theme.SeparatorLight);
        public override Color ImageMarginGradientBegin => Menu(theme.ImageMarginGradientBegin);
        public override Color ImageMarginGradientMiddle => Menu(theme.ImageMarginGradientMiddle);
        public override Color ImageMarginGradientEnd => Menu(theme.ImageMarginGradientEnd);
        public override Color ImageMarginRevealedGradientBegin => Menu(theme.ImageMarginRevealedGradientBegin);
        public override Color ImageMarginRevealedGradientMiddle => Menu(theme.ImageMarginRevealedGradientMiddle);
        public override Color ImageMarginRevealedGradientEnd => Menu(theme.ImageMarginRevealedGradientEnd);
        public override Color MenuItemPressedGradientBegin => Menu(theme.MenuItemPressedGradientBegin);
        public override Color MenuItemPressedGradientMiddle => Menu(theme.MenuItemPressedGradientMiddle);
        public override Color MenuItemPressedGradientEnd => Menu(theme.MenuItemPressedGradientEnd);
        public override Color ToolStripDropDownBackground => theme.ToolStripDropDownBackground;
        public override Color PaneTabSelected => theme.PaneTabSelected;
        public override Color AutoHideTabSelected => theme.AutoHideTabSelected;
        public override Color PaneTabSelectedText => theme.PaneTabSelectedText;
        public override Color ButtonSelectedGradientBegin => Button(theme.ButtonSelectedGradientBegin);
        public override Color ButtonSelectedGradientMiddle => Button(theme.ButtonSelectedGradientMiddle);
        public override Color ButtonSelectedGradientEnd => Button(theme.ButtonSelectedGradientEnd);
        public override Color ButtonPressedGradientBegin => Button(theme.ButtonPressedGradientBegin);
        public override Color ButtonPressedGradientMiddle => Button(theme.ButtonPressedGradientMiddle);
        public override Color ButtonPressedGradientEnd => Button(theme.ButtonPressedGradientEnd);
        public override Color ButtonCheckedGradientBegin => Button(theme.ButtonCheckedGradientBegin);
        public override Color ButtonCheckedGradientMiddle => Button(theme.ButtonCheckedGradientMiddle);
        public override Color ButtonCheckedGradientEnd => Button(theme.ButtonCheckedGradientEnd);
        public override Color ButtonSelectedHighlight => Button(theme.ButtonSelectedHighlight);
        public override Color ButtonPressedHighlight => Button(theme.ButtonPressedHighlight);
        public override Color ButtonCheckedHighlight => Button(theme.ButtonCheckedHighlight);
        public override Color CaptionButtonSelected => Button(theme.CaptionButtonSelected);
        public override Color CaptionButtonPressed => Button(theme.CaptionButtonPressed);
        public override Color ButtonSelectedHighlightBorder => AccentLine(theme.ButtonSelectedHighlightBorder);
        public override Color ButtonPressedHighlightBorder => AccentLine(theme.ButtonPressedHighlightBorder);
        public override Color ButtonCheckedHighlightBorder => AccentLine(theme.ButtonCheckedHighlightBorder);
        public override Color ButtonPressedBorder => AccentLine(theme.ButtonPressedBorder);
        public override Color ButtonSelectedBorder => AccentLine(theme.ButtonSelectedBorder);
        public override Color MenuItemBorder => AccentLine(theme.MenuItemBorder);
        public override Color CheckBackground => Check(theme.CheckBackground);
        public override Color CheckSelectedBackground => Check(theme.CheckSelectedBackground);
        public override Color CheckPressedBackground => Check(theme.CheckPressedBackground);
        public override Color MenuItemSelected => Selection(theme.MenuItemSelected);
        public override Color MenuItemSelectedGradientBegin => Selection(theme.MenuItemSelectedGradientBegin);
        public override Color MenuItemSelectedGradientEnd => Selection(theme.MenuItemSelectedGradientEnd);
        public override Color ActiveCaptionGradientBegin => Caption(theme.ActiveCaptionGradientBegin);
        public override Color ActiveCaptionGradientEnd => Caption(theme.ActiveCaptionGradientEnd);
        public override Color ImageMarginSeparator =>
            theme.ImageMarginSeparator.IsEmpty ? Color.Empty : Menu(theme.ImageMarginSeparator);
        public override Color AutoHideTab =>
            theme.AutoHideTab == theme.PaneBackground ? PaneBackground : Bar(theme.AutoHideTab);
        public override Color MenuStripText =>
            TintText(theme.MenuStripText, MenuStripGradientBegin, MenuStripGradientEnd);
        public override Color FrameText => TintText(theme.FrameText, FrameGradientBegin, FrameGradientEnd);
        // The default mixes the colors above, which stay visible with any tint.
        public override Color InactiveFrameText => skin.Tint.IsEmpty ? theme.InactiveFrameText : base.InactiveFrameText;
        public override Color FrameBorder => skin.Tint.IsEmpty ? theme.FrameBorder : base.FrameBorder;
        public override Color InactiveFrameBorder =>
            skin.Tint.IsEmpty ? theme.InactiveFrameBorder : base.InactiveFrameBorder;
        public override Color MenuStripSelectedText =>
            AccentText(theme.MenuStripSelectedText, MenuItemSelectedGradientBegin, MenuItemSelected, MenuItemSelectedGradientEnd);
        public override Color MenuText =>
            TintText(theme.MenuText, ToolStripDropDownBackground, MenuItemPressedGradientBegin, MenuItemPressedGradientEnd);
        public override Color MenuSelectedText =>
            AccentText(theme.MenuSelectedText, MenuItemSelectedGradientBegin, MenuItemSelected, MenuItemSelectedGradientEnd);
        public override Color ToolStripText =>
            TintText(theme.ToolStripText, ToolStripGradientBegin, ToolStripGradientMiddle, ToolStripGradientEnd);
        public override Color ToolStripSelectedText =>
            AccentText(theme.ToolStripSelectedText, ButtonSelectedGradientMiddle, ButtonPressedGradientMiddle,
                ButtonPressedGradientEnd, ButtonCheckedGradientEnd);
        public override Color ToolStripPanelText =>
            theme.ToolStripPanelText.IsEmpty
                ? MenuStripText
                : TintText(theme.ToolStripPanelText, ToolStripPanelGradientBegin, ToolStripPanelGradientEnd);
        public override Color StatusStripText =>
            TintText(theme.StatusStripText, StatusStripGradientBegin, StatusStripGradientEnd);
        public override Color DisabledText => theme.DisabledText;
        public override Color ToolStripDisabledText =>
            skin.Tint.IsEmpty ? theme.ToolStripDisabledText : WFCDrawing.Mix(ToolStripText, ToolStripGradientMiddle);
        public override Color InactiveCaptionText =>
            TintText(theme.InactiveCaptionText, InactiveCaptionGradientBegin, InactiveCaptionGradientEnd);
        public override Color ActiveCaptionText =>
            AccentText(theme.ActiveCaptionText, ActiveCaptionGradientBegin, ActiveCaptionGradientEnd);
        public override Color CaptionButtonSelectedText =>
            AccentText(theme.CaptionButtonSelectedText, CaptionButtonSelected, CaptionButtonPressed);
        public override Color PaneTabText => TintText(theme.PaneTabText, PaneBackground);

        public override bool GlossyButtons => theme.GlossyButtons;
        public override bool RoundedButtons => theme.RoundedButtons;
        public override int FrameCornerRadius => theme.FrameCornerRadius;

        #region Roles

        /// <summary>The menu bar has exactly the color of the tint, and other parts are lighter or darker as in the theme.</summary>
        private Color Window(Color color) => Recolor(color, theme.MenuStripGradientBegin, skin.Tint, range: GradientRange);

        private Color WindowLine(Color color) => Recolor(color, theme.MenuStripGradientBegin, skin.Tint, line: true);

        private Color Bar(Color color) => Recolor(color, theme.ToolStripGradientMiddle, skin.Tint, BarLightness);

        // The black text of menus must stay readable, unless the theme has dark menus.
        private Color Menu(Color color) => theme.ToolStripDropDownBackground.GetBrightness() < 0.5f
            ? color
            : Recolor(color, theme.ImageMarginGradientMiddle, skin.Tint, MenuLightness);

        private Color Button(Color color) => Recolor(color, theme.ButtonSelectedGradientMiddle, skin.Accent, ButtonLightness,
            ButtonRange);

        private Color AccentLine(Color color) => Recolor(color, theme.ButtonSelectedBorder, skin.Accent, line: true);

        // The check mark is a black image.
        private Color Check(Color color) => Recolor(color, theme.CheckBackground, skin.Accent, ButtonLightness,
            ButtonRange);

        private Color Selection(Color color) => Recolor(color, theme.MenuItemSelected, skin.Accent, range: GradientRange);

        private Color Caption(Color color) => Recolor(color, theme.ActiveCaptionGradientBegin, skin.Accent,
            range: GradientRange);

        private Color TintText(Color color, params ReadOnlySpan<Color> backgrounds) =>
            skin.Tint.IsEmpty ? color : GetReadable(color, skin.Tint, backgrounds);

        private Color AccentText(Color color, params ReadOnlySpan<Color> backgrounds) =>
            skin.Accent.IsEmpty ? color : GetReadable(color, skin.Accent, backgrounds);

        #endregion

        /// <summary>Gives a color of the theme the hue of the skin.</summary>
        /// <param name="color">The color of the theme.</param>
        /// <param name="reference">The color of the theme that becomes exactly that of the skin.</param>
        /// <param name="target">The color of the skin.</param>
        /// <param name="lightness">How light the target is made at least.</param>
        /// <param name="range">How much darker the result can be than the target, or also lighter if <paramref name="lightness"/> is 0.</param>
        /// <param name="line">Whether a line that cannot be darker becomes lighter instead, and the reverse.</param>
        private static Color Recolor(Color color, Color reference, Color target, double lightness = 0,
            double range = 1, bool line = false)
        {
            if (target.IsEmpty)
                return color;
            double difference = Math.Max(color.GetBrightness() - reference.GetBrightness(), -range);
            if (lightness == 0)
                difference = Math.Min(difference, range);
            double saturation = target.GetSaturation();
            double start = target.GetBrightness();
            if (start < lightness)
            {
                // A large light area with full saturation is brighter than the dark color looks.
                saturation *= lightness == ButtonLightness ? 0.9 : 0.6;
                start = lightness;
            }
            else if (difference == 0)
            {
                return target;
            }
            double result = start + difference;
            if (line && result is < 0 or > 1)
                result = start - difference;
            return FromHsl(target.GetHue(), saturation, Math.Clamp(result, 0.02, 0.98));
        }

        private static Color FromHsl(double hue, double saturation, double lightness)
        {
            double range = saturation * Math.Min(lightness, 1 - lightness);
            return Color.FromArgb(Channel(0), Channel(8), Channel(4));

            int Channel(int offset)
            {
                double position = (offset + hue / 30) % 12;
                double value = lightness - range * Math.Clamp(Math.Min(position - 3, 9 - position), -1, 1);
                return (int)Math.Round(value * byte.MaxValue);
            }
        }

        /// <summary>
        /// Gets the color of text: that of the theme if it is a gray, a dark shade of the skin if it is not, and otherwise
        /// black or white.
        /// </summary>
        private static Color GetReadable(Color text, Color skin, ReadOnlySpan<Color> backgrounds)
        {
            Color preferred = text.GetSaturation() < 0.1f ? text : FromHsl(skin.GetHue(), skin.GetSaturation(), 0.2);
            if (GetContrast(preferred, backgrounds) >= ReadableContrast)
                return preferred;
            return GetContrast(Color.Black, backgrounds) >= GetContrast(Color.White, backgrounds) ? Color.Black : Color.White;
        }

        /// <summary>Gets the contrast between a color and the background that is the most similar.</summary>
        private static double GetContrast(Color text, ReadOnlySpan<Color> backgrounds)
        {
            double least = double.MaxValue;
            double first = GetLuminance(text);
            foreach (Color background in backgrounds)
            {
                double second = GetLuminance(background);
                least = Math.Min(least, (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05));
            }
            return least;
        }

        private static double GetLuminance(Color color)
        {
            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

            static double Linear(byte channel)
            {
                double value = channel / 255.0;
                return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
            }
        }
    }
}
