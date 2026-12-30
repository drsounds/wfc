using System.ComponentModel;

namespace DrSounds.WFC
{
    /// <summary>
    /// A dockable command bar, like the MFC <c>CToolBar</c> class. It shows a <see cref="WFCToolBarCtrl"/> in a
    /// <see cref="ToolStripContainer"/> or <see cref="ToolStripPanel"/>.
    /// </summary>
    /// <remarks>
    /// This class addresses buttons by index; use <see cref="ToolBarCtrl"/> to address them by command identifier.
    /// Closing the window that contains the bar disposes it.
    /// </remarks>
    [ToolboxItem(false)]
    public class WFCToolBar : Component
    {
        /// <summary>The command identifier that stands for a separator in <see cref="SetButtons"/>.</summary>
        public const int Separator = 0;

        private bool updating;

        /// <summary>Initializes a toolbar without buttons.</summary>
        public WFCToolBar() : this(new WFCToolBarCtrl())
        {
        }

        /// <summary>Initializes a toolbar for an existing control, such as one from the Windows Forms designer.</summary>
        /// <param name="toolBarCtrl">The control, which the toolbar disposes.</param>
        public WFCToolBar(WFCToolBarCtrl toolBarCtrl)
        {
            ArgumentNullException.ThrowIfNull(toolBarCtrl);
            ToolBarCtrl = toolBarCtrl;
            ToolBarCtrl.Command += (_, e) =>
            {
                if (DockManager is { } manager)
                    manager.RouteCommand(this, e);
                else
                    OnCommand(e);
            };
            // The event is static, so it may only refer to the toolbar while its window exists.
            if (ToolBarCtrl.IsHandleCreated)
                WFCPlatform.Idle += Application_Idle;
            ToolBarCtrl.HandleCreated += (_, _) => WFCPlatform.Idle += Application_Idle;
            ToolBarCtrl.HandleDestroyed += (_, _) => WFCPlatform.Idle -= Application_Idle;
        }

        /// <summary>Occurs when the user chooses a command, like the MFC <c>ON_COMMAND</c> message.</summary>
        public event EventHandler<WFCToolBarCommandEventArgs>? Command;

        /// <summary>
        /// Occurs for each visible button with a command when the application becomes idle, like the MFC
        /// <c>ON_UPDATE_COMMAND_UI</c> message.
        /// </summary>
        /// <remarks>
        /// Handlers must be fast. Buttons that no handler updates keep their state, unless they have a
        /// <see cref="WFCToolBarButton.Command"/>.
        /// </remarks>
        public event EventHandler<WFCToolBarUpdateEventArgs>? UpdateCommandUI;

        /// <summary>Gets the control that shows the buttons.</summary>
        [Browsable(false)]
        public WFCToolBarCtrl ToolBarCtrl { get; }

        /// <summary>Gets or sets the name that identifies the toolbar in a saved layout. Uses <see cref="Title"/> if empty.</summary>
        [DefaultValue("")]
        public string Name { get; set; } = string.Empty;

        /// <summary>The frame's manager while the toolbar belongs to a <see cref="WFCFrame"/>.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal WFCDockManager? DockManager
        {
            get => ToolBarCtrl.DockManager;
            set => ToolBarCtrl.DockManager = value;
        }

        /// <summary>Gets or sets the title of the toolbar, which floating windows and assistive technology show.</summary>
        [DefaultValue("")]
        public string Title
        {
            get => ToolBarCtrl.Text;
            set
            {
                ToolBarCtrl.Text = value;
                ToolBarCtrl.AccessibleName = value;
            }
        }

        /// <summary>Loads the button images and creates the buttons in one step.</summary>
        /// <param name="bitmap">Images side by side, one for each command that is not a separator.</param>
        /// <param name="imageSize">The size of one image.</param>
        /// <param name="commandIds">The command identifiers; <see cref="Separator"/> inserts a separator.</param>
        public void LoadToolBar(Image bitmap, Size imageSize, params int[] commandIds)
        {
            ArgumentNullException.ThrowIfNull(commandIds);
            LoadBitmap(bitmap, imageSize);
            SetButtons(commandIds);
        }

        /// <summary>Loads the button images and creates the buttons in one step.</summary>
        /// <param name="bitmap">Images side by side, one for each command that is not a separator.</param>
        /// <param name="imageSize">The size of one image.</param>
        /// <param name="first">The command of the first button.</param>
        /// <param name="others">The commands of the other buttons; null inserts a separator.</param>
        public void LoadToolBar(Image bitmap, Size imageSize, Enum first, params Enum?[] others)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(others);
            LoadBitmap(bitmap, imageSize);
            SetButtons(first, others);
        }

        /// <summary>Replaces the button images.</summary>
        /// <param name="bitmap">Images side by side.</param>
        /// <param name="imageSize">The size of one image.</param>
        /// <param name="transparentColor">The color to make transparent, or null to keep the bitmap's own transparency.</param>
        public void LoadBitmap(Image bitmap, Size imageSize, Color? transparentColor = null)
        {
            ArgumentNullException.ThrowIfNull(bitmap);
            ToolBarCtrl.ReplaceImageList(null);
            ToolBarCtrl.SetBitmapSize(imageSize);
            ToolBarCtrl.AddBitmap(bitmap, transparentColor);
        }

        /// <summary>Replaces all buttons.</summary>
        /// <param name="commandIds">
        /// The command identifiers; <see cref="Separator"/> inserts a separator. The other buttons use consecutive images.
        /// </param>
        public void SetButtons(params int[] commandIds)
        {
            ArgumentNullException.ThrowIfNull(commandIds);
            int imageIndex = 0;
            WFCToolBarButton[] buttons = commandIds
                .Select(id => id == Separator
                    ? WFCToolBarButton.Separator()
                    : new WFCToolBarButton { CommandId = id, ImageIndex = imageIndex++ })
                .ToArray();
            ToolBarCtrl.ClearButtons();
            ToolBarCtrl.AddButtons(buttons);
        }

        /// <summary>Replaces all buttons.</summary>
        /// <param name="first">The command of the first button.</param>
        /// <param name="others">
        /// The commands of the other buttons; null inserts a separator. The buttons use consecutive images.
        /// </param>
        public void SetButtons(Enum first, params Enum?[] others)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentNullException.ThrowIfNull(others);
            int imageIndex = 0;
            WFCToolBarButton[] buttons = others.Prepend(first)
                .Select(command => command is null || WFCCommandId.From(command) == Separator
                    ? WFCToolBarButton.Separator()
                    : new WFCToolBarButton { Command = command, ImageIndex = imageIndex++ })
                .ToArray();
            ToolBarCtrl.ClearButtons();
            ToolBarCtrl.AddButtons(buttons);
        }

        /// <summary>Sets the size of the buttons and their images. Call this before loading images.</summary>
        /// <param name="buttonSize">The size of a button without text. MFC requires a margin of at least 7 by 6 pixels.</param>
        /// <param name="imageSize">The size of one image.</param>
        /// <exception cref="ArgumentException">The button is too small for the image.</exception>
        public void SetSizes(Size buttonSize, Size imageSize)
        {
            if (buttonSize.Width < imageSize.Width + 7 || buttonSize.Height < imageSize.Height + 6)
                throw new ArgumentException("The button must be at least 7 pixels wider and 6 pixels higher than the image.", nameof(buttonSize));
            ToolBarCtrl.SetBitmapSize(imageSize);
            ToolBarCtrl.SetButtonSize(buttonSize);
        }

        /// <summary>Finds the button with a command identifier.</summary>
        /// <param name="commandId">The command identifier.</param>
        /// <returns>The zero-based index of the button, or -1.</returns>
        public int CommandToIndex(int commandId) => ToolBarCtrl.CommandToIndex(commandId);

        /// <summary>Gets the command identifier of a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <returns>The command identifier, or <see cref="Separator"/> for a separator.</returns>
        public int GetItemID(int index) => ToolBarCtrl.GetCmdID(index);

        /// <summary>Gets the bounds of a button in the client coordinates of <see cref="ToolBarCtrl"/>.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <returns>The bounds, or an empty rectangle if the button is hidden.</returns>
        public Rectangle GetItemRect(int index) => ToolBarCtrl.GetItemRect(index);

        /// <summary>Gets the style of a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <returns>The style of the button.</returns>
        public WFCToolBarButtonStyle GetButtonStyle(int index) => ToolBarCtrl.GetButton(index).Style;

        /// <summary>Sets the style of a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <param name="style">The new style.</param>
        public void SetButtonStyle(int index, WFCToolBarButtonStyle style) =>
            ToolBarCtrl.SetButton(index, ToolBarCtrl.GetButton(index) with { Style = style });

        /// <summary>Sets the command, style, and image of a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <param name="commandId">The new command identifier.</param>
        /// <param name="style">The new style.</param>
        /// <param name="imageIndex">The new image index, or -1 for no image.</param>
        public void SetButtonInfo(int index, int commandId, WFCToolBarButtonStyle style, int imageIndex) =>
            ToolBarCtrl.SetButton(index, ToolBarCtrl.GetButton(index) with
            {
                CommandId = commandId,
                Style = style,
                ImageIndex = imageIndex
            });

        /// <summary>Gets the text of a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <returns>The text of the button.</returns>
        public string GetButtonText(int index) => ToolBarCtrl.GetButton(index).Text;

        /// <summary>Sets the text shown under the image of a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <param name="text">The new text.</param>
        public void SetButtonText(int index, string text) => ToolBarCtrl.SetItemText((ToolStripItem)ToolBarCtrl.Items[index], text);

        /// <summary>Sets the tooltip of a button.</summary>
        /// <param name="index">The zero-based index of the button.</param>
        /// <param name="text">The tooltip, or null to use the button's text.</param>
        public void SetButtonToolTip(int index, string? text) =>
            ToolBarCtrl.SetItemToolTip((ToolStripItem)ToolBarCtrl.Items[index], text);

        /// <summary>Docks the toolbar in a new row at a side of a container. The user can drag it to the other sides.</summary>
        /// <param name="container">The container that receives the toolbar.</param>
        /// <param name="side">The side to dock to.</param>
        /// <exception cref="ArgumentException"><paramref name="side"/> is not a single side.</exception>
        public void DockTo(ToolStripContainer container, DockStyle side = DockStyle.Top)
        {
            ArgumentNullException.ThrowIfNull(container);
            DockTo(side switch
            {
                DockStyle.Top => container.TopToolStripPanel,
                DockStyle.Bottom => container.BottomToolStripPanel,
                DockStyle.Left => container.LeftToolStripPanel,
                DockStyle.Right => container.RightToolStripPanel,
                _ => throw new ArgumentException("A toolbar can only be docked to a single side.", nameof(side))
            });
        }

        /// <summary>Docks the toolbar in a new row of a panel.</summary>
        /// <param name="panel">The panel that receives the toolbar.</param>
        public void DockTo(ToolStripPanel panel)
        {
            ArgumentNullException.ThrowIfNull(panel);
            ToolBarCtrl.Parent?.Controls.Remove(ToolBarCtrl);
            ToolBarCtrl.Dock = DockStyle.None;
            ToolBarCtrl.AutoSize = true;
            ToolBarCtrl.GripStyle = ToolStripGripStyle.Visible;
            ToolBarCtrl.LayoutStyle = ToolStripLayoutStyle.StackWithOverflow;
            panel.Join(ToolBarCtrl, panel.Rows.Length);
        }

        /// <summary>Raises <see cref="UpdateCommandUI"/> for each visible button that has a command.</summary>
        /// <remarks>This happens automatically when the application is idle.</remarks>
        public void UpdateCmdUI()
        {
            if (updating || (UpdateCommandUI is null && DockManager is null))
                return;

            updating = true;
            try
            {
                foreach (ToolStripItem item in ToolBarCtrl.Items.Cast<ToolStripItem>().ToArray())
                {
                    int index = ToolBarCtrl.Items.IndexOf(item);
                    if (index >= 0 && item.Available && ToolBarCtrl.GetCmdID(index) is var id && id != 0)
                    {
                        WFCToolBarUpdateEventArgs e = new(ToolBarCtrl, id, item);
                        if (DockManager is { } manager)
                            manager.RouteUpdate(this, e);
                        else
                            OnUpdateCommandUI(e);
                    }
                }
            }
            finally
            {
                updating = false;
            }
        }

        /// <summary>Raises the <see cref="Command"/> event.</summary>
        /// <param name="e">The event data.</param>
        protected virtual void OnCommand(WFCToolBarCommandEventArgs e) => Command?.Invoke(this, e);

        /// <summary>Raises the <see cref="UpdateCommandUI"/> event.</summary>
        /// <param name="e">The event data.</param>
        protected virtual void OnUpdateCommandUI(WFCToolBarUpdateEventArgs e) => UpdateCommandUI?.Invoke(this, e);

        internal bool HasCommandHandlers => Command is not null;

        internal void RaiseCommand(WFCToolBarCommandEventArgs e) => OnCommand(e);

        internal void RaiseUpdateCommandUI(WFCToolBarUpdateEventArgs e) => OnUpdateCommandUI(e);

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ToolBarCtrl.Dispose();
            base.Dispose(disposing);
        }

        private void Application_Idle(object? sender, EventArgs e)
        {
            if (ToolBarCtrl.Visible)
                UpdateCmdUI();
        }
    }
}
