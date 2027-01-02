namespace DrSounds.WFC
{
    /// <summary>
    /// A tool of a <see cref="WFCToolBox"/>, such as a pencil. The user chooses one, and the views of the document type work
    /// with it until the user chooses another.
    /// </summary>
    public class WFCTool
    {
        private const string SeparatorId = "-";
        private const string PointerId = "Pointer";

        private static WFCTool? pointer;
        private static WFCTool? separator;
        private Image? defaultImage;

        /// <summary>Initializes a tool.</summary>
        /// <param name="id">
        /// A name that identifies the tool in its set and in the layout that the user saves, such as "Pencil". Do not change it
        /// in a new version, and do not translate it.
        /// </param>
        /// <param name="text">The name that the user sees.</param>
        /// <param name="image">
        /// An image of 16 by 16 pixels, or null for a letter. The caller keeps ownership.
        /// </param>
        public WFCTool(string id, string text, Image? image = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(id);
            ArgumentException.ThrowIfNullOrWhiteSpace(text);
            if (id == SeparatorId)
                throw new ArgumentException("Use WFCTool.Separator for a separator.", nameof(id));
            Id = id;
            Text = text;
            Image = image;
            CommandId = WFCCommandId.Register($"WFC.Tool.{id}");
        }

        private WFCTool()
        {
            Id = SeparatorId;
            Text = string.Empty;
        }

        /// <summary>
        /// Gets the tool that every <see cref="WFCToolSet"/> starts with. It has no cursor of its own, so the view behaves as it
        /// does without a toolbox.
        /// </summary>
        public static WFCTool Pointer => pointer ??= new WFCTool(PointerId, "Pointer") { Description = "Select with the pointer" };

        /// <summary>Gets a line between groups of tools. A set can contain it several times.</summary>
        public static WFCTool Separator => separator ??= new WFCTool();

        /// <summary>Gets the name that identifies the tool.</summary>
        public string Id { get; }

        /// <summary>Gets the name that the user sees.</summary>
        public string Text { get; }

        /// <summary>Gets the image, or null for the first letter of <see cref="Text"/>.</summary>
        public Image? Image { get; init; }

        /// <summary>Gets the sentence that the status bar shows, or null for <see cref="Text"/>.</summary>
        public string? Description { get; init; }

        /// <summary>
        /// Gets the cursor of the view while the tool is active, or null for the cursor that the view has without a tool. The
        /// caller keeps ownership.
        /// </summary>
        public Cursor? Cursor { get; init; }

        /// <summary>Gets or sets an object of the application that belongs to the tool.</summary>
        public object? Tag { get; set; }

        /// <summary>Gets the identifier of the command that chooses the tool.</summary>
        public int CommandId { get; }

        /// <summary>
        /// Gets the command that chooses the tool, for <see cref="WFCFrame.AddMenuCommand"/>,
        /// <see cref="WFCFrame.AddAccelerator"/>, and <see cref="WFCFrame.ExecuteCommand"/>. It is disabled while the toolbox does
        /// not have the tool.
        /// </summary>
        public Enum Command => (WFCCommand)CommandId;

        internal bool IsSeparator => Id == SeparatorId;

        internal bool IsPointer => Id == PointerId;

        /// <summary>Gets the button of the tool.</summary>
        internal WFCToolBarButton CreateButton() => new()
        {
            Command = Command,
            Image = Image ?? (defaultImage ??= CreateImage()),
            ToolTipText = Text
        };

        /// <inheritdoc/>
        public override string ToString() => Text;

        private Bitmap CreateImage()
        {
            Bitmap bitmap = new(16, 16);
            using Graphics graphics = Graphics.FromImage(bitmap);
            if (IsPointer)
            {
                Point[] arrow = [new(4, 1), new(4, 12), new(7, 9), new(9, 14), new(11, 13), new(9, 9), new(12, 9)];
                graphics.FillPolygon(Brushes.White, arrow);
                graphics.DrawPolygon(Pens.Black, arrow);
                return bitmap;
            }
            using Font font = new("Arial", 12, FontStyle.Bold, GraphicsUnit.Pixel);
            string letter = System.Globalization.StringInfo.GetNextTextElement(Text).ToUpperInvariant();
            SizeF size = graphics.MeasureString(letter, font);
            using SolidBrush brush = new(Color.FromArgb(64, 64, 64));
            graphics.DrawString(letter, font, brush, (16 - size.Width) / 2, (16 - size.Height) / 2);
            return bitmap;
        }
    }
}
