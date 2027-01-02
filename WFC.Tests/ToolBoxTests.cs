#if WINDOWS
using Microsoft.Win32;
#endif
using System.Text.Json.Nodes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>Tests the toolbox, its tools, and the file types of document templates.</summary>
    [STATestClass]
    public class ToolBoxTests
    {
        private sealed class App : WFCApp
        {
            public App(string directory) => ProfileDirectory = directory;

            public override bool InitInstance() => true;
        }

        private sealed class ToolView : WFCView
        {
            public List<string> Changes { get; } = new();

            protected override void OnActiveToolChanged()
            {
                base.OnActiveToolChanged();
                Changes.Add(ActiveTool.Id);
            }
        }

        private readonly string directory = Directory.CreateTempSubdirectory("wfc").FullName;
        private readonly WFCTool pencil = new("Pencil", "Pencil") { Cursor = Cursors.Cross, Description = "Draw" };
        private readonly WFCTool line = new("Line", "Line");
        private readonly WFCTool fill = new("Fill", "Fill");
        private readonly WFCTool text = new("Text", "Text");
        private WFCDocTemplate drawing = null!;
        private WFCDocTemplate note = null!;

        [TestCleanup]
        public void Cleanup() => Directory.Delete(directory, true);

        private static WFCDocTemplate CreateTemplate(string title) => new WFCMultiDocTemplate<TestDocument, ToolView>
        {
            Icon = SystemIcons.Application,
            Title = title,
            Description = title,
            FileExtension = $".wfctest{title}"
        };

        private WFCFrame Show(Action<WFCFrame>? initialize = null, bool tools = true, WFCDocumentMode mode = WFCDocumentMode.Mdi)
        {
            drawing = CreateTemplate("drawing");
            note = CreateTemplate("note");
            if (tools)
            {
                foreach (WFCTool tool in new[] { pencil, line, WFCTool.Separator, fill })
                    drawing.Tools.Add(tool);
                note.Tools.Add(text);
            }
            App app = new(directory);
            app.AddDocTemplate(drawing);
            app.AddDocTemplate(note);
            WFCFrame frame = new(mode) { App = app, ClientSize = new Size(900, 600) };
            initialize?.Invoke(frame);
            frame.Show();
            Application.DoEvents();
            return frame;
        }

        private static string[] Buttons(WFCFrame frame)
        {
            WFCToolBarCtrl ctrl = frame.ToolBox!.ToolBar.ToolBarCtrl;
            return Enumerable.Range(0, ctrl.ButtonCount).Select(ctrl.GetButton)
                .Select(button => button.Style == WFCToolBarButtonStyle.Separator ? "-" : button.ToolTipText!).ToArray();
        }

        private static Rectangle[] ItemBounds(WFCToolBarCtrl ctrl)
        {
            Application.DoEvents();
#if !WINDOWS
            // Majorsilence.Forms arranges the buttons when it paints them, which it does not do without a display.
            using Bitmap bitmap = new(ctrl.Width, ctrl.Height);
            ctrl.DrawToBitmap(bitmap, ctrl.ClientRectangle);
#endif
            return ctrl.Items.Cast<ToolStripItem>().Select(item => item.Bounds).ToArray();
        }

        private static void Click(WFCFrame frame, WFCTool tool)
        {
            WFCToolBarCtrl ctrl = frame.ToolBox!.ToolBar.ToolBarCtrl;
            ctrl.Items[ctrl.CommandToIndex(tool.CommandId)].PerformClick();
        }

        [TestMethod]
        public void FrameHasNoToolBoxWithoutTools()
        {
            using (WFCFrame frame = Show(tools: false))
            {
                ToolView view = (ToolView)frame.NewDocument(drawing)!.Views[0];
                Assert.IsNull(frame.ToolBox);
                Assert.AreEqual(0, frame.Panes.Count);
                Assert.AreSame(WFCTool.Pointer, view.ActiveTool);
                Assert.AreEqual(0, view.Changes.Count);
            }
            using WFCFrame enabled = Show(frame => frame.EnableToolBox(), tools: false);
            enabled.NewDocument(drawing);
            CollectionAssert.AreEqual(new[] { "Pointer" }, Buttons(enabled));
        }

        [TestMethod]
        public void ToolsFollowTheDocumentType()
        {
            using WFCFrame frame = Show();
            int changes = 0;
            frame.ToolBox!.ActiveToolChanged += (_, _) => changes++;
            CollectionAssert.AreEqual(new[] { "Pointer" }, Buttons(frame), "No document is open.");
            WFCDocument first = frame.NewDocument(drawing)!;
            CollectionAssert.AreEqual(new[] { "Pointer", "Pencil", "Line", "-", "Fill" }, Buttons(frame));
            Assert.AreSame(WFCTool.Pointer, frame.ToolBox.ActiveTool);
            ToolView view = (ToolView)first.Views[0];
            Cursor cursor = view.Cursor;

            Click(frame, pencil);
            Assert.AreSame(pencil, view.ActiveTool);
            Assert.AreEqual(Cursors.Cross, view.Cursor);
            Assert.AreEqual(1, changes);
            WFCToolBarCtrl ctrl = frame.ToolBox.ToolBar.ToolBarCtrl;
            Assert.IsTrue(ctrl.IsButtonChecked(pencil.CommandId));
            Assert.IsFalse(ctrl.IsButtonChecked(WFCTool.Pointer.CommandId));
            Click(frame, pencil);
            Assert.IsTrue(ctrl.IsButtonChecked(pencil.CommandId), "Clicking the active tool keeps it.");

            WFCDocument second = frame.NewDocument(note)!;
            CollectionAssert.AreEqual(new[] { "Pointer", "Text" }, Buttons(frame));
            Assert.AreSame(WFCTool.Pointer, second.Views[0].ActiveTool);
            Assert.AreSame(pencil, view.ActiveTool, "Each set has its own active tool.");
            Assert.IsFalse(frame.ExecuteCommand(pencil.Command), "The toolbox does not have the tool now.");

            frame.MdiChildren[0].Activate();
            Application.DoEvents();
            CollectionAssert.AreEqual(new[] { "Pointer", "Pencil", "Line", "-", "Fill" }, Buttons(frame));
            Assert.AreSame(pencil, frame.ToolBox.ActiveTool);
            Assert.IsTrue(ctrl.IsButtonChecked(pencil.CommandId));
            ToolView other = (ToolView)frame.NewDocument(drawing)!.Views[0];
            Assert.AreSame(pencil, other.ActiveTool, "Documents of a type share the tool.");

            other.ActiveTool = WFCTool.Pointer;
            Assert.AreSame(WFCTool.Pointer, view.ActiveTool);
            Assert.AreEqual(cursor, view.Cursor);
            CollectionAssert.AreEqual(new[] { "Pencil", "Pointer" }, view.Changes);
            Assert.ThrowsExactly<ArgumentException>(() => other.ActiveTool = text);
        }

        [TestMethod]
        public void ToolsFollowTheTabsAndTheView()
        {
            using WFCFrame frame = Show(mode: WFCDocumentMode.Tabbed);
            WFCView view = frame.NewDocument(drawing)!.Views[0];
            WFCView other = frame.NewDocument(note)!.Views[0];
            CollectionAssert.AreEqual(new[] { "Pointer", "Text" }, Buttons(frame));
            frame.Controls.OfType<TabControl>().Single().SelectedIndex = 0;
            Application.DoEvents();
            CollectionAssert.AreEqual(new[] { "Pointer", "Pencil", "Line", "-", "Fill" }, Buttons(frame));

            view.Tools = new WFCToolSet("Own") { fill };
            CollectionAssert.AreEqual(new[] { "Pointer", "Fill" }, Buttons(frame));
            view.Tools.DefaultTool = fill;
            view.Tools.Add(line);
            CollectionAssert.AreEqual(new[] { "Pointer", "Fill", "Line" }, Buttons(frame));
            Assert.AreSame(fill, view.ActiveTool);
            view.ActiveTool = line;
            view.Tools.Remove(line);
            Assert.AreSame(fill, view.ActiveTool, "The active tool has been removed.");
            view.Tools = null;
            CollectionAssert.AreEqual(new[] { "Pointer", "Pencil", "Line", "-", "Fill" }, Buttons(frame));
            Assert.AreSame(WFCTool.Pointer, view.ActiveTool);
            Assert.AreSame(WFCTool.Pointer, other.ActiveTool);
        }

        [TestMethod]
        public void ToolCommandsWorkInMenusAndWithKeys()
        {
            using WFCFrame frame = Show();
            frame.NewDocument(drawing);
            ToolStripMenuItem menu = new("Tools");
            ToolStripMenuItem item = frame.AddMenuCommand(menu, pencil.Command, "Pencil");
            frame.MainMenuStrip!.Items.Add(menu);
            Assert.IsTrue(frame.ExecuteCommand(pencil.Command));
            Assert.AreSame(pencil, frame.ToolBox!.ActiveTool);
            menu.ShowDropDown();
            Assert.IsTrue(item.Checked && item.Enabled);
            menu.HideDropDown();
            Assert.AreEqual("Draw", frame.GetMessageString(pencil.CommandId));
            frame.NewDocument(note);
            menu.ShowDropDown();
            Assert.IsFalse(item.Checked || item.Enabled);
            menu.HideDropDown();
        }

        [TestMethod]
        public void LayoutsArrangeTheButtons()
        {
            using WFCFrame frame = Show();
            frame.NewDocument(drawing);
            WFCToolBox toolBox = frame.ToolBox!;
            WFCToolBarCtrl ctrl = toolBox.ToolBar.ToolBarCtrl;
            WFCReBar left = frame.GetReBar(DockStyle.Left);

            Assert.AreEqual(WFCToolBoxLayout.TwoColumns, toolBox.Layout);
            Assert.AreSame(left, ctrl.Parent);
            Rectangle[] items = Items();
            Assert.AreEqual(items[0].Top, items[1].Top, "Two columns.");
            Assert.AreEqual(items[0].Left, items[2].Left);
            Assert.IsTrue(items[2].Top >= items[0].Bottom);
            Assert.IsTrue(items[3].Top >= items[2].Bottom && items[3].Width >= 2 * items[0].Width, "The separator is a row.");
            Assert.IsTrue(items[4].Top >= items[3].Bottom);
            Assert.IsTrue(items.All(ctrl.ClientRectangle.Contains), string.Join(" ", items) + ctrl.ClientRectangle);

            toolBox.SetLayout(WFCToolBoxLayout.SingleRow, DockStyle.Left);
            items = Items();
            Assert.AreSame(left, ctrl.Parent);
            Assert.IsTrue(items.Zip(items.Skip(1)).All(pair => pair.Second.Top >= pair.First.Bottom), "One column.");

            toolBox.SetLayout(WFCToolBoxLayout.SingleRow, DockStyle.Top);
            items = Items();
            Assert.AreSame(frame.GetReBar(DockStyle.Top), ctrl.Parent);
            Assert.AreEqual(0, left.Width);
            Assert.IsTrue(items.Zip(items.Skip(1)).All(pair => pair.Second.Left >= pair.First.Right), "One row.");

            toolBox.Layout = WFCToolBoxLayout.TwoColumns;
            items = Items();
            Assert.AreSame(frame.GetReBar(DockStyle.Top), ctrl.Parent, "It stays where it is.");
            Assert.AreEqual(2, items.Where((_, i) => i != 3).Select(item => item.Top).Distinct().Count(), "Two rows.");

            toolBox.Layout = WFCToolBoxLayout.List;
            Application.DoEvents();
            items = Items();
            Assert.AreSame(toolBox.Pane, ctrl.Parent);
            Assert.IsTrue(toolBox.Pane.IsPaneVisible && toolBox.Visible);
            Assert.AreEqual(toolBox.Pane.Width, ctrl.Width, "There is no scroll bar.");
            Assert.AreEqual("Pencil", ctrl.Items[1].Text);
            Assert.AreEqual(string.Empty, ctrl.GetButton(1).Text);
            Assert.IsTrue(items[1].Width > toolBox.Pane.ClientSize.Width / 2, "A row for each tool.");
            Assert.IsTrue(items.Zip(items.Skip(1)).All(pair => pair.Second.Top >= pair.First.Bottom));
            toolBox.Visible = false;
            Assert.IsFalse(toolBox.Pane.IsPaneVisible);

            toolBox.SetLayout(WFCToolBoxLayout.TwoColumns, DockStyle.Left);
            Assert.IsFalse(toolBox.Visible, "It stays hidden.");
            toolBox.Visible = true;
            Assert.IsTrue(ctrl.Visible);
            Assert.AreSame(left, ctrl.Parent);
            Assert.AreEqual(string.Empty, ctrl.Items[1].Text);
            Assert.IsFalse(toolBox.Pane.IsPaneVisible);

            Rectangle[] Items() => ItemBounds(ctrl);
        }

        [TestMethod]
        public void TwoColumnsBecomeMoreInALowFrame()
        {
            using WFCFrame frame = Show();
            for (int i = 0; i < 30; i++)
                drawing.Tools.Add(new WFCTool($"Tool{i}", $"Tool {i}"));
            frame.NewDocument(drawing);
            frame.ClientSize = new Size(900, 300);
            Application.DoEvents();
            WFCToolBarCtrl ctrl = frame.ToolBox!.ToolBar.ToolBarCtrl;
            Assert.IsTrue(ItemBounds(ctrl).All(ctrl.ClientRectangle.Contains));
            Assert.IsTrue(ctrl.Bottom <= frame.GetReBar(DockStyle.Left).Height);
            frame.FloatControlBar(frame.ToolBox.ToolBar, new Point(50, 50));
            Assert.AreEqual(2, ItemBounds(ctrl).Select(bounds => bounds.Left).Distinct().Count());
        }

        [TestMethod]
        [DataRow(WFCToolBoxLayout.List)]
        [DataRow(WFCToolBoxLayout.SingleRow)]
        [DataRow(WFCToolBoxLayout.TwoColumns)]
        public void LayoutAndChangedToolsAreSaved(WFCToolBoxLayout layout)
        {
            string path = Path.Combine(directory, "bars.json");
            string defaults = Path.Combine(directory, "defaults.json");
            using (WFCFrame frame = Show())
            {
                frame.SaveBarState(defaults);
                frame.ToolBox!.SetLayout(layout, DockStyle.Right);
                frame.SaveBarState(path);
            }
            // As if the user had dragged two buttons off the toolbox.
            JsonNode state = JsonNode.Parse(File.ReadAllText(path))!;
            JsonNode bar = state["Bars"]!.AsArray().Single(bar => (string?)bar!["Name"] == "WFCToolBox")!;
            bar["ToolSets"] = new JsonObject
            {
                [drawing.FileTypeId] = new JsonArray(WFCTool.Pointer.CommandId.ToString(), line.CommandId.ToString(), fill.CommandId.ToString())
            };
            File.WriteAllText(path, state.ToJsonString());

            using (WFCFrame frame = Show())
            {
                Assert.IsTrue(frame.LoadBarState(path));
                CheckTools(frame);
                frame.NewDocument(note);
                frame.SaveBarState(path);
            }
            using WFCFrame restored = Show();
            restored.NewDocument(drawing);
            Assert.IsTrue(restored.LoadBarState(path), "With an open document.");
            CheckTools(restored);

            Assert.IsTrue(restored.LoadBarState(defaults));
            CollectionAssert.AreEqual(new[] { "Pointer", "Pencil", "Line", "-", "Fill" }, Buttons(restored));
            Assert.AreEqual(WFCToolBoxLayout.TwoColumns, restored.ToolBox!.Layout);
            Assert.IsFalse(restored.ToolBox.Pane.IsPaneVisible);

            void CheckTools(WFCFrame frame)
            {
                frame.NewDocument(note);
                CollectionAssert.AreEqual(new[] { "Pointer", "Text" }, Buttons(frame));
                frame.NewDocument(drawing);
                CollectionAssert.AreEqual(new[] { "Pointer", "Line", "Fill" }, Buttons(frame));
                WFCToolBox toolBox = frame.ToolBox!;
                Assert.AreEqual(layout, toolBox.Layout);
                Assert.IsTrue(toolBox.Visible);
                if (layout == WFCToolBoxLayout.List)
                    Assert.AreEqual(DockStyle.Right, toolBox.Pane.DockSide);
                Assert.AreSame(layout == WFCToolBoxLayout.List ? toolBox.Pane : frame.GetReBar(DockStyle.Right),
                    toolBox.ToolBar.ToolBarCtrl.Parent);
            }
        }

        [TestMethod]
        public void MenuChangesTheLayout()
        {
            using WFCFrame frame = Show();
            WFCToolBox toolBox = frame.ToolBox!;
            WFCToolBarCtrl ctrl = toolBox.ToolBar.ToolBarCtrl;
            Choose("List");
            Assert.AreEqual(WFCToolBoxLayout.List, toolBox.Layout);
            Choose("Horizontal Toolbar");
            Assert.AreSame(frame.GetReBar(DockStyle.Top), ctrl.Parent);
            Choose("Vertical Toolbar");
            Assert.AreSame(frame.GetReBar(DockStyle.Left), ctrl.Parent);
            Choose("Two Columns");
            Assert.AreEqual(WFCToolBoxLayout.TwoColumns, toolBox.Layout);
            Choose("Hide", false);
            Assert.IsFalse(toolBox.Visible);

            void Choose(string text, bool isChecked = true)
            {
                ContextMenuStrip menu = ctrl.ContextMenuStrip!;
                menu.Show(ctrl, Point.Empty);
                ToolStripItem item = menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == text);
                menu.Close();
                item.PerformClick();
                if (!isChecked)
                    return;
                menu.Show(ctrl, Point.Empty);
                Assert.AreEqual(text, menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Checked).Text);
                menu.Close();
            }
        }

        [TestMethod]
        public void SetsCheckTheirTools()
        {
            WFCToolSet set = [pencil, WFCTool.Separator, line, WFCTool.Separator];
            Assert.AreSame(WFCTool.Pointer, set.DefaultTool);
            Assert.ThrowsExactly<ArgumentException>(() => set.Add(new WFCTool("Line", "Another")));
            Assert.ThrowsExactly<ArgumentException>(() => set.DefaultTool = fill);
            Assert.ThrowsExactly<ArgumentException>(() => new WFCTool("-", "Separator"));
            set.Clear();
            set.Add(line);
            Assert.AreSame(line, set.DefaultTool);
        }

        [TestMethod]
        public void FileTypeNeedsAnApplication()
        {
            WFCDocTemplate template = CreateTemplate("alone");
            Assert.AreEqual("alone", template.FileTypeName);
            Assert.ThrowsExactly<InvalidOperationException>(() => template.RegisterShellFileType());
            Assert.ThrowsExactly<ArgumentException>(() => template.ContentType = "text");
            Assert.IsFalse(template.IsShellFileTypeRegistered());
        }

#if WINDOWS
        [TestMethod]
        public void TemplatesRegisterTheirOwnFileTypes()
        {
            App app = new(directory);
            WFCDocTemplate registered = CreateTemplate("registered");
            WFCDocTemplate other = CreateTemplate("other");
            app.AddDocTemplate(registered);
            app.AddDocTemplate(other);
            registered.FileTypeId = "WFC.Tests.ToolBox";
            registered.FileTypeName = "Test Drawing";
            registered.ContentType = "application/x-wfc-test";
            try
            {
                registered.RegisterShellFileType();
                Assert.IsTrue(registered.IsShellFileTypeRegistered());
                Assert.IsFalse(other.IsShellFileTypeRegistered());
                Assert.AreEqual("Test Drawing", Read(registered.FileTypeId, null));
                Assert.AreEqual("application/x-wfc-test", Read(registered.FileExtension, "Content Type"));
                Assert.IsNull(Read($@"{registered.FileTypeId}\shell\print\command", null));
            }
            finally
            {
                registered.UnregisterShellFileType();
            }
            Assert.IsFalse(registered.IsShellFileTypeRegistered());
            Assert.IsNull(Read(registered.FileTypeId, null));
            Assert.IsNull(Read(registered.FileExtension, "Content Type"));

            static string? Read(string path, string? name)
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{path}");
                return key?.GetValue(name) as string;
            }
        }
#endif
    }
}
