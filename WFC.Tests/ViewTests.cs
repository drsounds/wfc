using System.ComponentModel;
using DrSounds.WFC.Example;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    [STATestClass]
    public class ViewTests
    {
        private sealed class NoteForm : Form, IWFCDocumentForm, IWFCCommandTarget
        {
            public WFCCommandMap Map { get; } = new();
            public WFCDocument? Document { get; private set; }
            public int UpdateCount { get; private set; }

            public NoteForm() => ClientSize = new Size(320, 240);

            public void AttachDocument(WFCDocument document) => Document = document;
            public void OnUpdate(WFCDocument document, object? hint) => UpdateCount++;
            public bool OnCmdMsg(WFCCommandMessage message) => Map.Dispatch(message);
        }

        private sealed class AgeDialog : WFCDialog
        {
            public TextBox Box { get; } = new();
            public int Age = 41;
            public string? Failure { get; private set; }

            public AgeDialog() => Controls.Add(Box);

            protected override void DoDataExchange(WFCDataExchange dx)
            {
                dx.Text(Box, ref Age);
                dx.MinMax(Age, 0, 150);
            }

            protected override void OnDataExchangeFailed(Control? control, string message)
            {
                Assert.AreSame(Box, control);
                Failure = message;
            }
        }

        private static WFCMultiDocTemplate<D, V> Template<D, V>(string title) where D : WFCDocument where V : WFCView =>
            new() { Icon = SystemIcons.Application, Title = title, Description = title };

        private static TestFrame Show(WFCDocumentMode mode, params WFCDocTemplate[] templates)
        {
            EmptyApp app = new();
            foreach (WFCDocTemplate template in templates)
                app.AddDocTemplate(template);
            TestFrame frame = new(false) { App = app, DocumentMode = mode };
            frame.Show();
            // Form.Shown is raised later.
            Application.DoEvents();
            return frame;
        }

        private sealed class EmptyApp : WFCApp
        {
            public override bool InitInstance() => true;
        }

        [TestMethod]
        public void SdiFrameShowsOneDocument()
        {
            WFCDocTemplate first = Template<TestDocument, TestView>("First");
            using TestFrame frame = Show(WFCDocumentMode.Sdi, first);
            WFCDocument initial = frame.GetActiveDocument()!;
            Assert.AreEqual("First - WFC", frame.Text);
            WFCView initialView = frame.GetActiveView()!;
            Assert.AreEqual(frame.ClientSize.Width, initialView.Width);

            WFCDocument second = frame.NewDocument(first)!;
            Assert.AreSame(second, frame.GetActiveDocument());
            Assert.IsTrue(initialView.IsDisposed);
            Assert.ThrowsExactly<ArgumentException>(() => frame.CloseDocument(initial));

            // File > New does not ask for the only type of document.
            Assert.IsTrue(frame.ExecuteCommand(WFCCommand.FileNew));
            Assert.AreNotSame(second, frame.GetActiveDocument());
        }

        [TestMethod]
        public void SdiFrameReplacesDocumentsOfOtherTemplates()
        {
            WFCDocTemplate first = Template<TestDocument, TestView>("First");
            WFCDocTemplate second = Template<ContactDocument, ContactView>("Second");
            using TestFrame frame = Show(WFCDocumentMode.Sdi, first, second);
            Assert.IsNull(frame.GetActiveDocument());
            WFCDocument document = frame.NewDocument(first)!;
            frame.NewDocument(second);
            Assert.AreEqual("Second - WFC", frame.Text);
            Assert.ThrowsExactly<ArgumentException>(() => frame.CloseDocument(document));
            Assert.ThrowsExactly<InvalidOperationException>(() => frame.DocumentMode = WFCDocumentMode.Mdi);
        }

        [TestMethod]
        public void DocumentModeCanChange()
        {
            using TestFrame frame = Show(WFCDocumentMode.Tabbed, Template<TestDocument, TestView>("First"));
            foreach (WFCDocumentMode mode in new[] { WFCDocumentMode.Mdi, WFCDocumentMode.Sdi, WFCDocumentMode.Mdi, WFCDocumentMode.Tabbed })
            {
                frame.DocumentMode = mode;
                WFCDocument document = frame.NewDocument(frame.App.DocTemplates[0])!;
                Assert.AreSame(document, frame.GetActiveDocument());
                Assert.AreEqual(mode == WFCDocumentMode.Mdi, frame.MdiChildren.Length == 1);
                Assert.IsTrue(frame.GetActiveView()!.Width > 200, $"{mode}: {frame.GetActiveView()!.Bounds}");
                Assert.AreSame(frame, frame.GetActiveView()!.GetParentFrame());
                Assert.IsTrue(frame.CloseDocument(document));
            }
        }

        [TestMethod]
        public void StandardBarsCanBeTurnedOffAndOn()
        {
            using TestFrame frame = Show(WFCDocumentMode.Tabbed, Template<TestDocument, TestView>("First"));
            frame.NewDocument(frame.App.DocTemplates[0]);
            ((TestView)frame.GetActiveView()!).Copyable = true;
            frame.UseStandardBars = false;
            Assert.IsNull(frame.MainMenuStrip);
            Assert.AreEqual(0, frame.GetReBar(DockStyle.Top).Bands.Count);
            Assert.IsFalse(frame.PressShortcut(Keys.Control | Keys.C));
            Assert.IsTrue(frame.ExecuteCommand(WFCCommand.EditCopy), "Commands do not depend on the menu.");
            frame.UseStandardBars = true;
            Assert.IsNotNull(frame.MainMenuStrip);
            Assert.AreEqual(1, frame.GetReBar(DockStyle.Top).Bands.Count);
            Assert.IsTrue(frame.PressShortcut(Keys.Control | Keys.C));
            Assert.AreEqual(2, ((TestView)frame.GetActiveView()!).CopyCount);
        }

        [TestMethod]
        public void TextIsTheTitleOfTheApplication()
        {
            using TestFrame frame = Show(WFCDocumentMode.Tabbed, Template<TestDocument, TestView>("First"));
            frame.Text = "Scribble";
            Assert.AreEqual("Scribble", frame.Text);
            WFCDocument document = frame.NewDocument(frame.App.DocTemplates[0])!;
            Assert.AreEqual("First1 - Scribble", frame.Text);
            document.SetModified();
            Assert.AreEqual("First1* - Scribble", frame.Text);
            document.SetModified(false);
        }

        [TestMethod]
        public void ExampleFrameHasDesignedBars()
        {
            WFCExampleApp app = new() { SaveToolBars = false };
            app.InitInstance();
            // The arguments of the test runner are not files.
            app.ProcessShellCommand(new WFCCommandLineInfo { ShellCommand = WFCShellCommand.FileNothing });
            using ExampleFrame frame = new() { App = app };
            // The toolbars are docked by InitializeComponent, so the constructor can already use them.
            WFCReBar reBar = frame.GetReBar(DockStyle.Top);
            CollectionAssert.AreEqual(new[] { "Standard", "Edit", "View" }, reBar.Bands.Select(band => band.ToolBar!.Title).ToArray());
            frame.Show();
            Assert.AreEqual(1, reBar.RowCount);
            Assert.AreEqual(1, frame.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Count(item => item.Text == "&View"));
            ToolStripMenuItem view = frame.MainMenuStrip.Items.OfType<ToolStripMenuItem>().First(item => item.Text == "&View");
            Assert.IsTrue(((ToolStripMenuItem)view.DropDownItems[0]).DropDownItems.Count >= 4);

            Assert.IsNotNull(frame.NewDocument(app.DocTemplates[0]));
            WFCToolBar viewBar = reBar.Bands[2].ToolBar!;
            viewBar.UpdateCmdUI();
            ToolStripButton wordWrap = (ToolStripButton)viewBar.ToolBarCtrl.Items[0];
            bool before = wordWrap.Checked;
            wordWrap.PerformClick();
            viewBar.UpdateCmdUI();
            Assert.AreEqual(!before, wordWrap.Checked);
            Assert.AreEqual(!before, ((ExampleView)frame.GetActiveView()!).WordWrap);
        }

        [TestMethod]
        public void FormViewExchangesData()
        {
            using TestFrame frame = Show(WFCDocumentMode.Sdi, Template<ContactDocument, ContactView>("Contact"));
            ContactDocument contact = (ContactDocument)frame.GetActiveDocument()!;
            ContactView view = (ContactView)frame.GetActiveView()!;
            Assert.IsFalse(contact.IsModified, "Showing a document is not an edit.");
            using ContactView designed = new();
            Assert.AreEqual(designed.ClientSize, view.GetTotalSize());

            contact.Name = "Ada";
            contact.UpdateAllViews();
            TextBox name = (TextBox)view.Controls["nameTextBox"]!;
            TextBox age = (TextBox)view.Controls["ageTextBox"]!;
            Assert.AreEqual("Ada", name.Text);
            Assert.IsFalse(contact.IsModified);
            age.Text = "36";
            Assert.AreEqual(36, contact.Age);
            Assert.IsTrue(contact.IsModified);
            age.Text = "x";
            Assert.AreEqual(36, contact.Age);
            Assert.IsFalse(view.UpdateData());

            view.ActiveControl = name;
            name.SelectAll();
            Assert.IsTrue(view.CanCopy);
            Assert.IsTrue(view.CanCut);
            _ = view.CanPaste;
            name.SelectionLength = 0;
            Assert.IsFalse(view.CanCopy);
            Assert.IsFalse(frame.PressShortcut(Keys.Control | Keys.C), "The control gets a shortcut that the view cannot use.");
            contact.SetModified(false);
        }

        [TestMethod]
        public void ExistingFormCanBeAView()
        {
            using TestFrame frame = Show(WFCDocumentMode.Tabbed, Template<TestDocument, WFCFormView<NoteForm>>("Note"));
            WFCDocument document = frame.NewDocument(frame.App.DocTemplates[0])!;
            WFCFormView<NoteForm> view = (WFCFormView<NoteForm>)frame.GetActiveView()!;
            Assert.AreSame(document, view.Form.Document);
            Assert.AreEqual(1, view.Form.UpdateCount);
            Assert.AreEqual(new Size(320, 240), view.GetTotalSize());
            Assert.IsTrue(view.Form.Visible);
            Assert.AreEqual(view.ClientSize, view.Form.Size);
            document.UpdateAllViews();
            Assert.AreEqual(2, view.Form.UpdateCount);

            int count = 0;
            view.Form.Map.OnCommand(TestCommand.Shared, () => count++);
            Assert.IsTrue(frame.ExecuteCommand(TestCommand.Shared));
            Assert.AreEqual(1, count);

            view.Form.Close();
            Application.DoEvents();
            Assert.IsNull(frame.GetActiveDocument());
        }

        [TestMethod]
        public void DialogValidatesBeforeItCloses()
        {
            using AgeDialog dialog = new();
            string? initialText = null;
            // The dialog only looks at DialogResult between messages.
            using System.Windows.Forms.Timer timer = new() { Interval = 50 };
            timer.Tick += (_, _) =>
            {
                initialText ??= dialog.Box.Text;
                dialog.Box.Text = dialog.Failure is null ? "200" : "42";
                dialog.DialogResult = DialogResult.OK;
            };
            timer.Start();
            Assert.AreEqual(DialogResult.OK, dialog.DoModal());
            timer.Stop();
            Assert.AreEqual("41", initialText);
            Assert.IsNotNull(dialog.Failure);
            Assert.AreEqual(42, dialog.Age);
        }

        [TestMethod]
        public void ScrollViewDrawsContentCoordinates()
        {
            using TestFrame frame = Show(WFCDocumentMode.Sdi, Template<TestDocument, DrawingView>("Drawing"));
            DrawingView view = (DrawingView)frame.GetActiveView()!;
            view.SetScrollSizes(new Size(3000, 2000));
            view.ScrollToPosition(new Point(100, 50));
            Assert.AreEqual(new Point(100, 50), view.GetScrollPosition());
            Assert.AreEqual(new Point(110, 60), view.ClientToContent(new Point(10, 10)));
            using Bitmap bitmap = new(20, 20);
            view.DrawToBitmap(bitmap, new Rectangle(0, 0, 20, 20));
            Assert.AreEqual(Color.Red.ToArgb(), bitmap.GetPixel(10, 10).ToArgb());
        }

        private sealed class DrawingView : WFCScrollView
        {
            protected override void OnDraw(Graphics graphics) => graphics.FillRectangle(Brushes.Red, 105, 55, 20, 20);
        }

        [TestMethod]
        public void MenuOfViewUsesCommands()
        {
            using TestFrame frame = Show(WFCDocumentMode.Tabbed, Template<TestDocument, MenuView>("Menu"));
            frame.NewDocument(frame.App.DocTemplates[0]);
            MenuView view = (MenuView)frame.GetActiveView()!;
            view.Item.PerformClick();
            Assert.AreEqual(1, view.Count);
        }

        private sealed class MenuView : WFCView
        {
            private readonly Container container = new();
            public ToolStripMenuItem Item { get; } = new();
            public int Count { get; private set; }

            public MenuView()
            {
                WFCCommandProvider provider = new(container);
                ((ISupportInitialize)provider).BeginInit();
                ContextMenuStrip = new ContextMenuStrip(container);
                ContextMenuStrip.Items.Add(Item);
                provider.SetCommandId(Item, TestCommand.First);
                provider.ContainerControl = this;
                ((ISupportInitialize)provider).EndInit();
                CommandMap.OnCommand(TestCommand.First, () => Count++);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    container.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
