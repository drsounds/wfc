#if WINDOWS
using System.Runtime.InteropServices;
#endif
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>Tests the title bar and the borders with the colors of the theme.</summary>
    [STATestClass]
    public class ThemedFrameTests
    {
        private sealed class App : WFCApp
        {
            public App() => SaveToolBars = false;

            public override bool InitInstance() => true;
        }

        private static readonly WFCVisualManager Black = new WFCVisualManagerOffice2007(WFCOffice2007Style.ObsidianBlack);

        [TestCleanup]
        public void Cleanup()
        {
            WFCVisualManager.SetSkin(null);
            WFCVisualManager.SetDefaultManager(null);
        }

        private static WFCFrame Show(bool themed)
        {
            WFCFrame frame = new() { App = new App(), ClientSize = new Size(700, 400), UseThemedFrame = themed };
            frame.Show();
            Application.DoEvents();
            return frame;
        }

        [TestMethod]
        public void FrameColorsFollowTheMenuBarAndTheSkin()
        {
            WFCVisualManager.SetDefaultManager(Black);
            WFCColorTable colors = WFCVisualManager.GetInstance().ColorTable;
            Assert.AreEqual(colors.MenuStripGradientBegin, colors.FrameGradientBegin);
            Assert.AreEqual(colors.MenuStripText, colors.FrameText);

            WFCVisualManager.SetSkin(new WFCSkin(tint: Color.Crimson));
            colors = WFCVisualManager.GetInstance().ColorTable;
            Assert.AreEqual(Color.Crimson.ToArgb(), colors.FrameGradientBegin.ToArgb());
            Assert.AreEqual(colors.MenuStripGradientEnd, colors.FrameGradientEnd);
            Assert.AreEqual(colors.MenuStripText, colors.FrameText);
            Assert.AreNotEqual(colors.FrameGradientEnd.ToArgb(), colors.FrameBorder.ToArgb());
        }

#if WINDOWS
        [DllImport("user32.dll")]
        private static extern int GetWindowRgnBox(nint window, out Rectangle bounds);

        [DllImport("user32.dll")]
        private static extern nint SendMessageW(nint window, int message, nint wParam, nint lParam);

        private const int WM_SYSCOMMAND = 0x0112;
        private const int WM_NCHITTEST = 0x0084;
        private const int ComplexRegion = 3;

        private static bool HasRegion(Form form) => GetWindowRgnBox(form.Handle, out _) != 0;

        /// <summary>Gets a pixel from the top left corner of the window.</summary>
        private static Color GetPixel(Form form, int x, int y)
        {
            using Bitmap bitmap = new(form.Width, form.Height);
            form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
            return Color.FromArgb(bitmap.GetPixel(x, y).ToArgb());
        }

        private static int HitTest(Form form, int x, int y) =>
            (int)SendMessageW(form.Handle, WM_NCHITTEST, 0, (form.Top + y) << 16 | (form.Left + x) & 0xFFFF);

        [TestMethod]
        public void FrameOfWindowsStaysByDefault()
        {
            using WFCFrame frame = Show(themed: false);
            WFCVisualManager.SetDefaultManager(Black);
            Assert.IsFalse(frame.UseThemedFrame);
            Assert.IsFalse(HasRegion(frame));
        }

        [TestMethod]
        public void ThemeColorsTheTitleBarAndTheBorders()
        {
            using WFCFrame frame = Show(themed: true);
            Size size = frame.Size;
            Size clientSize = frame.ClientSize;
            Assert.IsFalse(HasRegion(frame), "The default look has the frame of Windows.");

            WFCVisualManager.SetDefaultManager(Black);
            int color = Color.FromArgb(0x53, 0x53, 0x53).ToArgb();
            Assert.AreEqual(ComplexRegion, GetWindowRgnBox(frame.Handle, out _));
            Assert.AreEqual(color, GetPixel(frame, frame.Width / 2, 5).ToArgb());
            Assert.AreEqual(color, GetPixel(frame, 3, frame.Height / 2).ToArgb());
            Assert.AreEqual(color, GetPixel(frame, frame.Width / 2, frame.Height - 3).ToArgb());
            Assert.AreNotEqual(color, GetPixel(frame, 0, frame.Height / 2).ToArgb(), "There is no outer line.");
            Assert.AreEqual(size, frame.Size);
            Assert.AreEqual(clientSize, frame.ClientSize);

            WFCVisualManager.SetSkin(new WFCSkin(tint: Color.Crimson));
            Assert.AreEqual(Color.Crimson.ToArgb(), GetPixel(frame, 3, frame.Height / 2).ToArgb());

            frame.UseThemedFrame = false;
            Assert.IsFalse(HasRegion(frame));
            Assert.AreEqual(clientSize, frame.ClientSize);
        }

        [TestMethod]
        public void MouseFindsTheButtonsAndTheBorders()
        {
            WFCVisualManager.SetDefaultManager(Black);
            using WFCFrame frame = Show(themed: true);
            frame.Location = new Point(40, 40);
            int right = frame.Width - (frame.Width - frame.ClientSize.Width) / 2;
            int button = frame.LogicalToDeviceUnits(30);
            Assert.AreEqual(20, HitTest(frame, right - button / 2, 15), "Close");
            Assert.AreEqual(9, HitTest(frame, right - button * 3 / 2, 15), "Maximize");
            Assert.AreEqual(8, HitTest(frame, right - button * 5 / 2, 15), "Minimize");
            Assert.AreEqual(2, HitTest(frame, frame.Width / 2, 15), "Title bar");
            Assert.AreEqual(12, HitTest(frame, frame.Width / 2, 1), "Top");
            Assert.AreEqual(10, HitTest(frame, 1, frame.Height / 2), "Left");
            Assert.AreEqual(17, HitTest(frame, frame.Width - 2, frame.Height - 2), "Bottom right");
            Assert.AreEqual(1, HitTest(frame, frame.Width / 2, frame.Height / 2), "Client area");
        }

        [TestMethod]
        public void CornersAreSquareWhileTheWindowIsMaximized()
        {
            WFCVisualManager.SetDefaultManager(Black);
            using WFCFrame frame = Show(themed: true);
            SendMessageW(frame.Handle, WM_SYSCOMMAND, 0xF030, 0);
            Assert.AreEqual(FormWindowState.Maximized, frame.WindowState);
            Assert.AreEqual(2, GetWindowRgnBox(frame.Handle, out _));
            SendMessageW(frame.Handle, WM_SYSCOMMAND, 0xF120, 0);
            Assert.AreEqual(ComplexRegion, GetWindowRgnBox(frame.Handle, out _));
        }

        [TestMethod]
        public void NewWindowHandleKeepsTheFrame()
        {
            WFCVisualManager.SetDefaultManager(Black);
            using WFCFrame frame = Show(themed: true);
            frame.ShowInTaskbar = false;
            Application.DoEvents();
            Assert.AreEqual(ComplexRegion, GetWindowRgnBox(frame.Handle, out _));
        }
#else
        [TestMethod]
        public void ThemeColorsTheTitleBarAndRestoresIt()
        {
            using WFCFrame frame = Show(themed: true);
            Color? original = frame.TitleBar.Style.BackgroundColor;
            WFCVisualManager.SetDefaultManager(Black);
            Assert.AreEqual(Color.FromArgb(0x53, 0x53, 0x53).ToArgb(), frame.TitleBar.Style.BackgroundColor!.Value.ToArgb());
            frame.UseThemedFrame = false;
            Assert.AreEqual(original, frame.TitleBar.Style.BackgroundColor);
        }
#endif
    }
}
