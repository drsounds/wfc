using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace DrSounds.WFC
{
    /// <summary>
    /// A <see cref="ToolStrip"/> whose buttons are addressed by command identifier, like the MFC
    /// <c>CToolBarCtrl</c> class.
    /// </summary>
    /// <remarks>
    /// Methods that take a command identifier act on the first button with that identifier and return
    /// <see langword="false"/> if there is none. Methods that take an index throw
    /// <see cref="ArgumentOutOfRangeException"/> if it is invalid. Any <see cref="ToolStripItem"/>, such as a
    /// combo box, can also be added to <see cref="ToolStrip.Items"/> and given a command with <see cref="SetCmdID"/>.
    /// </remarks>
    public class WFCToolBarCtrl : ToolStrip
    {
        internal sealed class ButtonData
        {
            public int CommandId;
            /// <summary>The command as an enum value, if the button was created with one.</summary>
            public Enum? Command;
            public int ImageIndex = -1;
            public Image? Image;
            /// <summary>Identifies an item without a unique command in a saved toolbar layout.</summary>
            public string? Key;
            public WFCToolBarButtonStyle Style;
            public string? ToolTipText;
            /// <summary>The tooltip of the command, for a button without one of its own.</summary>
            public string? CommandToolTipText;
            /// <summary>Whether the text of the item is its tooltip, in a list.</summary>
            public bool IsToolTipShown;
            /// <summary>The layout of the item outside a grid, or null while it is not in one.</summary>
            public (bool AutoSize, Size Size, Padding Margin)? OriginalLayout;
        }

        /// <summary>A separator that is a horizontal line between the rows of a grid.</summary>
        private sealed class CommandSeparator : ToolStripSeparator
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                if (Owner is WFCToolBarCtrl { GridColumns: > 0, gridHorizontal: false } owner)
                    owner.Renderer!.DrawSeparator(new ToolStripSeparatorRenderEventArgs(e.Graphics, this, false));
                else
                    base.OnPaint(e);
            }
        }

        private sealed class CommandButton : ToolStripButton
        {
            private bool forcePressed;

            [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
            public bool ForcePressed
            {
                get => forcePressed;
                set
                {
                    forcePressed = value;
                    Invalidate();
                }
            }

            public override bool Pressed => forcePressed || base.Pressed;

            [AllowNull]
            public override Image Image
            {
                get => disabledImage.Get(this, base.Image)!;
                set => base.Image = value;
            }

            private readonly DisabledImage disabledImage = new();

            protected override void OnPaint(PaintEventArgs e) => disabledImage.Paint(() => base.OnPaint(e));

            protected override void Dispose(bool disposing)
            {
                base.Dispose(disposing);
                if (disposing)
                    disabledImage.Dispose();
            }
        }

        /// <summary>A drop-down button that this class created, unlike those that the application added itself.</summary>
        private sealed class CommandSplitButton : ToolStripSplitButton
        {
            private readonly DisabledImage disabledImage = new();

            [AllowNull]
            public override Image Image
            {
                get => disabledImage.Get(this, base.Image)!;
                set => base.Image = value;
            }

            protected override void OnPaint(PaintEventArgs e) => disabledImage.Paint(() => base.OnPaint(e));

            protected override void Dispose(bool disposing)
            {
                base.Dispose(disposing);
                if (disposing)
                    disabledImage.Dispose();
            }
        }

        /// <summary>
        /// Replaces the image of a disabled button while it is painted. As in MFC, only the dark parts of the image are drawn,
        /// while Windows Forms draws white as light grey.
        /// </summary>
        private sealed class DisabledImage : IDisposable
        {
            private Image? source;
            private Image? image;
            private bool painting;

            public void Paint(Action paint)
            {
                painting = true;
                try
                {
                    paint();
                }
                finally
                {
                    painting = false;
                }
            }

            public Image? Get(ToolStripItem item, Image? normal)
            {
                if (!painting || normal is null || item.Enabled)
                    return normal;
                if (source != normal)
                {
                    image?.Dispose();
                    image = KeepDarkParts(normal);
                    source = normal;
                }
                return image;
            }

            public void Dispose()
            {
                image?.Dispose();
                image = null;
                source = null;
            }

            /// <summary>Makes a black image that is the more transparent the lighter the original is.</summary>
            private static Bitmap KeepDarkParts(Image normal)
            {
                // The brightness is subtracted from the opacity, and white becomes transparent. The factor keeps colors visible.
                const float Strength = 1.5f;
                ColorMatrix matrix = new(
                [
                    [0, 0, 0, -0.299f * Strength, 0],
                    [0, 0, 0, -0.587f * Strength, 0],
                    [0, 0, 0, -0.114f * Strength, 0],
                    [0, 0, 0, Strength, 0],
                    [0, 0, 0, 0, 1]
                ]);
                Bitmap result = new(normal.Width, normal.Height, PixelFormat.Format32bppArgb);
                using ImageAttributes attributes = new();
                attributes.SetColorMatrix(matrix);
                using Graphics graphics = Graphics.FromImage(result);
                graphics.DrawImage(normal, new Rectangle(Point.Empty, normal.Size), 0, 0, normal.Width, normal.Height,
                    GraphicsUnit.Pixel, attributes);
                return result;
            }
        }

        private readonly Dictionary<ToolStripItem, ButtonData> buttons = new();
        private readonly HashSet<ToolStripItem> hookedItems = new();
        private ImageList? ownedImageList;
        private Size buttonSize;
        private bool flat = true;

        /// <summary>Occurs when the user clicks a button that has a command identifier.</summary>
        public event EventHandler<WFCToolBarCommandEventArgs>? Command;

        /// <summary>Occurs before the arrow of a <see cref="WFCToolBarButtonStyle.DropDown"/> button opens its menu.</summary>
        /// <remarks>Fill the <see cref="ToolStripDropDownItem.DropDownItems"/> of the event's item to show a menu.</remarks>
        public event EventHandler<WFCToolBarCommandEventArgs>? DropDown;

        /// <summary>
        /// Gets or sets whether the toolbar starts a new row when it is placed on a <see cref="WFCFrame"/> in the Windows
        /// Forms designer. Otherwise it continues the row of the previous toolbar.
        /// </summary>
        [Category("WFC")]
        [Description("Whether the toolbar starts a new row of the frame, instead of continuing the previous one.")]
        [DefaultValue(true)]
        public bool StartsRow { get; set; } = true;

        /// <summary>
        /// Gets or sets whether separators are lines, like the MFC <c>TBSTYLE_FLAT</c> style. Set this to
        /// <see langword="false"/> to show them as gaps.
        /// </summary>
        [Category("WFC")]
        [Description("Whether separators are lines. Otherwise they are gaps, as in an MFC toolbar without TBSTYLE_FLAT.")]
        [DefaultValue(true)]
        public bool Flat
        {
            get => flat;
            set
            {
                if (flat == value)
                    return;
                flat = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Whether the toolbar is to be shown, unlike <see cref="Control.Visible"/>, which is false until the window is.
        /// </summary>
        internal bool VisibleRequested { get; private set; } = true;

        /// <inheritdoc/>
        protected override void SetVisibleCore(bool visible)
        {
            VisibleRequested = visible;
            base.SetVisibleCore(visible);
        }

        /// <summary>Gets the number of buttons, including separators and hidden buttons.</summary>
        [Browsable(false)]
        public int ButtonCount => Items.Count;

        /// <summary>Appends buttons.</summary>
        /// <param name="buttons">The buttons to add.</param>
        public void AddButtons(params WFCToolBarButton[] buttons)
        {
            ArgumentNullException.ThrowIfNull(buttons);
            SuspendLayout();
            try
            {
                foreach (WFCToolBarButton button in buttons)
                    InsertButton(Items.Count, button);
            }
            finally
            {
                ResumeLayout();
            }
        }

        /// <summary>Inserts a button.</summary>
        /// <param name="index">The zero-based position of the new button.</param>
        /// <param name="button">The button to insert.</param>
        /// <exception cref="ArgumentException">The button combines styles that cannot be combined.</exception>
        public void InsertButton(int index, WFCToolBarButton button)
        {
            ArgumentNullException.ThrowIfNull(button);
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Items.Count);

            ToolStripItem item = CreateItem(button.Style);
            buttons.Add(item, new ButtonData
            {
                CommandId = button.CommandId,
                Command = button.Command,
                ImageIndex = button.ImageIndex,
                Image = button.Image,
                Style = button.Style,
                ToolTipText = button.ToolTipText
            });
            Items.Insert(index, item);
            SetItemText(item, button.Text);
            SetItemState(item, button.State);
        }

        /// <summary>Removes and disposes a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        public void DeleteButton(int index)
        {
            ToolStripItem item = (ToolStripItem)Items[index];
            Items.RemoveAt(index);
            item.Dispose();
        }

        /// <summary>Moves a button.</summary>
        /// <param name="oldIndex">The zero-based index of the button.</param>
        /// <param name="newIndex">The zero-based index of the button after the move.</param>
        public void MoveButton(int oldIndex, int newIndex)
        {
            ToolStripItem item = (ToolStripItem)Items[oldIndex];
            ArgumentOutOfRangeException.ThrowIfNegative(newIndex);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(newIndex, Items.Count);
            buttons.TryGetValue(item, out ButtonData? data);
            Items.RemoveAt(oldIndex);
            if (data is not null)
                buttons[item] = data;
            Items.Insert(newIndex, item);
        }

        /// <summary>Gets a description of a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <returns>A copy of the button's current properties.</returns>
        public WFCToolBarButton GetButton(int index)
        {
            ToolStripItem item = (ToolStripItem)Items[index];
            buttons.TryGetValue(item, out ButtonData? data);
            return new WFCToolBarButton
            {
                Command = data?.Command,
                CommandId = data?.CommandId ?? 0,
                ImageIndex = data?.ImageIndex ?? item.ImageIndex,
                Image = data?.Image,
                Style = data?.Style ?? DefaultStyleOf(item),
                State = GetItemState(item),
                Text = data is { IsToolTipShown: true } ? string.Empty : item.Text ?? string.Empty,
                ToolTipText = data?.ToolTipText
            };
        }

        /// <summary>Replaces a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <param name="button">The new properties of the button.</param>
        /// <remarks>The item that represents the button is replaced, including any drop-down menu it had.</remarks>
        public void SetButton(int index, WFCToolBarButton button)
        {
            _ = (ToolStripItem)Items[index];
            InsertButton(index, button);
            DeleteButton(index + 1);
        }

        /// <summary>Finds the button with a command identifier.</summary>
        /// <param name="commandId">The command identifier.</param>
        /// <returns>The zero-based index of the first matching button, or -1.</returns>
        public int CommandToIndex(int commandId) => FindItem(commandId) is { } item ? Items.IndexOf(item) : -1;

        /// <summary>Gets the command identifier of a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <returns>The command identifier, or zero for separators and items without a command.</returns>
        public int GetCmdID(int index) => buttons.TryGetValue((ToolStripItem)Items[index], out ButtonData? data) ? data.CommandId : 0;

        /// <summary>Sets the command identifier of a button or of an item added to <see cref="ToolStrip.Items"/>.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <param name="commandId">The command identifier.</param>
        public void SetCmdID(int index, int commandId)
        {
            ButtonData data = GetData((ToolStripItem)Items[index]);
            data.CommandId = commandId;
            data.Command = null;
        }

        /// <summary>Sets the command of a button or of an item added to <see cref="ToolStrip.Items"/>.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <param name="command">The command, which is subject to the rule of <see cref="WFCToolBarButton.Command"/>.</param>
        public void SetCmdID(int index, Enum command)
        {
            ArgumentNullException.ThrowIfNull(command);
            ButtonData data = GetData((ToolStripItem)Items[index]);
            data.CommandId = WFCCommandId.From(command);
            data.Command = command;
        }

        /// <summary>Enables or disables a button.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <param name="enable">Whether to enable the button.</param>
        /// <returns>Whether the button was found.</returns>
        public bool EnableButton(int commandId, bool enable = true)
        {
            if (FindItem(commandId) is not { } item)
                return false;
            item.Enabled = enable;
            return true;
        }

        /// <summary>Checks or unchecks a button. Checking a grouped button unchecks the rest of its group.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <param name="check">Whether to check the button.</param>
        /// <returns>Whether the button was found and can be checked.</returns>
        public bool CheckButton(int commandId, bool check = true) =>
            FindItem(commandId) is { } item && SetCheckState(item, check ? CheckState.Checked : CheckState.Unchecked);

        /// <summary>Sets or clears the indeterminate state of a button.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <param name="indeterminate">Whether the button is indeterminate; otherwise it becomes unchecked.</param>
        /// <returns>Whether the button was found and can be checked.</returns>
        public bool Indeterminate(int commandId, bool indeterminate = true) =>
            FindItem(commandId) is { } item &&
            SetCheckState(item, indeterminate ? CheckState.Indeterminate : CheckState.Unchecked);

        /// <summary>Draws a button pressed or released, without clicking it.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <param name="press">Whether to press the button.</param>
        /// <returns>Whether the button was found and can be pressed. Drop-down buttons cannot.</returns>
        public bool PressButton(int commandId, bool press = true)
        {
            if (FindItem(commandId) is not CommandButton button)
                return false;
            button.ForcePressed = press;
            return true;
        }

        /// <summary>Hides or shows a button.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <param name="hide">Whether to hide the button.</param>
        /// <returns>Whether the button was found.</returns>
        public bool HideButton(int commandId, bool hide = true)
        {
            if (FindItem(commandId) is not { } item)
                return false;
            item.Available = !hide;
            return true;
        }

        /// <summary>Gets whether a button exists and is enabled.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <returns>Whether the button is enabled.</returns>
        public bool IsButtonEnabled(int commandId) => HasState(commandId, WFCToolBarButtonState.Enabled);

        /// <summary>Gets whether a button exists and is checked.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <returns>Whether the button is checked.</returns>
        public bool IsButtonChecked(int commandId) => HasState(commandId, WFCToolBarButtonState.Checked);

        /// <summary>Gets whether a button exists and is indeterminate.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <returns>Whether the button is indeterminate.</returns>
        public bool IsButtonIndeterminate(int commandId) => HasState(commandId, WFCToolBarButtonState.Indeterminate);

        /// <summary>Gets whether a button exists and is pressed.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <returns>Whether the button is pressed.</returns>
        public bool IsButtonPressed(int commandId) => HasState(commandId, WFCToolBarButtonState.Pressed);

        /// <summary>Gets whether a button exists and is hidden.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <returns>Whether the button is hidden.</returns>
        public bool IsButtonHidden(int commandId) => HasState(commandId, WFCToolBarButtonState.Hidden);

        /// <summary>Gets the state of a button.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <returns>The state, or null if there is no such button.</returns>
        public WFCToolBarButtonState? GetState(int commandId) =>
            FindItem(commandId) is { } item ? GetItemState(item) : null;

        /// <summary>Replaces the whole state of a button.</summary>
        /// <param name="commandId">The command identifier of the button.</param>
        /// <param name="state">The new state. Include <see cref="WFCToolBarButtonState.Enabled"/> to keep it enabled.</param>
        /// <returns>Whether the button was found.</returns>
        public bool SetState(int commandId, WFCToolBarButtonState state)
        {
            if (FindItem(commandId) is not { } item)
                return false;
            SetItemState(item, state);
            return true;
        }

        /// <summary>Gets the bounds of a button in client coordinates.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <returns>The bounds, or an empty rectangle if the button is hidden.</returns>
        public Rectangle GetItemRect(int index) => ((ToolStripItem)Items[index]) is { Available: true } item ? item.Bounds : Rectangle.Empty;

        /// <summary>Finds the button at a point.</summary>
        /// <param name="point">A point in client coordinates.</param>
        /// <returns>The zero-based index of the button, or -1.</returns>
        public int HitTest(Point point) => GetItemAt(point) is { } item ? Items.IndexOf(item) : -1;

        /// <summary>Sets the image list that <see cref="WFCToolBarButton.ImageIndex"/> refers to.</summary>
        /// <param name="imageList">The image list, or null for none. The caller keeps ownership.</param>
        /// <returns>The previous image list, or null if there was none or the toolbar owned it.</returns>
        public ImageList? SetImageList(ImageList? imageList)
        {
            ImageList? previous = ReferenceEquals(ImageList, ownedImageList) ? null : ImageList;
            ReplaceImageList(imageList);
            return previous;
        }

        /// <summary>Appends the images of a bitmap strip to the image list, creating the list if necessary.</summary>
        /// <param name="bitmap">Images side by side, each the size set with <see cref="SetBitmapSize"/>.</param>
        /// <param name="transparentColor">The color to make transparent, or null to keep the bitmap's own transparency.</param>
        /// <returns>The index of the first image added.</returns>
        /// <exception cref="ArgumentException">The bitmap is not a whole number of images wide, or has the wrong height.</exception>
        public int AddBitmap(Image bitmap, Color? transparentColor = null)
        {
            ArgumentNullException.ThrowIfNull(bitmap);
            Size size = ImageList?.ImageSize ?? ImageScalingSize;
            if (bitmap.Height != size.Height || bitmap.Width % size.Width != 0)
                throw new ArgumentException($"The bitmap must be a strip of {size.Width}x{size.Height} images.", nameof(bitmap));

            if (ImageList is null)
                ReplaceImageList(new ImageList { ColorDepth = ColorDepth.Depth32Bit, ImageSize = size }, owned: true);

            // A copy is needed so that MakeTransparent does not change the caller's bitmap.
            using Bitmap strip = new(bitmap);
            if (transparentColor is { } color)
                strip.MakeTransparent(color);
            int first = ImageList!.Images.Count;
            // Without a handle, the image list would read the strip later, after it has been disposed.
            _ = ImageList.Handle;
            ImageList.Images.AddStrip(strip);
            foreach ((ToolStripItem item, ButtonData data) in buttons)
                ApplyAppearance(item, data);
            return first;
        }

        /// <summary>Sets the size of button images. Call this before <see cref="AddBitmap"/>.</summary>
        /// <param name="size">The size of one image.</param>
        /// <exception cref="InvalidOperationException">The toolbar already has an image list.</exception>
        public void SetBitmapSize(Size size)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size.Width, nameof(size));
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size.Height, nameof(size));
            if (ImageList is not null && ImageList.ImageSize != size)
                throw new InvalidOperationException("The image size cannot change after images have been added.");
            ImageScalingSize = size;
        }

        /// <summary>Sets a fixed size for buttons without text.</summary>
        /// <param name="size">The size of a button, or <see cref="Size.Empty"/> to size buttons automatically.</param>
        public void SetButtonSize(Size size)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(size.Width, nameof(size));
            ArgumentOutOfRangeException.ThrowIfNegative(size.Height, nameof(size));
            buttonSize = size;
            foreach ((ToolStripItem item, ButtonData data) in buttons)
                ApplyAppearance(item, data);
        }

        /// <inheritdoc/>
        protected override void OnItemRemoved(ToolStripItemEventArgs e)
        {
            if (e.Item is { } item)
                buttons.Remove(item);
            base.OnItemRemoved(e);
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                ownedImageList?.Dispose();
                ownedImageList = null;
            }
        }

        /// <summary>Raises the <see cref="Command"/> event.</summary>
        /// <param name="e">The event data.</param>
        protected virtual void OnCommand(WFCToolBarCommandEventArgs e) => Command?.Invoke(this, e);

        /// <summary>Raises the <see cref="DropDown"/> event.</summary>
        /// <param name="e">The event data.</param>
        protected virtual void OnDropDown(WFCToolBarCommandEventArgs e) => DropDown?.Invoke(this, e);

        internal void RaiseDropDown(WFCToolBarCommandEventArgs e) => OnDropDown(e);

        /// <summary>The frame's manager while the toolbar belongs to a <see cref="WFCFrame"/>.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal WFCDockManager? DockManager { get; set; }

        internal const string SeparatorKey = "-";

        private int insertionMark = -1;

        /// <summary>Gets or sets the index where a dragged button would be inserted, or -1.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal int InsertionMark
        {
            get => insertionMark;
            set
            {
                if (insertionMark == value)
                    return;
                insertionMark = value;
                Invalidate();
            }
        }

        /// <summary>Gets the data of an item, creating it for items that the application added itself.</summary>
        internal ButtonData GetData(ToolStripItem item)
        {
            if (!buttons.TryGetValue(item, out ButtonData? data))
            {
                data = new ButtonData { ImageIndex = item.ImageIndex, Style = DefaultStyleOf(item) };
                buttons.Add(item, data);
                HookItem(item);
            }
            return data;
        }

        /// <summary>Gets the text that identifies an item in a saved layout.</summary>
        internal string GetKey(ToolStripItem item) => item is ToolStripSeparator
            ? SeparatorKey
            : GetData(item) is { Key: null } data
                ? data.CommandId.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : GetData(item).Key!;

        /// <summary>Gets whether a button can be recreated from its description; other items can only be moved.</summary>
        internal static bool CanCopy(ToolStripItem item) =>
            item is CommandButton or ToolStripSeparator or CommandSplitButton { HasDropDownItems: false };

        /// <summary>Gets a description of a button that does not depend on this toolbar's image list.</summary>
        internal WFCToolBarButton GetPortableButton(int index)
        {
            WFCToolBarButton button = GetButton(index);
            if (button.Image is null && ImageList is { } images && button.ImageIndex >= 0 && button.ImageIndex < images.Images.Count)
                button = button with { Image = images.Images[button.ImageIndex] };
            return button with { ImageIndex = -1 };
        }

        /// <summary>Removes an item without disposing it, so that it can be attached again.</summary>
        internal ButtonData Detach(ToolStripItem item)
        {
            ButtonData data = GetData(item);
            Items.Remove(item);
            return data;
        }

        /// <summary>Inserts an item with the data that <see cref="Detach"/> returned.</summary>
        internal void Attach(int index, ToolStripItem item, ButtonData data)
        {
            buttons[item] = data;
            HookItem(item);
            Items.Insert(index, item);
            ApplyAppearance(item, data);
        }

        /// <summary>Lets a rebar or a floating window control the size and direction of the toolbar.</summary>
        internal void PrepareForBand(ToolStripLayoutStyle layoutStyle)
        {
            Dock = DockStyle.None;
            AutoSize = false;
            GripStyle = ToolStripGripStyle.Hidden;
            gridHorizontal = layoutStyle == ToolStripLayoutStyle.HorizontalStackWithOverflow;
            Padding = gridColumns > 0 ? new Padding(1) : DefaultPadding;
            LayoutStyle = gridColumns > 0 ? ToolStripLayoutStyle.Flow : layoutStyle;
            if (gridColumns > 0)
                ArrangeGrid();
        }

        #region Grid

        private int gridColumns;
        private int gridLines;
        private int gridWidth;
        private int gridLimit;
        private bool gridHorizontal;
        private Size gridSize;

        /// <summary>
        /// Gets or sets the number of columns of a toolbox, or of rows if it is horizontal. One is a list with the names of the
        /// buttons, and zero an ordinary toolbar. Call <see cref="PrepareForBand"/> after changing it.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal int GridColumns
        {
            get => gridColumns;
            set
            {
                if (gridColumns == value)
                    return;
                gridColumns = value;
                gridLines = 0;
                SuspendLayout();
                foreach (ToolStripItem item in Items.Cast<ToolStripItem>().ToArray())
                    ApplyAppearance(item, GetData(item));
                ResumeLayout();
            }
        }

        /// <summary>Sets the width of the rows of a list.</summary>
        internal void SetGridWidth(int width) => gridWidth = width;

        /// <summary>Sets the length that a grid may have before it gets another column, or zero if there is no limit.</summary>
        internal void SetGridLimit(int limit) => gridLimit = limit;

        private int GridCellLength => Math.Max(Math.Max(ImageScalingSize.Width, ImageScalingSize.Height) + 2 * LogicalToDeviceUnits(4),
            Math.Max(buttonSize.Width, buttonSize.Height));

        private int GetGridRowWidth(int lines) =>
            gridColumns == 1 ? Math.Max(GridCellLength, gridWidth - Padding.Horizontal) : lines * GridCellLength;

        private Size GetGridItemSize(ToolStripItem item, int lines)
        {
            int cell = GridCellLength;
            int gap = LogicalToDeviceUnits(7);
            if (gridHorizontal)
                return item is ToolStripSeparator ? new Size(gap, cell)
                    : IsGridCell(item) ? new Size(cell, cell)
                    : new Size(Math.Max(cell, item.GetPreferredSize(Size.Empty).Width), cell);
            int width = GetGridRowWidth(lines);
            return item is ToolStripSeparator ? new Size(width, gap)
                : gridColumns > 1 && IsGridCell(item) ? new Size(cell, cell)
                : new Size(width, cell);
        }

        /// <summary>Gets whether an item only shows its image. Others need the width of the toolbox.</summary>
        private static bool IsGridCell(ToolStripItem item) =>
            item is CommandButton { DisplayStyle: ToolStripItemDisplayStyle.Image };

        /// <summary>Gives the items the sizes of the smallest grid that is not longer than the limit.</summary>
        private Size ArrangeGrid()
        {
            ToolStripItem[] items = Items.Cast<ToolStripItem>().Where(item => item.Available).ToArray();
            int lines = gridColumns;
            Size size;
            while (true)
            {
                Size[] sizes = items.Select(item => GetGridItemSize(item, lines)).ToArray();
                size = gridHorizontal ? MeasureRows(sizes, lines) : MeasureGrid(sizes, GetGridRowWidth(lines));
                int length = gridHorizontal ? size.Width + Padding.Horizontal : size.Height + Padding.Vertical;
                if (gridColumns == 1 || gridLimit <= 0 || length <= gridLimit || lines >= items.Length)
                    break;
                lines++;
            }
            size += Padding.Size;
            size.Width += GridGripWidth;
            if (lines == gridLines && size == gridSize && items.All(item => item.Size == GetGridItemSize(item, lines)))
                return size;
            gridLines = lines;
            gridSize = size;
            SuspendLayout();
            foreach (ToolStripItem item in items)
                item.Size = GetGridItemSize(item, lines);
            ResumeLayout();
            return size;
        }

        /// <summary>Gets the narrowest grid with a number of rows.</summary>
        private static Size MeasureRows(Size[] sizes, int rows)
        {
            if (sizes.Length == 0)
                return Size.Empty;
            int height = sizes.Max(size => size.Height);
            int low = sizes.Max(size => size.Width);
            int high = Math.Max(low, sizes.Sum(size => size.Width));
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (MeasureGrid(sizes, middle).Height <= rows * height)
                    high = middle;
                else
                    low = middle + 1;
            }
            return MeasureGrid(sizes, low);
        }

        /// <summary>Measures items that start a new row when there is no space for them, like the Flow layout.</summary>
        private static Size MeasureGrid(Size[] sizes, int width)
        {
            int x = 0, row = 0, height = 0;
            foreach (Size size in sizes)
            {
                if (x > 0 && x + size.Width > width)
                {
                    height += row;
                    x = row = 0;
                }
                x += size.Width;
                row = Math.Max(row, size.Height);
            }
            return new Size(width, height + row);
        }

#if WINDOWS
        // A floating toolbar is moved by its caption.
        private static int GridGripWidth => 0;
#else
        private int GridGripWidth => GripStyle == ToolStripGripStyle.Visible ? 8 : 0;

        /// <summary>Places the buttons of a grid, because the Flow layout of Majorsilence.Forms stretches them.</summary>
        protected override void LayoutItems()
        {
            base.LayoutItems();
            if (gridColumns == 0)
                return;
            int left = Padding.Left + GridGripWidth;
            int right = Math.Max(left, gridSize.Width - Padding.Right);
            int x = left, y = Padding.Top, row = 0;
            foreach (ToolStripItem item in Items.OfType<ToolStripItem>().Where(item => item.Available))
            {
                Size size = GetGridItemSize(item, Math.Max(gridLines, gridColumns));
                if (x > left && x + size.Width > right)
                {
                    x = left;
                    y += row;
                    row = 0;
                }
                item.SetBounds(x, y, size.Width, size.Height);
                x += size.Width;
                row = Math.Max(row, size.Height);
            }
        }
#endif

        private void EnterGrid(ToolStripItem item, ButtonData data)
        {
            data.OriginalLayout = (item.AutoSize, item.Size, item.Margin);
            item.Margin = Padding.Empty;
            if (item is CommandButton or CommandSplitButton)
            {
                bool hasImage = item.DisplayStyle != ToolStripItemDisplayStyle.Text;
                if (gridColumns == 1)
                {
                    if (string.IsNullOrEmpty(item.Text) && item.ToolTipText is { Length: > 0 } toolTip)
                    {
                        data.IsToolTipShown = true;
                        item.Text = toolTip;
                    }
                    item.DisplayStyle = hasImage ? ToolStripItemDisplayStyle.ImageAndText : ToolStripItemDisplayStyle.Text;
                    item.TextImageRelation = TextImageRelation.ImageBeforeText;
                    item.ImageAlign = item.TextAlign = ContentAlignment.MiddleLeft;
                }
                else if (hasImage)
                {
                    item.DisplayStyle = ToolStripItemDisplayStyle.Image;
                }
            }
            item.AutoSize = false;
            item.Size = GetGridItemSize(item, Math.Max(gridLines, gridColumns));
        }

        private static void LeaveGrid(ToolStripItem item, ButtonData data)
        {
            if (data.OriginalLayout is not { } original)
                return;
            data.OriginalLayout = null;
            item.Margin = original.Margin;
            item.AutoSize = original.AutoSize;
            if (!original.AutoSize)
                item.Size = original.Size;
            if (data.IsToolTipShown)
                item.Text = string.Empty;
            data.IsToolTipShown = false;
            if (item is CommandButton or CommandSplitButton)
                item.ImageAlign = item.TextAlign = ContentAlignment.MiddleCenter;
        }

        #endregion

        /// <summary>Gets the size that shows all buttons, with room to drop buttons on an empty toolbar.</summary>
        internal Size GetBandSize(int width = 0)
        {
            if (gridColumns > 0)
                return ArrangeGrid();
#if WINDOWS
            Size size = GetPreferredSize(new Size(width, 0));
#else
            Size size = MeasureItems(width);
#endif
            int min = LogicalToDeviceUnits(24);
            return new Size(Math.Max(size.Width, min), Math.Max(size.Height, min));
        }

#if !WINDOWS
        /// <summary>Measures the buttons, because a toolbar of Majorsilence.Forms prefers the width of its container.</summary>
        private Size MeasureItems(int width)
        {
            const int margin = 14; // The space that the toolbar leaves around its items.
            bool vertical = LayoutStyle == ToolStripLayoutStyle.VerticalStackWithOverflow;
            int line = 0, lineThickness = 0, length = 0, thickness = 0;
            foreach (ToolStripItem item in Items.OfType<ToolStripItem>().Where(item => item.Available))
            {
                Size size = item.AutoSize ? item.GetPreferredSize(Size.Empty) : item.Size;
                int along = vertical ? size.Height : size.Width;
                if (width > 0 && line > 0 && line + along > width - margin)
                {
                    thickness += lineThickness;
                    line = lineThickness = 0;
                }
                line += along;
                lineThickness = Math.Max(lineThickness, vertical ? size.Width : size.Height);
                length = Math.Max(length, line);
            }
            length += margin;
            thickness += lineThickness;
            return vertical ? new Size(thickness, length) : new Size(length, thickness);
        }
#endif

        /// <inheritdoc/>
        protected override void OnPaint(PaintEventArgs e)
        {
            if (flat)
            {
                base.OnPaint(e);
            }
            else
            {
                // The background has already been painted, so the separators become gaps, whatever draws them.
                GraphicsState state = e.Graphics.Save();
                foreach (ToolStripSeparator separator in Items.OfType<ToolStripSeparator>().Where(IsOnToolBar))
                    e.Graphics.ExcludeClip(separator.Bounds);
                base.OnPaint(e);
                e.Graphics.Restore(state);
            }
            if (insertionMark < 0)
                return;

            bool vertical = LayoutStyle == ToolStripLayoutStyle.VerticalStackWithOverflow || gridColumns == 1;
            ToolStripItem? next = Items.Cast<ToolStripItem>().Skip(insertionMark).FirstOrDefault(IsOnToolBar);
            ToolStripItem? previous = Items.Cast<ToolStripItem>().Take(insertionMark).LastOrDefault(IsOnToolBar);
            Rectangle bounds = next?.Bounds ?? previous?.Bounds ?? DisplayRectangle;
            bool atEnd = next is null && previous is not null;
            int thickness = LogicalToDeviceUnits(2);
            Rectangle mark = vertical
                ? new Rectangle(bounds.X, atEnd ? bounds.Bottom - thickness : bounds.Y, bounds.Width, thickness)
                : new Rectangle(atEnd ? bounds.Right - thickness : bounds.X, bounds.Y, thickness, bounds.Height);
            e.Graphics.FillRectangle(SystemBrushes.WindowText, mark);
        }

        /// <summary>Starts to drag the toolbar if the user presses an empty part of it, as in MFC.</summary>
        /// <param name="e">The event data.</param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || e.Clicks > 1 || DesignMode || GetItemAt(e.Location) is not (null or ToolStripSeparator))
                return;
            if (Parent is WFCReBar reBar)
                reBar.StartDrag(this, PointToScreen(e.Location));
            else if (FindForm() is WFCMiniFrame miniFrame)
                miniFrame.StartDrag(PointToScreen(e.Location));
        }

        /// <inheritdoc/>
        protected override void WndProc(ref Message m)
        {
            const int WM_MOUSEACTIVATE = 0x0021;
            const int MA_NOACTIVATE = 3;
            base.WndProc(ref m);
            // Buttons in a floating window work on the first click and leave the focus in the document. While
            // customizing, the dialog stays active. Otherwise a ToolStrip in an inactive window ignores that click.
            if (m.Msg == WM_MOUSEACTIVATE && (FindForm() is WFCMiniFrame or WFCPaneFrame || DockManager is { IsCustomizing: true }))
                m.Result = MA_NOACTIVATE;
        }

        internal static bool IsOnToolBar(ToolStripItem item) =>
            item.Available && item.Placement == ToolStripItemPlacement.Main;

        internal void ClearButtons()
        {
            SuspendLayout();
            try
            {
                while (Items.Count > 0)
                    DeleteButton(Items.Count - 1);
            }
            finally
            {
                ResumeLayout();
            }
        }

        internal void ReplaceImageList(ImageList? imageList, bool owned = false)
        {
            ImageList? oldOwned = ownedImageList;
            ownedImageList = owned ? imageList : null;
            ImageList = imageList;
            if (imageList is not null)
                ImageScalingSize = imageList.ImageSize;
            foreach ((ToolStripItem item, ButtonData data) in buttons)
                ApplyAppearance(item, data);
            if (!ReferenceEquals(oldOwned, imageList))
                oldOwned?.Dispose();
        }

        internal bool SetCheckState(ToolStripItem item, CheckState state)
        {
            if (item is not ToolStripButton button)
                return false;

            if (state == CheckState.Checked && StyleOf(item).HasFlag(WFCToolBarButtonStyle.CheckGroup))
            {
                int index = Items.IndexOf(item);
                for (int i = index - 1; i >= 0 && StyleOf((ToolStripItem)Items[i]).HasFlag(WFCToolBarButtonStyle.Group); i--)
                    Uncheck((ToolStripItem)Items[i]);
                for (int i = index + 1; i < Items.Count && StyleOf((ToolStripItem)Items[i]).HasFlag(WFCToolBarButtonStyle.Group); i++)
                    Uncheck((ToolStripItem)Items[i]);
            }
            button.CheckState = state;
            return true;

            static void Uncheck(ToolStripItem other)
            {
                if (other is ToolStripButton otherButton)
                    otherButton.CheckState = CheckState.Unchecked;
            }
        }

        internal void SetItemText(ToolStripItem item, string? text)
        {
            text ??= string.Empty;
            if (buttons.TryGetValue(item, out ButtonData? data))
                data.IsToolTipShown = false;
            if (item.Text != text)
                item.Text = text;
            if (data is not null)
                ApplyAppearance(item, data);
        }

        internal void SetItemToolTip(ToolStripItem item, string? text)
        {
            if (buttons.TryGetValue(item, out ButtonData? data))
            {
                data.ToolTipText = text;
                ApplyAppearance(item, data);
            }
        }

        internal void SetCommandToolTip(ToolStripItem item, string? text)
        {
            if (!buttons.TryGetValue(item, out ButtonData? data) || data.CommandToolTipText == text)
                return;
            data.CommandToolTipText = text;
            if (string.IsNullOrEmpty(data.ToolTipText))
                ApplyAppearance(item, data);
        }

        private WFCToolBarButtonStyle StyleOf(ToolStripItem item) =>
            buttons.TryGetValue(item, out ButtonData? data) ? data.Style : DefaultStyleOf(item);

        private static WFCToolBarButtonStyle DefaultStyleOf(ToolStripItem item) => item switch
        {
            ToolStripSeparator => WFCToolBarButtonStyle.Separator,
            ToolStripDropDownItem => WFCToolBarButtonStyle.DropDown,
            ToolStripButton { CheckOnClick: true } => WFCToolBarButtonStyle.Check,
            _ => WFCToolBarButtonStyle.Button
        };

        private ToolStripItem? FindItem(int commandId)
        {
            if (commandId == 0)
                return null;
            foreach (ToolStripItem item in Items)
            {
                if (buttons.TryGetValue(item, out ButtonData? data) && data.CommandId == commandId)
                    return item;
            }
            return null;
        }

        private bool HasState(int commandId, WFCToolBarButtonState state) =>
            GetState(commandId) is { } current && current.HasFlag(state);

        private static WFCToolBarButtonState GetItemState(ToolStripItem item)
        {
            WFCToolBarButtonState state = WFCToolBarButtonState.None;
            // ToolStripItem.Enabled also reflects the toolbar itself, as a disabled window does in MFC.
            if (item.Enabled)
                state |= WFCToolBarButtonState.Enabled;
            if (!item.Available)
                state |= WFCToolBarButtonState.Hidden;
            if (item.Pressed)
                state |= WFCToolBarButtonState.Pressed;
            if (item is ToolStripButton button)
            {
                state |= button.CheckState switch
                {
                    CheckState.Checked => WFCToolBarButtonState.Checked,
                    CheckState.Indeterminate => WFCToolBarButtonState.Indeterminate,
                    _ => WFCToolBarButtonState.None
                };
            }
            return state;
        }

        private void SetItemState(ToolStripItem item, WFCToolBarButtonState state)
        {
            item.Enabled = state.HasFlag(WFCToolBarButtonState.Enabled);
            item.Available = !state.HasFlag(WFCToolBarButtonState.Hidden);
            if (item is CommandButton button)
                button.ForcePressed = state.HasFlag(WFCToolBarButtonState.Pressed);
            SetCheckState(item, state.HasFlag(WFCToolBarButtonState.Indeterminate) ? CheckState.Indeterminate
                : state.HasFlag(WFCToolBarButtonState.Checked) ? CheckState.Checked
                : CheckState.Unchecked);
        }

        private ToolStripItem CreateItem(WFCToolBarButtonStyle style)
        {
            ToolStripItem item = style switch
            {
                WFCToolBarButtonStyle.Separator => new CommandSeparator(),
                WFCToolBarButtonStyle.DropDown => new CommandSplitButton(),
                WFCToolBarButtonStyle.Button or WFCToolBarButtonStyle.Check or WFCToolBarButtonStyle.Group
                    or WFCToolBarButtonStyle.CheckGroup => new CommandButton(),
                _ => throw new ArgumentException($"The button style '{style}' is not supported.", nameof(style))
            };
            HookItem(item);
            return item;
        }

        private void HookItem(ToolStripItem item)
        {
            // An item that returns to the toolbar already has the handlers.
            if (!hookedItems.Add(item))
                return;
            WFCPlatform.AddDisposed(item, (_, _) => hookedItems.Remove(item));
            if (item is ToolStripSplitButton splitButton)
            {
                splitButton.ButtonClick += (_, _) => RaiseCommand(item);
                splitButton.DropDownOpening += (_, _) =>
                {
                    if (buttons.TryGetValue(item, out ButtonData? data) && data.CommandId != 0)
                        OnDropDown(new WFCToolBarCommandEventArgs(data.CommandId, item));
                };
            }
            else if (item is CommandButton button)
            {
                button.Click += (_, _) =>
                {
                    WFCToolBarButtonStyle style = StyleOf(button);
                    if (style.HasFlag(WFCToolBarButtonStyle.CheckGroup))
                        SetCheckState(button, CheckState.Checked);
                    else if (style.HasFlag(WFCToolBarButtonStyle.Check))
                        SetCheckState(button, button.Checked ? CheckState.Unchecked : CheckState.Checked);
                    RaiseCommand(button);
                };
            }
            else if (item is ToolStripComboBox comboBox)
            {
                comboBox.ComboBox.SelectionChangeCommitted += (_, _) => RaiseCommand(item);
            }
            else if (item is not ToolStripSeparator)
            {
                item.Click += (_, _) => RaiseCommand(item);
            }
        }

        private void RaiseCommand(ToolStripItem item)
        {
            if (buttons.TryGetValue(item, out ButtonData? data) && data.CommandId != 0)
                OnCommand(new WFCToolBarCommandEventArgs(data.CommandId, item));
        }

        private void ApplyAppearance(ToolStripItem item, ButtonData data)
        {
            LeaveGrid(item, data);
            SetAppearance(item, data);
            if (gridColumns > 0)
                EnterGrid(item, data);
        }

        private void SetAppearance(ToolStripItem item, ButtonData data)
        {
            // Items that the application created itself keep the appearance it gave them.
            if (item is not (CommandButton or CommandSplitButton))
                return;

            bool hasText = !string.IsNullOrEmpty(item.Text);
            bool hasIndex = data.ImageIndex >= 0 && ImageList is { } images && data.ImageIndex < images.Images.Count;
            bool hasImage = data.Image is not null || hasIndex;
            // Setting one of these properties clears the other.
            if (data.Image is not null)
                item.Image = data.Image;
            else
                item.ImageIndex = hasIndex ? data.ImageIndex : -1;
            item.DisplayStyle = hasImage
                ? hasText ? ToolStripItemDisplayStyle.ImageAndText : ToolStripItemDisplayStyle.Image
                : ToolStripItemDisplayStyle.Text;
            item.TextImageRelation = TextImageRelation.ImageAboveText;
            string? toolTipText = string.IsNullOrEmpty(data.ToolTipText) ? data.CommandToolTipText : data.ToolTipText;
            item.ToolTipText = toolTipText!;
            item.AccessibleName = (hasText ? null : toolTipText)!;
            item.AutoSize = hasText || buttonSize.IsEmpty;
            if (!item.AutoSize)
                item.Size = buttonSize;
        }
    }
}
