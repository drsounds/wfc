namespace DrSounds.WFC.Example
{
    /// <summary>A shape of a <see cref="DrawingDocument"/>: what the tool with the same identifier draws.</summary>
    public class DrawingShape
    {
        public string Tool = "";
        public List<Point> Points = [];
    }

    /// <summary>A document with shapes that the user draws with the tools of <see cref="DrawingTools"/>.</summary>
    public class DrawingDocument : WFCDocument
    {
        public List<DrawingShape> Shapes { get; } = [];

        public override void Serialize(WFCArchive archive)
        {
            archive.SerializeList(Shapes, (WFCArchive archive, ref DrawingShape shape) =>
            {
                shape ??= new DrawingShape();
                archive.Serialize(ref shape.Tool);
                archive.SerializeList(shape.Points, (WFCArchive archive, ref Point point) => archive.Serialize(ref point));
            });
        }
    }
}
