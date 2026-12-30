using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>Tests the tint and the accent of the user.</summary>
    [STATestClass]
    public class SkinTests
    {
        private sealed class App : WFCApp
        {
            public App(string directory)
            {
                SaveToolBars = false;
                ProfileDirectory = directory;
            }

            public override bool InitInstance() => true;
        }

        private static readonly Color Crimson = Color.FromArgb(0x8B, 0x10, 0x20);
        private static readonly Color Teal = Color.FromArgb(0x00, 0x96, 0x88);

        private static IEnumerable<WFCVisualManager> Managers =>
        [
            new WFCVisualManager(),
            new WFCVisualManagerWindows(),
            new WFCVisualManagerWindows7(),
            new WFCVisualManagerVS2005(),
            .. Enum.GetValues<WFCOffice2003Style>().Select(style => new WFCVisualManagerOffice2003(style)),
            .. Enum.GetValues<WFCOffice2007Style>().Select(style => new WFCVisualManagerOffice2007(style)),
            .. Enum.GetValues<WFCOffice2010Style>().Select(style => new WFCVisualManagerOffice2010(style))
        ];

        private string directory = "";

        [TestInitialize]
        public void Initialize() => directory = Directory.CreateTempSubdirectory("wfc-skin").FullName;

        [TestCleanup]
        public void Cleanup()
        {
            WFCVisualManager.SetSkin(null);
            WFCVisualManager.SetDefaultManager(null);
            Directory.Delete(directory, true);
        }

        private WFCFrame Show()
        {
            WFCFrame frame = new() { App = new App(directory), ClientSize = new Size(600, 300) };
            frame.Show();
            Application.DoEvents();
            return frame;
        }

        private static double GetContrast(Color first, Color second)
        {
            double a = GetLuminance(first);
            double b = GetLuminance(second);
            return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);

            static double GetLuminance(Color color) => 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
            static double Linear(byte channel) => channel <= 10 ? channel / 255.0 / 12.92 : Math.Pow((channel / 255.0 + 0.055) / 1.055, 2.4);
        }

        [TestMethod]
        public void EveryThemeGetsTheColors()
        {
            WFCVisualManager.SetSkin(new WFCSkin(Crimson, Teal));
            foreach (WFCVisualManager manager in Managers)
            {
                WFCVisualManager.SetDefaultManager(manager);
                Assert.AreEqual(Crimson, manager.ColorTable.MenuStripGradientBegin, manager.GetType().Name);
                Assert.AreEqual(Teal, manager.ColorTable.MenuItemSelected, manager.GetType().Name);
                Assert.IsInstanceOfType<WFCToolStripRenderer>(ToolStripManager.Renderer);
                Assert.AreSame(manager.Renderer, ToolStripManager.Renderer);
            }
        }

        [TestMethod]
        public void TextIsReadableInEveryColor()
        {
            Color[] colors = [Color.Black, Color.White, Color.Gray, Color.Red, Color.Yellow, Color.Blue, Color.Lime, Crimson, Teal];
            foreach (WFCVisualManager manager in Managers)
            {
                foreach (Color tint in colors)
                {
                    foreach (Color accent in colors)
                    {
                        WFCVisualManager.SetSkin(new WFCSkin(tint, accent));
                        WFCColorTable table = manager.ColorTable;
                        (string Name, Color Text, Color Background)[] pairs =
                        [
                            ("menu bar", table.MenuStripText, table.MenuStripGradientBegin),
                            ("selected title", table.MenuStripSelectedText, table.MenuItemSelected),
                            ("open title", table.MenuText, table.MenuItemPressedGradientBegin),
                            ("menu", table.MenuText, table.ToolStripDropDownBackground),
                            ("selected item", table.MenuSelectedText, table.MenuItemSelected),
                            ("toolbar", table.ToolStripText, table.ToolStripGradientMiddle),
                            ("button", table.ToolStripSelectedText, table.ButtonSelectedGradientMiddle),
                            ("pressed button", table.ToolStripSelectedText, table.ButtonPressedGradientMiddle),
                            ("rebar", table.ToolStripPanelText, table.ToolStripPanelGradientBegin),
                            ("status bar", table.StatusStripText, table.StatusStripGradientBegin),
                            ("pane", table.PaneTabText, table.PaneBackground),
                            ("active caption", table.ActiveCaptionText, table.ActiveCaptionGradientBegin),
                            ("inactive caption", table.InactiveCaptionText, table.InactiveCaptionGradientBegin)
                        ];
                        foreach ((string name, Color text, Color background) in pairs)
                        {
                            Assert.IsGreaterThan(3, GetContrast(text, background),
                                $"{manager.GetType().Name}, {name}, tint {tint}, accent {accent}: {text} on {background}");
                        }
                        // The images of toolbars are dark.
                        Assert.IsGreaterThan(0.6f, table.ToolStripGradientMiddle.GetBrightness());
                    }
                }
            }
        }

        [TestMethod]
        public void OneColorLeavesTheOther()
        {
            WFCVisualManagerOffice2007 manager = new();
            Color bar = manager.ColorTable.MenuStripGradientBegin;
            Color selection = manager.ColorTable.MenuItemSelected;
            WFCVisualManager.SetSkin(new WFCSkin(tint: Crimson));
            Assert.AreEqual(selection, manager.ColorTable.MenuItemSelected);
            WFCVisualManager.SetSkin(new WFCSkin(accent: Teal));
            Assert.AreEqual(bar, manager.ColorTable.MenuStripGradientBegin);
            Assert.AreEqual(Teal, manager.ColorTable.MenuItemSelected);
            WFCVisualManager.SetSkin(new WFCSkin());
            Assert.IsNull(WFCVisualManager.GetSkin());
            Assert.AreEqual(selection, manager.ColorTable.MenuItemSelected);
        }

        [TestMethod]
        public void WithoutSkinTheRendererComesBack()
        {
            ToolStripRenderer? original = ToolStripManager.Renderer;
            WFCVisualManager.SetSkin(new WFCSkin(Crimson));
            Assert.AreNotSame(original, ToolStripManager.Renderer);
            WFCVisualManager.SetSkin(null);
            Assert.AreSame(original, ToolStripManager.Renderer);
        }

        [TestMethod]
        public void ColorsAreSavedAndRestored()
        {
            using (WFCFrame frame = Show())
            {
                Assert.IsNull(WFCVisualManager.GetSkin());
                WFCVisualManager.SetSkin(new WFCSkin(Crimson, Teal));
                using WFCSkinDialog dialog = new(frame.App);
                dialog.Show();
                dialog.DialogResult = DialogResult.OK;
                dialog.Close();
            }
            WFCVisualManager.SetSkin(null);
            using (Show())
                Assert.AreEqual(new WFCSkin(Crimson, Teal), WFCVisualManager.GetSkin());
        }

        [TestMethod]
        public void CancelRestoresTheColors()
        {
            using WFCFrame frame = Show();
            WFCVisualManager.SetSkin(new WFCSkin(Crimson));
            using WFCSkinDialog dialog = new(frame.App);
            dialog.Show();
            CheckBox useTint = (CheckBox)dialog.Controls.Find("UseTint", true)[0];
            Assert.IsTrue(useTint.Checked);
            useTint.Checked = false;
            Assert.IsNull(WFCVisualManager.GetSkin());
            dialog.DialogResult = DialogResult.Cancel;
            dialog.Close();
            Assert.AreEqual(new WFCSkin(Crimson), WFCVisualManager.GetSkin());
            Assert.IsFalse(File.Exists(Path.Combine(directory, "Preferences.json")));
        }
    }
}
