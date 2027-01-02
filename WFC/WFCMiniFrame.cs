namespace DrSounds.WFC
{
    /// <summary>A floating window with one bar, like the MFC <c>CMiniDockFrameWnd</c> class.</summary>
    internal sealed class WFCMiniFrame : Form
    {
        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int WM_NCLBUTTONDBLCLK = 0x00A3;
        private const int HTCAPTION = 2;
        private const int MA_NOACTIVATE = 3;

        private readonly WFCReBarBand band;
        private readonly Action<WFCReBarBand, Point> captionPressed;
        private readonly Action<WFCReBarBand> captionDoubleClicked;
        private Size fittedSize;
        private bool fitting;

        public WFCMiniFrame(Form owner, WFCReBarBand band, string title,
            Action<WFCReBarBand, Point> captionPressed, Action<WFCReBarBand> captionDoubleClicked)
        {
            this.band = band;
            this.captionPressed = captionPressed;
            this.captionDoubleClicked = captionDoubleClicked;
            Owner = owner;
            Text = title;
            Font = owner.Font;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            if (band.Child is WFCToolBarCtrl toolBarCtrl)
            {
                toolBarCtrl.PrepareForBand(ToolStripLayoutStyle.Flow);
                toolBarCtrl.SetGridLimit(0);
            }
            else
                band.Child.Dock = DockStyle.None;
#if !WINDOWS
            MinimizeBox = false;
            MaximizeBox = false;
            // The caption cannot start a drag to a side of the frame here, so the toolbar keeps a grip for it.
            if (band.Child is WFCToolBarCtrl floating)
                floating.GripStyle = ToolStripGripStyle.Visible;
#endif
            Controls.Add(band.Child);
#if WINDOWS
            WFCPopupMenu.Attach(this);
#endif
            band.Child.Visible = true;
            band.Child.Layout += Child_Layout;
        }

        protected override bool ShowWithoutActivation => true;

        protected override void OnLoad(EventArgs e)
        {
            WFCVisualStyle.ApplyToWindow(this);
            base.OnLoad(e);
        }

        /// <summary>Starts to drag the window by an empty part of its toolbar.</summary>
        public void StartDrag(Point screenPoint) => captionPressed(band, screenPoint);

        /// <summary>Shows or hides the window once its owner is visible.</summary>
        public void ShowBar(bool show)
        {
            if (show && Owner is { Visible: true })
                Show();
            else if (!show)
                Hide();
        }

        /// <summary>Sizes the window to its bar.</summary>
        /// <param name="width">The available client width, or zero to show the bar in one row.</param>
        public void Fit(int width)
        {
            fitting = true;
            Size size = band.Child is WFCToolBarCtrl toolBarCtrl
                ? toolBarCtrl.GetBandSize(width)
                : new Size(width > 0 ? width : band.InitialChildSize.Width, band.InitialChildSize.Height);
            fittedSize = size;
            ClientSize = size;
            PlaceChild();
            fitting = false;
        }

        /// <summary>Closes the window but keeps the bar.</summary>
        public void Release()
        {
            band.Child.Layout -= Child_Layout;
            Controls.Remove(band.Child);
            Dispose();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!fitting)
                PlaceChild();
        }

        private void PlaceChild()
        {
            Rectangle bounds = ClientRectangle;
            // Windows does not make a window as narrow as two columns, which must not become three.
            if (band.Child is WFCToolBarCtrl { GridColumns: > 0 } toolBarCtrl)
                bounds = new Rectangle(Math.Max(0, (bounds.Width - fittedSize.Width) / 2), 0, fittedSize.Width, fittedSize.Height);
            band.Child.Bounds = bounds;
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            Fit(ClientSize.Width);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.CloseReason != CloseReason.UserClosing)
                return;
            e.Cancel = true;
            band.Visible = false;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.WParam == HTCAPTION && m.Msg == WM_NCLBUTTONDOWN)
            {
                captionPressed(band, Cursor.Position);
                return;
            }
            if (m.WParam == HTCAPTION && m.Msg == WM_NCLBUTTONDBLCLK)
            {
                captionDoubleClicked(band);
                return;
            }
            base.WndProc(ref m);
            if (m.Msg == WM_MOUSEACTIVATE && band.ToolBar is not null)
                m.Result = MA_NOACTIVATE;
        }

        private void Child_Layout(object? sender, LayoutEventArgs e)
        {
            // Refit when buttons change, but not while the user resizes the window.
            if (!fitting && band.Child is WFCToolBarCtrl toolBarCtrl && !Capture &&
                toolBarCtrl.GetBandSize(fittedSize.Width) != fittedSize && toolBarCtrl.Size == fittedSize)
                Fit(0);
        }
    }
}
