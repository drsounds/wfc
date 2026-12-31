using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    [STATestClass]
    public class VisualStyleTests
    {
        private sealed class App : WFCApp
        {
            public App() => SaveToolBars = false;
            public override bool InitInstance() => true;
        }

        private sealed class Style : WFCVisualStyle
        {
            private readonly Dictionary<Form, Color> original = new();
            public List<Form> Applied { get; } = [];
            public List<Form> Removed { get; } = [];
            public int Skins { get; private set; }
            public int Renderers { get; private set; }

            protected override WFCColorTable CreateSkinColorTable(WFCColorTable colors, WFCSkin skin)
            {
                Skins++;
                return base.CreateSkinColorTable(colors, skin);
            }

            protected override ToolStripRenderer CreateRenderer()
            {
                Renderers++;
                return new WFCToolStripRenderer(ColorTable);
            }

            protected override void OnApplyWindowStyle(Form window)
            {
                original.Add(window, window.BackColor);
                window.BackColor = Color.Red;
                Applied.Add(window);
            }

            protected override void OnRemoveWindowStyle(Form window)
            {
                if (!window.IsDisposed)
                    window.BackColor = original[window];
                original.Remove(window);
                Removed.Add(window);
            }
        }

        [TestCleanup]
        public void Cleanup()
        {
            WFCVisualManager.SetSkin(null);
            WFCVisualManager.SetDefaultManager(null);
        }

        [TestMethod]
        public void CustomRendererAndTintAreRecreatedWhenSkinChanges()
        {
            Style style = new();
            WFCVisualManager.SetDefaultManager(style);
            ToolStripRenderer? first = style.Renderer;
            Assert.AreSame(first, ToolStripManager.Renderer);
            Assert.AreEqual(1, style.Renderers);

            WFCVisualManager.SetSkin(new WFCSkin(tint: Color.Blue));
            Assert.AreEqual(1, style.Skins);
            Assert.AreEqual(2, style.Renderers);
            Assert.AreNotSame(first, style.Renderer);
            Assert.AreSame(style.Renderer, ToolStripManager.Renderer);
        }

        [TestMethod]
        public void StylesFramesDialogsAndMdiChildrenAndRestoresThem()
        {
            App app = new();
            WFCMultiDocTemplate<TestDocument, TestView> template = new()
            {
                Icon = SystemIcons.Shield, Title = "Note", Description = "Note"
            };
            app.AddDocTemplate(template);
            Style first = new();
            WFCVisualManager.SetDefaultManager(first);
            using WFCFrame frame = new(WFCDocumentMode.Mdi) { App = app };
            frame.Show();
            Application.DoEvents();
            frame.NewDocument(template);
            Form child = frame.MdiChildren.Single();
            using WFCDialog dialog = new();
            dialog.Show();
            Application.DoEvents();

            Assert.IsTrue(first.Applied.Contains(frame));
            Assert.IsTrue(first.Applied.Contains(child));
            Assert.IsTrue(first.Applied.Contains(dialog));
            Assert.AreEqual(Color.Red.ToArgb(), child.BackColor.ToArgb());

            Style second = new();
            WFCVisualManager.SetDefaultManager(second);
            foreach (Form window in new Form[] { frame, child, dialog })
            {
                Assert.AreEqual(1, first.Removed.Count(item => item == window));
                Assert.AreEqual(1, second.Applied.Count(item => item == window));
            }

            WFCVisualManager.SetSkin(new WFCSkin(tint: Color.Blue));
            Assert.AreEqual(2, second.Applied.Count(item => item == child));
            Assert.AreEqual(1, second.Removed.Count(item => item == child));
            WFCVisualManager.SetDefaultManager(null);
            Assert.AreEqual(2, second.Removed.Count(item => item == child));
            Assert.AreNotEqual(Color.Red.ToArgb(), child.BackColor.ToArgb());
        }

        [TestMethod]
        public void OrdinaryWindowsCanBeStyledAndCleanedUp()
        {
            Style style = new();
            WFCVisualManager.SetDefaultManager(style);
            Form form = new();
            WFCVisualStyle.ApplyToWindow(form);
            Assert.AreEqual(Color.Red.ToArgb(), form.BackColor.ToArgb());
            form.Dispose();
            Assert.AreEqual(1, style.Removed.Count(item => item == form));
        }

        [TestMethod]
        public void StylesTemplateDialogAndFloatingPane()
        {
            Style style = new();
            WFCVisualManager.SetDefaultManager(style);
            using CreateNew dialog = new();
            dialog.Show();
            using WFCFrame frame = new() { App = new App() };
            WFCDockablePane pane = new() { Text = "Pane" };
            frame.DockPane(pane);
            frame.Show();
            Application.DoEvents();
            frame.FloatPane(pane, new Rectangle(100, 100, 300, 200));
            Form floating = pane.FindForm()!;

            Assert.IsTrue(style.Applied.Contains(dialog));
            Assert.AreNotSame(frame, floating);
            Assert.IsTrue(style.Applied.Contains(floating));
            frame.DockPane(pane);
            Assert.AreEqual(1, style.Removed.Count(item => item == floating));
        }

        [TestMethod]
        public void StylesApplicationCreatedMdiChildOnActivation()
        {
            Style style = new();
            WFCVisualManager.SetDefaultManager(style);
            using WFCFrame frame = new(WFCDocumentMode.Mdi) { App = new App() };
            frame.Show();
            using Form child = new() { MdiParent = frame };
            child.Show();
            Application.DoEvents();
            Assert.AreEqual(1, style.Applied.Count(item => item == child));
            child.Activate();
            Application.DoEvents();
            Assert.AreEqual(1, style.Applied.Count(item => item == child));
        }
    }
}
