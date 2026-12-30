namespace DrSounds.WFC.Example
{
    /// <summary>
    /// The view of the walkthrough "Adding Animation to an MFC Project" in the documentation of Visual Studio, translated
    /// to C#. Click the view to grow or shrink the rectangle.
    /// </summary>
    public class AnimationView : WFCView
    {
        private const int AnimationGroup = 0;
        private const int InfoAreaHeight = 40;

        private readonly WFCAnimationController animationController = new();
        private readonly WFCAnimationColor animationColor = new(Color.White, AnimationGroup);
        private readonly WFCAnimationRect animationRect = new(Rectangle.Empty, AnimationGroup);
        private bool currentDirection = true;

        public AnimationView()
        {
            DoubleBuffered = true;
            BackColor = SystemColors.Window;
            ForeColor = SystemColors.WindowText;
            animationController.SetRelatedWnd(this);
            animationController.EnableAnimationTimerEventHandler();
            animationController.AddAnimationObject(animationColor);
            animationController.AddAnimationObject(animationRect);
        }

        public override void OnInitialUpdate() => Animate(true);

        private void Animate(bool direction)
        {
            const double Duration = 3;
            const double Speed = 35;
            currentDirection = direction;

            double finalColor = direction ? 50 : 255;
            WFCLinearTransitionFromSpeed blueTransition = new(Speed, finalColor);
            animationColor.AddTransition(
                new WFCLinearTransition(Duration, finalColor),
                new WFCSmoothStopTransition(Duration, finalColor),
                blueTransition);

            Rectangle area = AnimationArea;
            Point center = new(area.Left + area.Width / 2, area.Top + area.Height / 2);
            Rectangle final = direction ? area : new Rectangle(center, Size.Empty);
            WFCBaseTransition[] sides =
            [
                new WFCLinearTransition(Duration, final.Left),
                new WFCLinearTransition(Duration, final.Top),
                new WFCLinearTransition(Duration, final.Right),
                new WFCLinearTransition(Duration, final.Bottom)
            ];
            animationRect.AddTransition(sides[0], sides[1], sides[2], sides[3]);

            // The rectangle arrives together with the blue part of the color.
            WFCBaseKeyFrame start = WFCAnimationController.GetKeyframeStoryboardStart();
            WFCKeyFrame end = animationController.CreateKeyframe(AnimationGroup, blueTransition);
            foreach (WFCBaseTransition side in sides)
                side.SetKeyframes(start, end);

            animationController.AnimateGroup(AnimationGroup);
        }

        private Rectangle AnimationArea =>
            Rectangle.FromLTRB(0, InfoAreaHeight, ClientSize.Width, Math.Max(InfoAreaHeight, ClientSize.Height));

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Color color = animationColor.Value;
            using SolidBrush textBrush = new(ForeColor);
            e.Graphics.DrawString($"Fill color: {color.R}; {color.G}; {color.B}. Click to animate.", Font, textBrush, 8, 12);
            Rectangle rectangle = animationRect.Value;
            if (rectangle.Width <= 1 || rectangle.Height <= 1)
                return;
            using SolidBrush brush = new(color);
            using Pen pen = new(ForeColor);
            e.Graphics.FillRectangle(brush, rectangle);
            e.Graphics.DrawRectangle(pen, rectangle.X, rectangle.Y, rectangle.Width - 1, rectangle.Height - 1);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
                Animate(!currentDirection);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Rectangle area = AnimationArea;
            Size size = animationRect.Value.Size;
            animationRect.DefaultValue = new Rectangle(area.Left + (area.Width - size.Width) / 2,
                area.Top + (area.Height - size.Height) / 2, size.Width, size.Height);
            if (animationController.IsAnimationInProgress)
                Animate(currentDirection);
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                animationController.Dispose();
            base.Dispose(disposing);
        }
    }
}
