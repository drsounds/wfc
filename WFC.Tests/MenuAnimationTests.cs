using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>Tests how menus open and close.</summary>
    [STATestClass]
    public class MenuAnimationTests
    {
        [TestCleanup]
        public void Cleanup()
        {
            WFCPopupMenu.SetAnimationType(WFCMenuAnimationType.SystemDefault);
            WFCPopupMenu.SetAnimationDuration(175);
        }

        [TestMethod]
        public void SettingsAreChecked()
        {
            Assert.AreEqual(WFCMenuAnimationType.SystemDefault, WFCPopupMenu.GetAnimationType());
            Assert.AreEqual(175, WFCPopupMenu.GetAnimationDuration());
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => WFCPopupMenu.SetAnimationType((WFCMenuAnimationType)9));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => WFCPopupMenu.SetAnimationDuration(0));
        }

#if WINDOWS
        private sealed class App : WFCApp
        {
            public App() => SaveToolBars = false;

            public override bool InitInstance() => true;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern nint FindWindowW(string className, string name);

        /// <summary>Whether the picture of a closed menu is on the screen.</summary>
        private static bool IsFadingOut => FindWindowW("Static", "WFC menu fade") != 0;

        private static WFCFrame Show(WFCMenuAnimationType type, int duration)
        {
            WFCPopupMenu.SetAnimationType(type);
            WFCPopupMenu.SetAnimationDuration(duration);
            WFCFrame frame = new() { App = new App(), ClientSize = new Size(700, 400) };
            frame.Show();
            Application.DoEvents();
            return frame;
        }

        private static ToolStripMenuItem AddMenu(ToolStripItemCollection items, string text)
        {
            ToolStripMenuItem menu = new(text);
            menu.DropDownItems.Add("First");
            menu.DropDownItems.Add("Second");
            items.Add(menu);
            return menu;
        }

        private static void WaitUntil(Func<bool> condition)
        {
            Stopwatch time = Stopwatch.StartNew();
            while (!condition())
            {
                Assert.IsLessThan(10_000, time.ElapsedMilliseconds, "The menu did not finish fading.");
                Application.DoEvents();
                Thread.Sleep(5);
            }
        }

        [TestMethod]
        public void MenusFadeInAndOut()
        {
            using WFCFrame frame = Show(WFCMenuAnimationType.Fade, 300);
            ToolStripMenuItem menu = AddMenu(frame.MainMenuStrip!.Items, "Added later");
            ToolStripMenuItem submenu = AddMenu(menu.DropDownItems, "Submenu");
            foreach (ToolStripMenuItem item in new[] { menu, submenu })
            {
                item.ShowDropDown();
                Assert.IsTrue(item.DropDown.Visible);
                Assert.AreEqual(0, item.DropDown.Opacity);
                WaitUntil(() => item.DropDown.Opacity is > 0 and < 1);
                WaitUntil(() => item.DropDown.Opacity == 1);
                Assert.IsTrue(item.DropDown.Visible);
            }

            Assert.IsFalse(IsFadingOut);
            menu.HideDropDown();
            Assert.IsFalse(menu.DropDown.Visible);
            Assert.IsTrue(IsFadingOut);
            // Also while the application is busy, so without handling messages.
            Thread.Sleep(1500);
            Assert.IsFalse(IsFadingOut);
        }

        [TestMethod]
        public void MenuThatClosesEarlyOpensAgain()
        {
            using WFCFrame frame = Show(WFCMenuAnimationType.Fade, 300);
            ToolStripMenuItem menu = AddMenu(frame.MainMenuStrip!.Items, "Menu");
            menu.ShowDropDown();
            WaitUntil(() => menu.DropDown.Opacity > 0);
            menu.HideDropDown();
            menu.ShowDropDown();
            Assert.AreEqual(0, menu.DropDown.Opacity);
            WaitUntil(() => menu.DropDown.Opacity == 1);
            menu.HideDropDown();
            WaitUntil(() => !IsFadingOut);
        }

        [TestMethod]
        public void CancelledMenuIsNotLeftTransparent()
        {
            using WFCFrame frame = Show(WFCMenuAnimationType.Fade, 100);
            using ContextMenuStrip menu = new();
            menu.Items.Add("Item");
            frame.ContextMenuStrip = menu;
            menu.Opening += (_, e) => e.Cancel = true;
            menu.Show(frame, Point.Empty);
            Assert.IsFalse(menu.Visible);
            WaitUntil(() => menu.Opacity == 1);
        }

        [TestMethod]
        public void MenusWithoutAnimationOpenAtOnce()
        {
            using WFCFrame frame = Show(WFCMenuAnimationType.None, 300);
            ToolStripMenuItem menu = AddMenu(frame.MainMenuStrip!.Items, "Menu");
            menu.ShowDropDown();
            Assert.AreEqual(1, menu.DropDown.Opacity);
            menu.HideDropDown();
            Assert.IsFalse(IsFadingOut);
        }

        [TestMethod]
        public void TransparentMenuOfTheApplicationStays()
        {
            using WFCFrame frame = Show(WFCMenuAnimationType.Fade, 50);
            ToolStripMenuItem menu = AddMenu(frame.MainMenuStrip!.Items, "Menu");
            menu.DropDown.Opacity = 0.8;
            menu.ShowDropDown();
            Assert.AreEqual(0.8, menu.DropDown.Opacity, 0.01);
            menu.HideDropDown();
            Assert.AreEqual(0.8, menu.DropDown.Opacity, 0.01);
        }
#endif
    }
}
