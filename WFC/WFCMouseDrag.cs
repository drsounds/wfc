namespace DrSounds.WFC
{
    /// <summary>Follows the pointer from a pressed left button until it is released or the drag is cancelled.</summary>
    internal sealed class WFCMouseDrag : IMessageFilter
    {
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONUP = 0x0202;

        private readonly Control owner;
        private readonly Action<Point> move;
        private readonly Action<bool> end;
        private readonly Point origin = Cursor.Position;
        private bool moved;
        private bool ended;

        private WFCMouseDrag(Control owner, Action<Point> move, Action<bool> end)
        {
            this.owner = owner;
            this.move = move;
            this.end = end;
        }

        /// <summary>Starts to follow the pointer.</summary>
        /// <param name="owner">A control that captures the mouse. It must keep its window during the drag.</param>
        /// <param name="move">Receives screen positions once the pointer has moved far enough to be a drag.</param>
        /// <param name="end">Is called once after a drag that moved: true if the button was released, false if cancelled.</param>
        public static void Start(Control owner, Action<Point> move, Action<bool> end)
        {
            WFCMouseDrag drag = new(owner, move, end);
            owner.Capture = true;
            owner.MouseCaptureChanged += drag.Owner_MouseCaptureChanged;
            Application.AddMessageFilter(drag);
        }

        public bool PreFilterMessage(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_MOUSEMOVE:
                    Point position = Cursor.Position;
                    Size threshold = SystemInformation.DragSize;
                    if (!moved && Math.Abs(position.X - origin.X) < threshold.Width &&
                        Math.Abs(position.Y - origin.Y) < threshold.Height)
                        return true;
                    moved = true;
                    move(position);
                    return true;
                case WM_LBUTTONUP:
                    End(true);
                    return false;
                case WM_KEYDOWN when (Keys)(int)m.WParam == Keys.Escape:
                    End(false);
                    return true;
                default:
                    return false;
            }
        }

        private void Owner_MouseCaptureChanged(object? sender, EventArgs e)
        {
            if (!owner.Capture)
                End(false);
        }

        private void End(bool completed)
        {
            if (ended)
                return;
            ended = true;
            Application.RemoveMessageFilter(this);
            owner.MouseCaptureChanged -= Owner_MouseCaptureChanged;
            owner.Capture = false;
            if (moved)
                end(completed);
        }
    }
}
