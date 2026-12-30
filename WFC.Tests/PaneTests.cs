using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>Tests dockable panes.</summary>
    [STATestClass]
    public class PaneTests
    {
        private sealed class App : WFCApp
        {
            public App()
            {
                SaveToolBars = false;
                ProfileDirectory = Path.Combine(Path.GetTempPath(), "WFC.Tests");
            }

            public override bool InitInstance() => true;
        }

        private sealed class OutputPane : WFCDockablePane
        {
            public OutputPane(string name)
            {
                Name = name;
                Text = name;
                Controls.Add(TextBox);
                CommandMap.OnCommand(TestCommand.First, () => Executed++);
            }

            public TextBox TextBox { get; } = new() { Dock = DockStyle.Fill, Multiline = true };

            public int Executed { get; private set; }
        }

        private readonly App app = new();
        private readonly string directory = Directory.CreateTempSubdirectory("wfc").FullName;

        [TestCleanup]
        public void Cleanup() => Directory.Delete(directory, true);

        private WFCFrame Show(Action<WFCFrame>? initialize = null)
        {
            app.AddDocTemplate(new WFCMultiDocTemplate<TestDocument, TestView>
            {
                Icon = SystemIcons.Application,
                Title = "Note",
                Description = "Note",
                FileExtension = ".note"
            });
            WFCFrame frame = new(WFCDocumentMode.Tabbed) { App = app, ClientSize = new Size(900, 600) };
            initialize?.Invoke(frame);
            frame.Show();
            Application.DoEvents();
            return frame;
        }

        private static Control Documents(WFCFrame frame) => frame.Controls.OfType<TabControl>().Single();

        private static Rectangle ScreenBounds(Control control) => control.RectangleToScreen(control.ClientRectangle);

        [TestMethod]
        public void PanesDockAroundTheDocuments()
        {
            OutputPane left = new("Left") { Width = 180 };
            OutputPane bottom = new("Bottom") { Height = 120 };
            using WFCFrame frame = Show(frame =>
            {
                frame.DockPane(left);
                frame.DockPane(bottom, DockStyle.Bottom);
            });
            CollectionAssert.AreEqual(new[] { left, bottom }, frame.Panes.ToArray());
            Assert.AreEqual(DockStyle.Left, left.DockSide);
            Assert.AreEqual(DockStyle.Bottom, bottom.DockSide);
            Assert.IsTrue(left.Visible && bottom.Visible);
            Assert.AreSame(frame, left.FindForm());

            Rectangle documents = ScreenBounds(Documents(frame));
            Rectangle leftBounds = ScreenBounds(left);
            Rectangle bottomBounds = ScreenBounds(bottom);
            Assert.IsTrue(leftBounds.Right <= documents.Left, $"{leftBounds} {documents}");
            Assert.IsTrue(bottomBounds.Top >= documents.Bottom, $"{bottomBounds} {documents}");
            // The left side spans the height of the frame, also next to the bottom pane.
            Assert.IsTrue(leftBounds.Bottom > bottomBounds.Top, $"{leftBounds} {bottomBounds}");
            Assert.IsTrue(Math.Abs(leftBounds.Width - 180) < 5, $"{leftBounds}");
            Assert.IsTrue(ScreenBounds(frame.GetReBar(DockStyle.Top)).Bottom <= leftBounds.Top, "Toolbars are outside the panes.");
        }

        [TestMethod]
        public void PanesShareASideOrTabs()
        {
            OutputPane first = new("First");
            OutputPane second = new("Second");
            OutputPane third = new("Third");
            using WFCFrame frame = Show(frame =>
            {
                frame.DockPane(first, DockStyle.Right);
                frame.DockPaneAfter(second, first);
                frame.AttachPane(third, second);
            });
            Assert.AreEqual(DockStyle.Right, second.DockSide);
            Assert.IsTrue(ScreenBounds(second).Top > ScreenBounds(first).Bottom, "The second pane is below the first.");
            CollectionAssert.AreEqual(new[] { second, third }, third.TabbedPanes.ToArray());
            Assert.IsTrue(second.Visible);
            Assert.IsFalse(third.Visible, "Only the selected tab is shown.");
            Assert.IsTrue(third.IsPaneVisible);

            third.ShowPane(true, activate: true);
            Assert.IsTrue(third.Visible);
            Assert.IsFalse(second.Visible);
            Assert.ThrowsExactly<ArgumentException>(() => frame.DockPaneAfter(first, first));
            Assert.ThrowsExactly<ArgumentException>(() => frame.DockPane(new OutputPane("Fill"), DockStyle.Fill));
        }

        [TestMethod]
        public void HiddenPaneKeepsItsPlace()
        {
            OutputPane pane = new("Pane");
            using WFCFrame frame = Show(frame => frame.DockPane(pane));
            int documentsLeft = Documents(frame).Left;

            frame.ShowPane(pane, false);
            Assert.IsFalse(pane.IsPaneVisible);
            Assert.IsFalse(pane.Visible);
            Assert.IsTrue(Documents(frame).Left < documentsLeft, "The documents take the space.");

            frame.ShowPane(pane, true);
            Assert.IsTrue(pane.Visible);
            Assert.AreEqual(DockStyle.Left, pane.DockSide);
            Assert.AreEqual(documentsLeft, Documents(frame).Left);
        }

        [TestMethod]
        public void PaneHidesAutomaticallyAtItsSide()
        {
            OutputPane pane = new("Pane");
            OutputPane tab = new("Tab");
            using WFCFrame frame = Show(frame =>
            {
                frame.DockPane(pane);
                frame.AttachPane(tab, pane);
            });
            int documentsLeft = Documents(frame).Left;

            pane.SetAutoHideMode(true);
            Assert.IsTrue(pane.IsAutoHidden);
            Assert.IsTrue(tab.IsAutoHidden, "All tabs hide.");
            Assert.AreEqual(DockStyle.Left, pane.DockSide);
            Assert.IsFalse(pane.Visible);
            Assert.IsTrue(Documents(frame).Left < documentsLeft, "Only the tabs of the panes are at the side.");
            Assert.IsTrue(Documents(frame).Left > 0, "The tabs of the panes take space.");

            // The pane opens over the documents.
            tab.ShowPane(true, activate: true);
            Assert.IsTrue(tab.Visible);
            Assert.IsTrue(ScreenBounds(tab).IntersectsWith(ScreenBounds(Documents(frame))));
            Assert.AreSame(frame, tab.FindForm());

            pane.SetAutoHideMode(false);
            Assert.IsFalse(pane.IsAutoHidden);
            Assert.AreEqual(documentsLeft, Documents(frame).Left);
            Assert.IsTrue(tab.Visible);
        }

        [TestMethod]
        public void PaneFloatsInItsOwnWindow()
        {
            OutputPane pane = new("Pane");
            using WFCFrame frame = Show(frame => frame.DockPane(pane, DockStyle.Right));
            Rectangle bounds = new(frame.Left + 100, frame.Top + 100, 300, 200);
            frame.FloatPane(pane, bounds);
            Assert.IsTrue(pane.IsFloating);
            Assert.AreEqual(DockStyle.None, pane.DockSide);
            Form window = pane.FindForm()!;
            Assert.AreNotSame(frame, window);
            Assert.AreSame(frame, window.Owner);
            Assert.AreEqual(pane.Text, window.Text);
            Assert.IsTrue(window.Visible);

            frame.DockPane(pane, DockStyle.Right);
            Assert.IsFalse(pane.IsFloating);
            Assert.IsTrue(window.IsDisposed);
            Assert.AreSame(frame, pane.FindForm());
        }

        [TestMethod]
        public void DesignedPaneDocksAtItsSide()
        {
            OutputPane pane = new("Designed") { Dock = DockStyle.Right };
            using WFCFrame frame = Show(frame => frame.Controls.Add(pane));
            CollectionAssert.Contains(frame.Panes.ToArray(), pane);
            Assert.AreEqual(DockStyle.Right, pane.DockSide);
            Assert.IsTrue(pane.Visible);
        }

        [TestMethod]
        public void LayoutIsSavedAndRestored()
        {
            string path = Path.Combine(directory, "layout.json");
            Rectangle floatBounds;
            using (WFCFrame frame = Show(Add))
            {
                OutputPane[] panes = frame.Panes.Cast<OutputPane>().ToArray();
                panes[0].SetAutoHideMode(true);
                frame.AttachPane(panes[1], panes[2]);
                floatBounds = new Rectangle(frame.Left + 50, frame.Top + 60, 250, 180);
                frame.FloatPane(panes[3], floatBounds);
                frame.ShowPane(panes[4], false);
                frame.SaveBarState(path);
            }

            // The application starts again with the panes in their original places.
            using WFCFrame restored = Show(Add);
            OutputPane[] again = restored.Panes.Cast<OutputPane>().ToArray();
            Assert.IsTrue(restored.LoadBarState(path));
            Assert.IsTrue(again[0].IsAutoHidden);
            CollectionAssert.AreEqual(new[] { again[2], again[1] }, again[1].TabbedPanes.ToArray());
            Assert.AreEqual(DockStyle.Bottom, again[1].DockSide);
            Assert.IsTrue(again[3].IsFloating);
            Assert.AreEqual(floatBounds.Location, again[3].FindForm()!.Location);
            Assert.IsFalse(again[4].IsPaneVisible);
            Assert.AreEqual(DockStyle.Right, again[4].DockSide);

            static void Add(WFCFrame frame)
            {
                frame.DockPane(new OutputPane("A"));
                frame.DockPane(new OutputPane("B"), DockStyle.Right);
                frame.DockPane(new OutputPane("C"), DockStyle.Bottom);
                frame.DockPane(new OutputPane("D"), DockStyle.Bottom);
                frame.DockPane(new OutputPane("E"), DockStyle.Right);
            }
        }

        [TestMethod]
        public void LayoutIsSavedWhenTheFrameCloses()
        {
            app.SaveToolBars = true;
            app.ProfileDirectory = directory;
            Point location;
            using (WFCFrame frame = Show(frame => frame.DockPane(new OutputPane("Floating"))))
            {
                location = new Point(frame.Left + 70, frame.Top + 80);
                frame.FloatPane(frame.Panes[0], new Rectangle(location, new Size(240, 160)));
                frame.Close();
            }
            using WFCFrame restored = Show(frame => frame.DockPane(new OutputPane("Floating")));
            Assert.IsTrue(restored.Panes[0].IsFloating);
            Assert.AreEqual(location, restored.Panes[0].FindForm()!.Location);
        }

        [TestMethod]
        public void OlderLayoutFileKeepsThePanes()
        {
            string path = Path.Combine(directory, "old.json");
            File.WriteAllText(path, """{ "Version": 1, "Bars": [] }""");
            OutputPane pane = new("Pane");
            using WFCFrame frame = Show(frame => frame.DockPane(pane, DockStyle.Bottom));
            Assert.IsTrue(frame.LoadBarState(path));
            Assert.AreEqual(DockStyle.Bottom, pane.DockSide);
            Assert.IsTrue(pane.Visible);
        }

        [TestMethod]
        public void MenuOfToolbarsListsPanes()
        {
            OutputPane pane = new("Output");
            using WFCFrame frame = Show(frame => frame.DockPane(pane));
            ToolStripMenuItem menu = new("View");
            ToolStripMenuItem list = frame.AddMenuCommand(menu, WFCCommand.ViewToolBars, "Toolbars");
            ToolStripMenuItem item = list.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text == "Output");
            Assert.IsTrue(item.Checked);
            item.PerformClick();
            Assert.IsFalse(pane.IsPaneVisible);
        }

        [TestMethod]
        public void FocusedPaneIsFirstOnTheCommandRoute()
        {
            OutputPane pane = new("Output");
            using WFCFrame frame = Show(frame => frame.DockPane(pane));
            frame.NewDocument(app.DocTemplates[0]);
            Assert.IsFalse(frame.ExecuteCommand(TestCommand.First), "The pane does not have the focus.");

            pane.TextBox.Focus();
            if (!pane.TextBox.Focused)
                Assert.Inconclusive("The test window cannot get the focus.");
            Assert.IsTrue(frame.ExecuteCommand(TestCommand.First));
            Assert.AreEqual(1, pane.Executed);
#if WINDOWS // Majorsilence.Forms does not tell whether a text box can undo.
            pane.TextBox.Text = "Copy this";
            pane.TextBox.SelectAll();
            Clipboard.Clear();
            Assert.IsTrue(frame.ExecuteCommand(WFCCommand.EditCopy));
            Assert.AreEqual("Copy this", Clipboard.GetText());
#endif
        }

#if WINDOWS
        [TestMethod]
        public void PaneIsDraggedToAnotherSide()
        {
            const int WM_MOUSEMOVE = 0x200;
            const int WM_LBUTTONDOWN = 0x201;
            const int WM_LBUTTONUP = 0x202;
            OutputPane pane = new("Pane");
            OutputPane target = new("Target");
            using WFCFrame frame = Show(frame =>
            {
                frame.DockPane(pane);
                frame.DockPane(target, DockStyle.Right);
            });
            Point original = Cursor.Position;
            try
            {
                // To the right edge of the documents, which docks it at the right side.
                Rectangle documents = ScreenBounds(Documents(frame));
                Rectangle right = ScreenBounds(target);
                Drag(new Point(right.Left - 10, documents.Top + documents.Height / 2));
                Assert.AreEqual(DockStyle.Right, pane.DockSide);
                CollectionAssert.AreEqual(new[] { pane }, pane.TabbedPanes.ToArray());

                // To the caption of the other pane, which adds a tab.
                Drag(Caption(target));
                CollectionAssert.AreEquivalent(new[] { pane, target }, pane.TabbedPanes.ToArray());

                // Its tab away from the sides, which floats it alone.
                Drag(new Point(documents.Left + documents.Width / 2, documents.Top + documents.Height / 2), Tab());
                Assert.IsTrue(pane.IsFloating);
                Assert.IsFalse(target.IsFloating);
                CollectionAssert.AreEqual(new[] { target }, target.TabbedPanes.ToArray());

                // The caption of a floating window docks the window.
                Drag(Caption(target));
                CollectionAssert.AreEquivalent(new[] { pane, target }, pane.TabbedPanes.ToArray());
                Assert.IsFalse(pane.IsFloating);

                // A wide floating window docks at most half as wide as the frame.
                frame.FloatPane(pane, new Rectangle(documents.Left, documents.Top + 40, documents.Width, 200));
                Application.DoEvents();
                // The left side is empty now, so the documents start at the edge.
                Rectangle edge = ScreenBounds(Documents(frame));
                Drag(new Point(edge.Left + 5, edge.Top + edge.Height / 2));
                Assert.AreEqual(DockStyle.Left, pane.DockSide);
                Assert.IsTrue(pane.Width <= frame.ClientSize.Width / 2, $"{pane.Width}");
            }
            finally
            {
                Cursor.Position = original;
            }

            Point Caption(WFCDockablePane dockable)
            {
                Rectangle group = ScreenBounds(dockable.Parent!);
                return new Point(group.Left + 20, group.Top + 5);
            }

            // The tab of the pane, after the tab of the other one.
            Point Tab()
            {
                Control group = pane.Parent!;
                int x = 2 + TextRenderer.MeasureText(target.Text, group.Font).Width + 8 + 10;
                return new Point(x, group.ClientSize.Height - 8);
            }

            void Drag(Point to, Point? from = null)
            {
                Control group = pane.Parent!;
                Form window = group.FindForm()!;
                Point start = from ?? new Point(20, 5);
                if (pane.IsFloating)
                {
                    const int WM_NCLBUTTONDOWN = 0xA1;
                    Cursor.Position = new Point(window.Left + 30, window.Top + 8);
                    SendMessage(window.Handle, WM_NCLBUTTONDOWN, 2, 0);
                }
                else
                {
                    Cursor.Position = group.PointToScreen(start);
                    SendMessage(group.Handle, WM_LBUTTONDOWN, 1, start.Y << 16 | start.X);
                }
                Cursor.Position = new Point(to.X + 40, to.Y + 40);
                PostMessage(frame.Handle, WM_MOUSEMOVE, 1, 0);
                Application.DoEvents();
                Cursor.Position = to;
                PostMessage(frame.Handle, WM_MOUSEMOVE, 1, 0);
                Application.DoEvents();
                PostMessage(frame.Handle, WM_LBUTTONUP, 0, 0);
                Application.DoEvents();
            }
        }

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

        [DllImport("user32.dll", EntryPoint = "PostMessageW")]
        private static extern bool PostMessage(nint window, int message, nint wParam, nint lParam);
#endif
    }
}
