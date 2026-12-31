using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>Tests the visual managers.</summary>
    [STATestClass]
    public class VisualManagerTests
    {
        private sealed class App : WFCApp
        {
            public App() => SaveToolBars = false;

            public override bool InitInstance() => true;
        }

        private sealed class Frame : WFCFrame
        {
            public int Changes { get; private set; }

            protected override void OnChangeVisualManager() => Changes++;
        }

        private sealed class Pane : WFCDockablePane
        {
            public Pane(string name)
            {
                Name = name;
                Text = name;
            }
        }

        private sealed class RedColors : WFCColorTable
        {
            public override Color ToolStripPanelGradientBegin => Color.Red;
            public override Color ToolStripPanelGradientEnd => Color.Red;
        }

        private sealed class RedManager : WFCVisualManager
        {
            protected override WFCColorTable CreateColorTable() => new RedColors();
        }

        private static IEnumerable<WFCVisualManager> Managers =>
        [
            new WFCVisualManagerWindows(),
            new WFCVisualManagerWindows7(),
            new WFCVisualManagerVS2005(),
            new WFCVisualManagerVS2008(),
            new WFCVisualManagerVS2010(),
            new WFCVisualManagerVS2012(),
            .. Enum.GetValues<WFCOffice2003Style>().Select(style => new WFCVisualManagerOffice2003(style)),
            .. Enum.GetValues<WFCOffice2007Style>().Select(style => new WFCVisualManagerOffice2007(style)),
            .. Enum.GetValues<WFCOffice2010Style>().Select(style => new WFCVisualManagerOffice2010(style))
        ];

        [TestCleanup]
        public void Cleanup() => WFCVisualManager.SetDefaultManager(null);

        private static Frame Show()
        {
            Frame frame = new() { App = new App(), ClientSize = new Size(700, 400) };
            WFCStatusBar statusBar = new();
            statusBar.SetIndicators(null, WFCCommand.IndicatorCaps);
            frame.Controls.Add(statusBar);
            Pane first = new("First");
            frame.DockPane(first);
            frame.AttachPane(new Pane("Second"), first);
            Pane hidden = new("Hidden");
            frame.DockPane(hidden, DockStyle.Bottom);
            hidden.SetAutoHideMode(true);
            frame.Show();
            Application.DoEvents();
            return frame;
        }

        [TestMethod]
        public void DefaultManagerKeepsTheRendererOfWindowsForms()
        {
            Assert.AreEqual(typeof(WFCVisualManager), WFCVisualManager.GetInstance().GetType());
            Assert.IsNull(WFCVisualManager.GetInstance().Renderer);
        }

        [TestMethod]
        public void VisualStudioManagersHaveDistinctPalettes()
        {
            Assert.AreEqual(Color.FromArgb(0xDC, 0xE8, 0xF4).ToArgb(),
                new WFCVisualManagerVS2008().ColorTable.MenuStripGradientBegin.ToArgb());
            Assert.AreEqual(Color.FromArgb(0xD5, 0xDC, 0xE5).ToArgb(),
                new WFCVisualManagerVS2010().ColorTable.MenuStripGradientBegin.ToArgb());
            Assert.AreEqual(Color.FromArgb(0xF2, 0xF2, 0xF2).ToArgb(),
                new WFCVisualManagerVS2012().ColorTable.MenuStripGradientBegin.ToArgb());
        }

        [TestMethod]
        public void ManagersReplaceAndRestoreTheRenderer()
        {
            using Frame frame = Show();
            ToolStripRenderer? original = ToolStripManager.Renderer;
            int changes = 0;
            foreach (WFCVisualManager manager in Managers)
            {
                WFCVisualManager.SetDefaultManager(manager);
                Assert.AreSame(manager, WFCVisualManager.GetInstance());
                Assert.AreSame(manager.Renderer, ToolStripManager.Renderer);
                Assert.AreEqual(++changes, frame.Changes);
#if WINDOWS
                Assert.AreSame(manager.Renderer, frame.StandardToolBar.ToolBarCtrl.Renderer);
                Assert.AreSame(manager.Renderer, frame.MainMenuStrip!.Renderer);
                Assert.AreSame(manager.Renderer, frame.StatusBar!.Renderer);
#endif
            }

            WFCVisualManager.SetDefaultManager(null);
            Assert.AreSame(original, ToolStripManager.Renderer);
#if WINDOWS
            Assert.AreEqual(ToolStripRenderMode.System, frame.StatusBar!.RenderMode);
#endif
        }

        [TestMethod]
        public void RendererOfTheApplicationStays()
        {
            ToolStripRenderer? original = ToolStripManager.Renderer;
            try
            {
                WFCVisualManager.SetDefaultManager<WFCVisualManagerOffice2003>();
                ToolStripProfessionalRenderer own = new();
                ToolStripManager.Renderer = own;
                WFCVisualManager.SetDefaultManager(null);
                Assert.AreSame(own, ToolStripManager.Renderer);

                // And comes back after another manager.
                WFCVisualManager.SetDefaultManager<WFCVisualManagerVS2005>();
                WFCVisualManager.SetDefaultManager(null);
                Assert.AreSame(own, ToolStripManager.Renderer);
            }
            finally
            {
                ToolStripManager.Renderer = original!;
            }
        }

        [TestMethod]
        public void ManagersDrawEveryPart()
        {
            using Frame frame = Show();
            foreach (WFCVisualManager manager in Managers.Append(new WFCVisualManager()))
            {
                WFCVisualManager.SetDefaultManager(manager);
                using Bitmap bitmap = new(120, 40);
                using Graphics graphics = Graphics.FromImage(bitmap);
                Rectangle bounds = new(0, 0, 120, 40);
                manager.OnFillBarBackground(graphics, frame.GetReBar(DockStyle.Top), bounds);
                manager.OnDrawBarGripper(graphics, frame.GetReBar(DockStyle.Top), bounds, true);
                manager.OnFillPaneBackground(graphics, bounds);
                foreach (bool state in new[] { false, true })
                {
                    AssertReadable(manager, manager.OnDrawPaneCaption(graphics, bounds, state), bitmap);
                    AssertReadable(manager, manager.OnDrawAutoHideButton(graphics, bounds, state), bitmap);
                    AssertReadable(manager, manager.OnDrawCaptionButton(graphics, bounds, state), bitmap);
                    manager.OnFillPaneBackground(graphics, bounds);
                    AssertReadable(manager, manager.OnDrawTab(graphics, bounds, state), bitmap);
                }
            }
        }

        /// <summary>Checks that text is not nearly as light as what it is drawn on.</summary>
        private static void AssertReadable(WFCVisualManager manager, Color text, Bitmap bitmap)
        {
            // The colors of Windows are not ours to choose.
            if (manager.Renderer is not WFCToolStripRenderer)
                return;
            float contrast = Math.Abs(text.GetBrightness() - bitmap.GetPixel(60, 20).GetBrightness());
            Assert.IsTrue(contrast > 0.25f, $"{manager.GetType().Name}: {text} on {bitmap.GetPixel(60, 20)}");
        }

        [TestMethod]
        public void OwnColorTableIsEnoughForATheme()
        {
            using Frame frame = Show();
            WFCVisualManager.SetDefaultManager<RedManager>();
            Assert.IsInstanceOfType<WFCToolStripRenderer>(ToolStripManager.Renderer);
            WFCReBar reBar = frame.GetReBar(DockStyle.Top);
            using Bitmap bitmap = new(20, 20);
            using Graphics graphics = Graphics.FromImage(bitmap);
            WFCVisualManager.GetInstance().OnFillBarBackground(graphics, reBar, new Rectangle(0, 0, 20, 20));
            Assert.AreEqual(Color.Red.ToArgb(), bitmap.GetPixel(10, 10).ToArgb());
        }

#if WINDOWS
        [TestMethod]
        public void MenusAndButtonsAreDrawnWithTheColorsOfTheTheme()
        {
            using MenuStrip menu = new();
            ToolStripMenuItem file = new("File");
            menu.Items.Add(file);
            using WFCToolBarCtrl toolBar = new();
            ToolStripButton button = new() { Text = "Bold", Checked = true, DisplayStyle = ToolStripItemDisplayStyle.Text };
            toolBar.Items.Add(button);
            // The items only have a size once their window is shown.
            using Form form = new() { ClientSize = new Size(200, 100) };
            form.Controls.Add(toolBar);
            form.Controls.Add(menu);
            WFCVisualManager.SetDefaultManager(new WFCVisualManagerOffice2007(WFCOffice2007Style.ObsidianBlack));
            form.Show();
            Application.DoEvents();
            using Bitmap bitmap = new(400, 60);

            menu.DrawToBitmap(bitmap, new Rectangle(Point.Empty, menu.Size));
            Assert.AreEqual(Color.FromArgb(0x53, 0x53, 0x53).ToArgb(), bitmap.GetPixel(190, 10).ToArgb());
            // The text is white on black.
            Rectangle text = file.Bounds;
            Assert.IsTrue(Enumerable.Range(0, text.Width * text.Height).Any(i =>
                bitmap.GetPixel(text.X + i % text.Width, text.Y + i / text.Width).GetBrightness() > 0.7f), "The text is not white.");

            toolBar.DrawToBitmap(bitmap, new Rectangle(0, 0, toolBar.Width, toolBar.Height));
            Color back = bitmap.GetPixel(button.Bounds.X + 2, button.Bounds.Bottom - 3);
            Assert.IsTrue(back.R > back.B + 40, $"The checked button is {back}, not orange.");
        }
#endif
    }
}
