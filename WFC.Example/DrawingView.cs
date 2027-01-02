namespace DrSounds.WFC.Example
{
    /// <summary>A view that works with the tool that the user has chosen in the toolbox.</summary>
    public class DrawingView : WFCView
    {
        private const int Reach = 5;
        private DrawingShape? current;
        private Point last;

        public DrawingView()
        {
            DoubleBuffered = true;
            BackColor = SystemColors.Window;
            ForeColor = SystemColors.WindowText;
        }

        private List<DrawingShape> Shapes => (Document as DrawingDocument)?.Shapes ?? [];

        public override void OnUpdate(WFCDocument document, object? hint) => Invalidate();

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Document is null)
                return;
            last = e.Location;
            if (ActiveTool == WFCTool.Pointer)
            {
                // The pointer moves a shape.
                current = ShapeAt(e.Location);
            }
            else if (ActiveTool == DrawingTools.Eraser)
            {
                Erase(e.Location);
            }
            else
            {
                current = new DrawingShape { Tool = ActiveTool.Id, Points = [e.Location, e.Location] };
                Shapes.Add(current);
                Changed();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (e.Button != MouseButtons.Left || e.Location == last)
                return;
            if (ActiveTool == DrawingTools.Eraser)
            {
                Erase(e.Location);
            }
            else if (current is not null)
            {
                if (ActiveTool == WFCTool.Pointer)
                    current.Points = current.Points.ConvertAll(point => new Point(point.X + e.X - last.X, point.Y + e.Y - last.Y));
                else if (ActiveTool == DrawingTools.Pencil)
                    current.Points.Add(e.Location);
                else
                    current.Points[^1] = e.Location;
                Changed();
            }
            last = e.Location;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            current = null;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using Pen pen = new(ForeColor, 2);
            foreach (DrawingShape shape in Shapes)
            {
                Rectangle bounds = BoundsOf(shape);
                if (shape.Tool == DrawingTools.Rectangle.Id)
                    e.Graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width, bounds.Height);
                else if (shape.Tool == DrawingTools.Ellipse.Id)
                    e.Graphics.DrawEllipse(pen, bounds.X, bounds.Y, bounds.Width, bounds.Height);
                else if (shape.Points.Count > 1)
                    e.Graphics.DrawLines(pen, shape.Points.ToArray());
            }
        }

        private static Rectangle BoundsOf(DrawingShape shape) => shape.Points.Count == 0 ? Rectangle.Empty
            : Rectangle.FromLTRB(shape.Points.Min(point => point.X), shape.Points.Min(point => point.Y),
                shape.Points.Max(point => point.X), shape.Points.Max(point => point.Y));

        private DrawingShape? ShapeAt(Point location) =>
            Shapes.FindLast(shape => Rectangle.Inflate(BoundsOf(shape), Reach, Reach).Contains(location));

        private void Erase(Point location)
        {
            if (ShapeAt(location) is { } shape && Shapes.Remove(shape))
                Changed();
        }

        private void Changed()
        {
            Invalidate();
            Document.SetModified();
            Document.UpdateAllViews(this);
        }
    }
}
