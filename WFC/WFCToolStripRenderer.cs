namespace DrSounds.WFC
{
    /// <summary>
    /// Draws menus, toolbars, and status bars with the colors of a <see cref="WFCColorTable"/>. A
    /// <see cref="WFCVisualManager"/> uses it for all of them.
    /// </summary>
    public class WFCToolStripRenderer : ToolStripProfessionalRenderer
    {
        /// <summary>Initializes the renderer.</summary>
        /// <param name="colors">The colors.</param>
        public WFCToolStripRenderer(WFCColorTable colors) : base(colors)
        {
            Colors = colors;
        }

        /// <summary>Gets the colors.</summary>
        protected WFCColorTable Colors { get; }

        /// <inheritdoc/>
        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            bool isChecked = e.Item is ToolStripButton { CheckState: not CheckState.Unchecked };
            if (!DrawButton(e, GetBounds(e.Item), e.Item.Selected, e.Item.Pressed, isChecked))
            {
                base.OnRenderButtonBackground(e);
                KeepStripBackground(e);
            }
        }

        /// <inheritdoc/>
        protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e)
        {
            Rectangle bounds = GetBounds(e.Item);
            if (e.Item.Pressed && !HasOwnBackground(e.Item))
            {
                DrawOpenMenu(e, bounds);
            }
            else if (!DrawButton(e, bounds, e.Item.Selected, false, false))
            {
                base.OnRenderDropDownButtonBackground(e);
                KeepStripBackground(e);
            }
        }

        /// <inheritdoc/>
        protected override void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e)
        {
#if WINDOWS
            if (e.Item is not ToolStripSplitButton button || HasOwnBackground(button))
            {
                base.OnRenderSplitButtonBackground(e);
                KeepStripBackground(e);
                return;
            }
            Rectangle bounds = GetBounds(button);
            if (button.DropDownButtonPressed)
            {
                DrawOpenMenu(e, bounds);
            }
            else if (button.Enabled && (button.Selected || button.ButtonPressed))
            {
                DrawButton(e, bounds, true, false, false);
                if (button.ButtonPressed)
                    DrawButton(e, button.ButtonBounds, true, true, false);
                using SolidBrush line = new(Colors.ButtonSelectedBorder);
                e.Graphics.FillRectangle(line, button.SplitterBounds with { Width = 1 });
            }
            else if (button.BackColor != button.Owner?.BackColor)
            {
                WFCDrawing.Fill(e.Graphics, bounds, button.BackColor, button.BackColor);
            }
            DrawArrow(new ToolStripArrowRenderEventArgs(e.Graphics, button, button.DropDownButtonBounds,
                GetTextColor(button) ?? button.ForeColor, ArrowDirection.Down));
#else
            if (!DrawButton(e, GetBounds(e.Item), e.Item.Selected, e.Item.Pressed, false))
            {
                base.OnRenderSplitButtonBackground(e);
                KeepStripBackground(e);
            }
#endif
        }

        /// <inheritdoc/>
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            ToolStripItem item = e.Item;
            Rectangle bounds = GetBounds(item);
            if (item.IsOnDropDown)
            {
                if (!item.Selected && !item.Pressed || !item.Enabled || HasOwnBackground(item))
                {
                    base.OnRenderMenuItemBackground(e);
                    KeepStripBackground(e);
                    return;
                }
                bounds = Rectangle.FromLTRB(bounds.Left + 2, bounds.Top, bounds.Right - 1, bounds.Bottom);
            }
            else if (item.Pressed && !HasOwnBackground(item))
            {
                DrawOpenMenu(e, bounds);
                return;
            }
            // The base class recognizes the icon of a maximized MDI window, which has no text.
            else if (!item.Selected || !item.Enabled || HasOwnBackground(item) || string.IsNullOrEmpty(item.Text))
            {
                base.OnRenderMenuItemBackground(e);
                KeepStripBackground(e);
                return;
            }
            WFCDrawing.Button(e.Graphics, bounds, Colors.MenuItemSelectedGradientBegin, Colors.MenuItemSelected,
                Colors.MenuItemSelectedGradientEnd, Colors.MenuItemBorder, Colors);
            SetHandled(e);
        }

        /// <inheritdoc/>
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (GetTextColor(e.Item) is { } color)
                e.TextColor = color;
            base.OnRenderItemText(e);
        }

        /// <inheritdoc/>
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            if (e.Item is { } item && GetTextColor(item) is { } color)
                e.ArrowColor = color;
            base.OnRenderArrow(e);
        }

        /// <inheritdoc/>
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            base.OnRenderImageMargin(e);
            Rectangle margin = e.AffectedBounds;
#if !WINDOWS
            WFCDrawing.Fill(e.Graphics, margin, Colors.ImageMarginGradientBegin, Colors.ImageMarginGradientMiddle,
                Colors.ImageMarginGradientEnd, horizontal: true);
#endif
            if (Colors.ImageMarginSeparator.IsEmpty)
                return;
            using SolidBrush dark = new(Colors.ImageMarginSeparator);
            using SolidBrush light = new(Colors.SeparatorLight);
            bool rightToLeft = e.ToolStrip?.RightToLeft == RightToLeft.Yes;
            e.Graphics.FillRectangle(dark, rightToLeft ? margin.Left + 1 : margin.Right - 2, margin.Top, 1, margin.Height);
            e.Graphics.FillRectangle(light, rightToLeft ? margin.Left : margin.Right - 1, margin.Top, 1, margin.Height);
        }

#if !WINDOWS
        /// <inheritdoc/>
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            // The professional renderer of Majorsilence.Forms does not draw the colors of its table.
            Rectangle bounds = e.AffectedBounds;
            if (e.ToolStrip is ToolStripDropDown or MenuDropDown)
                WFCDrawing.Fill(e.Graphics, bounds, Colors.ToolStripDropDownBackground, Colors.ToolStripDropDownBackground);
            else
                WFCDrawing.Fill(e.Graphics, bounds, Colors.ToolStripGradientBegin, Colors.ToolStripGradientMiddle,
                    Colors.ToolStripGradientEnd, e.ToolStrip?.Orientation == Orientation.Vertical);
        }

        /// <inheritdoc/>
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown or MenuDropDown)
                WFCDrawing.Border(e.Graphics, e.AffectedBounds, Colors.MenuBorder, false);
            else
                base.OnRenderToolStripBorder(e);
        }
#endif

        /// <summary>Gets the color of the text of an item, or null if the application has set one.</summary>
        private Color? GetTextColor(ToolStripItem item)
        {
#if WINDOWS
            if (item.ForeColor != SystemColors.ControlText)
#else
            if (!item.ForeColor.IsEmpty && item.ForeColor != SystemColors.ControlText)
#endif
                return null;
            if (!item.Enabled)
                return item.IsOnDropDown ? Colors.DisabledText : Colors.ToolStripDisabledText;
            if (item.IsOnDropDown)
                return item.Selected || item.Pressed ? Colors.MenuSelectedText : Colors.MenuText;
            return item.Owner switch
            {
                MenuStrip => item.Pressed ? Colors.MenuText : item.Selected ? Colors.MenuStripSelectedText : Colors.MenuStripText,
                StatusStrip => Colors.StatusStripText,
                _ => item is ToolStripButton { Checked: true } || (item is not ToolStripLabel && (item.Selected || item.Pressed))
                    ? Colors.ToolStripSelectedText
                    : Colors.ToolStripText
            };
        }

        /// <summary>Draws a button, unless it is in its normal state.</summary>
        private bool DrawButton(ToolStripItemRenderEventArgs e, Rectangle bounds, bool selected, bool pressed, bool isChecked)
        {
            if (HasOwnBackground(e.Item) || !(isChecked || (e.Item.Enabled && (selected || pressed))))
                return false;
            selected &= e.Item.Enabled;
            if (pressed || (isChecked && selected))
            {
                WFCDrawing.Button(e.Graphics, bounds, Colors.ButtonPressedGradientBegin, Colors.ButtonPressedGradientMiddle,
                    Colors.ButtonPressedGradientEnd, Colors.ButtonPressedBorder, Colors);
            }
            else if (isChecked)
            {
                WFCDrawing.Button(e.Graphics, bounds, Colors.ButtonCheckedGradientBegin, Colors.ButtonCheckedGradientMiddle,
                    Colors.ButtonCheckedGradientEnd, Colors.ButtonCheckedHighlightBorder, Colors);
            }
            else
            {
                WFCDrawing.Button(e.Graphics, bounds, Colors.ButtonSelectedGradientBegin, Colors.ButtonSelectedGradientMiddle,
                    Colors.ButtonSelectedGradientEnd, Colors.ButtonSelectedBorder, Colors);
            }
            SetHandled(e);
            return true;
        }

        /// <summary>Draws an item whose menu is open, so that it looks connected to the menu.</summary>
        private void DrawOpenMenu(ToolStripItemRenderEventArgs e, Rectangle bounds)
        {
            WFCDrawing.Fill(e.Graphics, bounds, Colors.MenuItemPressedGradientBegin, Colors.MenuItemPressedGradientMiddle,
                Colors.MenuItemPressedGradientEnd);
            WFCDrawing.Border(e.Graphics, bounds, Colors.MenuBorder, false);
            SetHandled(e);
        }

        private static bool HasOwnBackground(ToolStripItem item) => item.BackgroundImage is not null;

#if WINDOWS
        // The origin is that of the item.
        private static Rectangle GetBounds(ToolStripItem item) => new(Point.Empty, item.Size);

        private static void SetHandled(ToolStripItemRenderEventArgs e)
        {
        }

        private static void KeepStripBackground(ToolStripItemRenderEventArgs e)
        {
        }
#else
        // The origin is that of the strip, in device pixels.
        private static Rectangle GetBounds(ToolStripItem item)
        {
            Rectangle bounds = item.Bounds;
            return item.Owner is not { } owner ? bounds : new Rectangle(owner.LogicalToDeviceUnits(bounds.X),
                owner.LogicalToDeviceUnits(bounds.Y), owner.LogicalToDeviceUnits(bounds.Width),
                owner.LogicalToDeviceUnits(bounds.Height));
        }

        private static void SetHandled(ToolStripItemRenderEventArgs e) => e.Handled = true;

        /// <summary>Keeps Majorsilence.Forms from filling an item in its normal state with a color of its own.</summary>
        private static void KeepStripBackground(ToolStripItemRenderEventArgs e) =>
            e.Handled |= e.Item.BackColor.IsEmpty && !HasOwnBackground(e.Item);
#endif
    }
}
