using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace DrSounds.WFC
{
    /// <summary>
    /// A window with a caption that the user can dock at a side of a <see cref="WFCFrame"/>, float, combine with other
    /// panes in tabs, and hide automatically, like the MFC <c>CDockablePane</c> class.
    /// </summary>
    /// <remarks>
    /// Derive from this class and design its controls, or add controls to <see cref="Control.Controls"/> of an
    /// instance. Then dock it with <see cref="WFCFrame.DockPane(WFCDockablePane, DockStyle)"/>, or place it on the
    /// frame in the designer. Give it a stable <see cref="Control.Name"/>, which identifies it in the saved layout. While
    /// the focus is in the pane, the pane is the first object on the command route, and the edit commands act on its
    /// focused text box.
    /// </remarks>
#if WINDOWS
    [Designer("System.Windows.Forms.Design.ParentControlDesigner, System.Design", typeof(System.ComponentModel.Design.IDesigner))]
#endif
    [DefaultProperty(nameof(Text))]
    public class WFCDockablePane : UserControl, IWFCCommandTarget
    {
        private WFCDockSides allowedSides = WFCDockSides.Any;
        private bool canFloat = true;
        private bool canClose = true;
        private bool canAutoHide = true;
        private Image? image;

        /// <summary>Initializes a pane.</summary>
        public WFCDockablePane()
        {
            BackColor = SystemColors.Window;
        }

        /// <summary>Gets or sets the title, which the caption and the tab of the pane show.</summary>
        [Browsable(true)]
        [EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        [Category("WFC")]
        [Description("The title, which the caption and the tab of the pane show.")]
        [AllowNull]
        public override string Text
        {
            get => base.Text;
            set
            {
                base.Text = value ?? string.Empty;
                Group?.PaneChanged();
            }
        }

        /// <summary>Gets or sets the sides of the frame where the user can dock the pane, like <c>EnableDocking</c>.</summary>
        /// <remarks>The application can still dock the pane at any side.</remarks>
        [Category("WFC")]
        [Description("The sides of the frame where the user can dock the pane.")]
        [DefaultValue(WFCDockSides.Any)]
        public WFCDockSides AllowedSides
        {
            get => allowedSides;
            set => allowedSides = value & WFCDockSides.Any;
        }

        /// <summary>Gets or sets whether the user can float the pane, unlike the <c>AFX_CBRS_FLOAT</c> style.</summary>
        [Category("WFC")]
        [Description("Whether the user can float the pane.")]
        [DefaultValue(true)]
        public bool CanFloat
        {
            get => canFloat;
            set => canFloat = value;
        }

        /// <summary>Gets or sets whether the caption has a button that hides the pane, like <c>AFX_CBRS_CLOSE</c>.</summary>
        [Category("WFC")]
        [Description("Whether the caption has a button that hides the pane.")]
        [DefaultValue(true)]
        public bool CanClose
        {
            get => canClose;
            set
            {
                canClose = value;
                Group?.PaneChanged();
            }
        }

        /// <summary>
        /// Gets or sets whether the caption has a button that hides the docked pane at the side of the frame, like
        /// <c>AFX_CBRS_AUTOHIDE</c>.
        /// </summary>
        [Category("WFC")]
        [Description("Whether the caption has a button that hides the docked pane at the side of the frame.")]
        [DefaultValue(true)]
        public bool CanAutoHide
        {
            get => canAutoHide;
            set
            {
                canAutoHide = value;
                Group?.PaneChanged();
            }
        }

        /// <summary>Gets or sets a small image for the tab of the pane, or null for none.</summary>
        [Category("WFC")]
        [Description("A small image for the tab of the pane.")]
        [DefaultValue(null)]
        public Image? Image
        {
            get => image;
            set
            {
                image = value;
                Group?.PaneChanged();
            }
        }

        /// <summary>Gets whether the application or the user shows the pane, like <c>CBasePane::IsVisible</c>.</summary>
        /// <remarks>
        /// Unlike <see cref="Control.Visible"/>, this is also true while another tab or the side of the frame hides it.
        /// </remarks>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsPaneVisible { get; internal set; } = true;

        /// <summary>Gets whether the pane is in a floating window.</summary>
        [Browsable(false)]
        public bool IsFloating => Group?.FloatingFrame is not null;

        /// <summary>Gets whether the pane hides at the side of the frame when it is not in use, like <c>IsAutoHideMode</c>.</summary>
        [Browsable(false)]
        public bool IsAutoHidden => Group is { AutoHide: true, PaneSite: not null };

        /// <summary>
        /// Gets the side of the frame where the pane is docked or hidden automatically, or <see cref="DockStyle.None"/>
        /// while it floats or is not in a frame.
        /// </summary>
        [Browsable(false)]
        public DockStyle DockSide => Group?.PaneSite?.Dock ?? DockStyle.None;

        /// <summary>Gets the panes that share tabs with this pane, including this pane.</summary>
        [Browsable(false)]
        public IReadOnlyList<WFCDockablePane> TabbedPanes => Group?.Panes ?? [this];

        /// <summary>
        /// Gets the commands that this pane handles, like the message map of an MFC class. They are offered while the
        /// focus is in the pane.
        /// </summary>
        [Browsable(false)]
        protected WFCCommandMap CommandMap { get; } = new();

        /// <summary>Gets or sets the group of tabs that shows the pane.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal WFCPaneGroup? Group { get; set; }

        /// <summary>Gets or sets the manager of the frame that the pane belongs to.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal WFCPaneManager? Manager { get; set; }

        /// <summary>Gets or sets the name that identifies the pane in the saved layout.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal string StateName { get; set; } = string.Empty;

        /// <summary>Gets or sets the size that the pane had before it was docked, in device pixels.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal Size DockSize { get; set; }

        /// <summary>Gets the visibility that was set, also while the frame is not visible yet.</summary>
        internal bool VisibleRequested { get; private set; } = true;

        /// <inheritdoc/>
        protected override Size DefaultSize => new(200, 200);

        /// <inheritdoc/>
        protected override void SetVisibleCore(bool value)
        {
            VisibleRequested = value;
            base.SetVisibleCore(value);
        }

        /// <summary>Shows or hides the pane, like <c>CBasePane::ShowPane</c>.</summary>
        /// <param name="show">Whether to show the pane.</param>
        /// <param name="activate">Whether to select its tab, open it if it hides at the side, and give it the focus.</param>
        public void ShowPane(bool show, bool activate = false)
        {
            if (Manager is { } manager)
                manager.Show(this, show, activate);
            else
                IsPaneVisible = show;
        }

        /// <summary>
        /// Lets the docked pane hide at the side of the frame when it is not in use, or docks it again, like
        /// <c>CDockablePane::SetAutoHideMode</c>. This applies to all panes in its tabs.
        /// </summary>
        /// <param name="autoHide">Whether the pane hides automatically.</param>
        /// <exception cref="InvalidOperationException">The pane is not docked in a frame.</exception>
        public void SetAutoHideMode(bool autoHide)
        {
            if (Manager is not { } manager || Group?.PaneSite is null)
                throw new InvalidOperationException("Only a docked pane can hide automatically.");
            manager.SetAutoHide(Group, autoHide);
        }

        /// <summary>
        /// Called when the user clicks the close button of the caption, like <c>CDockablePane::OnPressCloseButton</c>.
        /// The base implementation hides the pane.
        /// </summary>
        protected internal virtual void OnPressCloseButton() => ShowPane(false);

        /// <summary>
        /// Offers a command to this pane while the focus is in it. The base implementation offers it to
        /// <see cref="CommandMap"/>, and then lets a focused text box handle the edit commands.
        /// </summary>
        /// <param name="message">The command, or a question about it.</param>
        /// <returns>Whether the message was handled, which ends the route.</returns>
        public virtual bool OnCmdMsg(WFCCommandMessage message)
        {
            ArgumentNullException.ThrowIfNull(message);
            return CommandMap.Dispatch(message) || DispatchTextEdit(message);
        }

        private bool DispatchTextEdit(WFCCommandMessage message)
        {
            Control? control = ActiveControl;
            while (control is ContainerControl { ActiveControl: { } inner })
                control = inner;
            if (control is not TextBoxBase textBox)
                return false;

            bool secret = textBox is TextBox { UseSystemPasswordChar: true };
            (bool enabled, Action execute) = message.CommandId switch
            {
                WFCCommandId.EditUndo => (textBox.CanUndo, textBox.Undo),
                WFCCommandId.EditRedo => (textBox is RichTextBox { CanRedo: true }, () => (textBox as RichTextBox)?.Redo()),
                WFCCommandId.EditCut => (!textBox.ReadOnly && textBox.SelectionLength > 0 && !secret, textBox.Cut),
                WFCCommandId.EditCopy => (textBox.SelectionLength > 0 && !secret, textBox.Copy),
                WFCCommandId.EditPaste => (!textBox.ReadOnly && WFCFormView.ClipboardHasText, textBox.Paste),
                _ => ((bool, Action)?)null
            } ?? default;
            if (execute is null)
                return false;

            switch (message.Kind)
            {
                case WFCCommandMessageKind.Command when enabled:
                    execute();
                    break;
                case WFCCommandMessageKind.UpdateCommandUI:
                    message.CmdUI?.Enable(enabled);
                    break;
            }
            return true;
        }
    }
}
