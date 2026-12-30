using System.ComponentModel;

namespace DrSounds.WFC
{
    /// <summary>A view that scrolls a drawing or controls of any size, like the MFC <c>CScrollView</c> class.</summary>
    /// <remarks>Override <see cref="OnDraw"/> to draw, or place controls on the view in the designer.</remarks>
    public class WFCScrollView : WFCView
    {
        /// <summary>Initializes the view.</summary>
        public WFCScrollView()
        {
            AutoScroll = true;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        /// <summary>Sets the size of the content, like <c>CScrollView::SetScrollSizes</c>.</summary>
        /// <param name="total">The size in pixels. The view shows scroll bars when it is smaller.</param>
        public void SetScrollSizes(Size total) => AutoScrollMinSize = total;

        /// <summary>Gets the size of the content.</summary>
        /// <returns>The size that was set with <see cref="SetScrollSizes"/>.</returns>
        public Size GetTotalSize() => AutoScrollMinSize;

        /// <summary>Gets the point of the content at the top left of the view.</summary>
        /// <returns>The position, which is not negative, unlike <see cref="ScrollableControl.AutoScrollPosition"/>.</returns>
        public Point GetScrollPosition() => new(-AutoScrollPosition.X, -AutoScrollPosition.Y);

        /// <summary>Scrolls a point of the content to the top left of the view, as far as possible.</summary>
        /// <param name="position">The position in the content.</param>
        public void ScrollToPosition(Point position) => AutoScrollPosition = position;

        /// <summary>Converts a point of the view, such as the position of the mouse, to a point of the content.</summary>
        /// <param name="point">A point in client coordinates.</param>
        /// <returns>The point in the coordinates of <see cref="OnDraw"/>.</returns>
        public Point ClientToContent(Point point) => new(point.X - AutoScrollPosition.X, point.Y - AutoScrollPosition.Y);

        /// <summary>Calls <see cref="WFCView.OnUpdate"/> without a hint.</summary>
        public override void OnInitialUpdate() => OnUpdate(Document, null);

        /// <summary>Redraws the view.</summary>
        /// <param name="document">The changed document.</param>
        /// <param name="hint">Optional application-defined information about the change.</param>
        public override void OnUpdate(WFCDocument document, object? hint) => Invalidate();

        /// <summary>Draws the content, like <c>CView::OnDraw</c>. The origin is the top left of the content.</summary>
        /// <param name="graphics">The graphics, which already have the scroll position.</param>
        protected virtual void OnDraw(Graphics graphics)
        {
        }

        /// <inheritdoc/>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            System.Drawing.Drawing2D.GraphicsState state = e.Graphics.Save();
            e.Graphics.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);
            OnDraw(e.Graphics);
            e.Graphics.Restore(state);
        }

        /// <inheritdoc/>
        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            // Scrolling moves the pixels, which is wrong for anything that is not at a fixed place of the content.
            Invalidate();
        }
    }
}
