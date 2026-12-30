namespace DrSounds.WFC
{
    /// <summary>Fills that the visual managers share.</summary>
    internal static class WFCDrawing
    {
        /// <summary>Gets the color in the middle of two colors.</summary>
        public static Color Mix(Color first, Color second) =>
            Color.FromArgb((first.R + second.R) / 2, (first.G + second.G) / 2, (first.B + second.B) / 2);

        /// <summary>Fills a rectangle with one color, or with a gradient between two.</summary>
        public static void Fill(Graphics graphics, Rectangle bounds, Color begin, Color end, bool horizontal = false)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;
            if (begin == end)
            {
                using SolidBrush brush = new(begin);
                graphics.FillRectangle(brush, bounds);
                return;
            }
            // One pixel larger, because the first line of a gradient brush can have the last color.
            using LinearGradientBrush gradient = new(Rectangle.Inflate(bounds, 1, 1), begin, end,
                horizontal ? LinearGradientMode.Horizontal : LinearGradientMode.Vertical);
            graphics.FillRectangle(gradient, bounds);
        }

        /// <summary>Fills a rectangle with a gradient of three colors.</summary>
        public static void Fill(Graphics graphics, Rectangle bounds, Color begin, Color middle, Color end,
            bool horizontal = false)
        {
            if (begin == end && begin == middle)
            {
                Fill(graphics, bounds, begin, end);
                return;
            }
            Rectangle first = bounds;
            Rectangle second = bounds;
            if (horizontal)
            {
                first.Width /= 2;
                second = Rectangle.FromLTRB(first.Right, bounds.Top, bounds.Right, bounds.Bottom);
            }
            else
            {
                first.Height /= 2;
                second = Rectangle.FromLTRB(bounds.Left, first.Bottom, bounds.Right, bounds.Bottom);
            }
            Fill(graphics, first, begin, middle, horizontal);
            Fill(graphics, second, middle, end, horizontal);
        }

        /// <summary>Fills the background of a button and draws its border.</summary>
        public static void Button(Graphics graphics, Rectangle bounds, Color begin, Color middle, Color end, Color border,
            WFCColorTable colors)
        {
            if (bounds.Width <= 2 || bounds.Height <= 2)
                return;
            Rectangle inside = Rectangle.Inflate(bounds, -1, -1);
            if (colors.GlossyButtons)
            {
                Rectangle top = inside with { Height = inside.Height * 2 / 5 };
                Fill(graphics, top, begin, middle);
                Fill(graphics, Rectangle.FromLTRB(inside.Left, top.Bottom, inside.Right, inside.Bottom), end, Mix(end, begin));
            }
            else
            {
                Fill(graphics, inside, begin, middle, end);
            }
            Border(graphics, bounds, border, colors.RoundedButtons);
        }

        public static void Border(Graphics graphics, Rectangle bounds, Color color, bool rounded)
        {
            // Rectangles instead of lines, which can miss their last pixel.
            int corner = rounded ? 1 : 0;
            using SolidBrush brush = new(color);
            graphics.FillRectangle(brush, bounds.X + corner, bounds.Y, bounds.Width - 2 * corner, 1);
            graphics.FillRectangle(brush, bounds.X + corner, bounds.Bottom - 1, bounds.Width - 2 * corner, 1);
            graphics.FillRectangle(brush, bounds.X, bounds.Y + 1, 1, bounds.Height - 2);
            graphics.FillRectangle(brush, bounds.Right - 1, bounds.Y + 1, 1, bounds.Height - 2);
        }
    }
}
