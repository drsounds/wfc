// These controls are only created by WFC, never in the designer.
#pragma warning disable WFO1000

namespace DrSounds.WFC
{
    /// <summary>A floating window with a group of panes, like the MFC <c>CPaneFrameWnd</c> class.</summary>
    internal sealed class WFCPaneFrame : Form
    {
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int WM_NCLBUTTONDBLCLK = 0x00A3;
        private const int HTCAPTION = 2;

        private readonly WFCPaneManager manager;
        private bool releasing;

        public WFCPaneFrame(Form owner, WFCPaneManager manager, WFCPaneGroup group)
        {
            this.manager = manager;
            Group = group;
            Owner = owner;
            Font = owner.Font;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            MinimizeBox = false;
            MaximizeBox = false;
#if WINDOWS
            // The caption of the window shows the title, and dragging it docks the panes.
            group.ShowCaption = false;
#else
            // The caption of the window cannot start a drag to a side of the frame here, so the group keeps its own.
            group.ShowCaption = true;
#endif
            group.Dock = DockStyle.Fill;
            Controls.Add(group);
#if WINDOWS
            WFCPopupMenu.Attach(this);
#endif
            group.Visible = true;
            UpdateFrame();
        }

        public WFCPaneGroup Group { get; }

        protected override bool ShowWithoutActivation => true;

        protected override void OnLoad(EventArgs e)
        {
            WFCVisualStyle.ApplyToWindow(this);
            base.OnLoad(e);
        }

        /// <summary>Shows or hides the window once its owner is visible.</summary>
        public void ShowFrame(bool show)
        {
            if (show && Owner is { Visible: true })
                Show();
            else if (!show)
                Hide();
        }

        /// <summary>Shows the title of the active pane, and hides the window while it has no visible pane.</summary>
        public void UpdateFrame()
        {
            Text = Group.ActivePane?.Text ?? string.Empty;
            ControlBox = Group.Panes.Any(pane => pane.CanClose);
            ShowFrame(Group.HasVisiblePanes);
        }

        /// <summary>Closes the window but keeps the group.</summary>
        public void Release()
        {
            releasing = true;
            Controls.Remove(Group);
            Group.ShowCaption = true;
            Dispose();
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);
            if (!releasing && Visible)
                Group.FloatBounds = Bounds;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!releasing && Visible)
                Group.FloatBounds = Bounds;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.CloseReason != CloseReason.UserClosing)
                return;
            e.Cancel = true;
            foreach (WFCDockablePane pane in Group.VisiblePanes.Where(pane => pane.CanClose).ToArray())
                pane.OnPressCloseButton();
        }

        /// <summary>Lets the frame handle its shortcuts and accelerators while a floating pane has the focus.</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData) =>
            manager.ExecuteShortcut(keyData) || base.ProcessCmdKey(ref msg, keyData);

#if WINDOWS
        protected override void WndProc(ref Message m)
        {
            if (m.WParam == HTCAPTION && m.Msg == WM_NCLBUTTONDOWN)
            {
                Activate();
                Group.FocusActivePane();
                manager.StartDrag(Group, null, Cursor.Position);
                return;
            }
            if (m.WParam == HTCAPTION && m.Msg == WM_NCLBUTTONDBLCLK)
            {
                manager.ToggleDocking(Group);
                return;
            }
            base.WndProc(ref m);
        }
#endif
    }
}
