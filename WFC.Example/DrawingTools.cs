namespace DrSounds.WFC.Example
{
    /// <summary>The tools of the document types, which the toolbox shows while a document of the type is active.</summary>
    public static class DrawingTools
    {
        public static WFCTool Pencil { get; } = new("Pencil", "Pencil", Draw((graphics, pen) =>
            graphics.DrawLines(pen, [new Point(2, 11), new Point(5, 5), new Point(8, 11), new Point(10, 6), new Point(13, 9)])))
        {
            Description = "Draw a freehand line",
            Cursor = Cursors.Cross
        };

        public static WFCTool Line { get; } = new("Line", "Line", Draw((graphics, pen) => graphics.DrawLine(pen, 2, 13, 13, 2)))
        {
            Description = "Draw a straight line",
            Cursor = Cursors.Cross
        };

        public static WFCTool Rectangle { get; } = new("Rectangle", "Rectangle",
            Draw((graphics, pen) => graphics.DrawRectangle(pen, 2, 4, 11, 8)))
        {
            Description = "Draw a rectangle",
            Cursor = Cursors.Cross
        };

        public static WFCTool Ellipse { get; } = new("Ellipse", "Ellipse",
            Draw((graphics, pen) => graphics.DrawEllipse(pen, 2, 4, 11, 8)))
        {
            Description = "Draw an ellipse",
            Cursor = Cursors.Cross
        };

        public static WFCTool Eraser { get; } = new("Eraser", "Eraser", Draw((graphics, pen) =>
        {
            using SolidBrush brush = new(Color.LightPink);
            Point[] shape = [new(2, 10), new(8, 3), new(13, 6), new(7, 13)];
            graphics.FillPolygon(brush, shape);
            graphics.DrawPolygon(pen, shape);
        }))
        {
            Description = "Remove the shapes that you point at",
            Cursor = Cursors.No
        };

        public static WFCTool InsertDate { get; } = new("InsertDate", "Insert Date")
        {
            Description = "Insert the date where you click"
        };

        public static WFCTool DeleteWord { get; } = new("DeleteWord", "Word Eraser")
        {
            Description = "Delete the word that you click"
        };

        private static Bitmap Draw(Action<Graphics, Pen> draw)
        {
            Bitmap bitmap = new(16, 16);
            using Graphics graphics = Graphics.FromImage(bitmap);
            using Pen pen = new(Color.FromArgb(0, 84, 166), 2);
            draw(graphics, pen);
            return bitmap;
        }
    }
}
