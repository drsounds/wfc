using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: DoNotParallelize]

namespace DrSounds.WFC.Tests
{
    public enum TestCommand
    {
        Shared = 1,
        ViewOnly,
        AppOnly,
        Unhandled,
        First = 10,
        Second,
        Third
    }

    public class TestDocument : WFCDocument
    {
        public WFCCommandMap Map => CommandMap;
        public override void Serialize(WFCArchive archive) { }
    }

    public class TestView : WFCView
    {
        public WFCCommandMap Map => CommandMap;
        public bool ViewOnlyEnabled { get; set; } = true;
        public bool ViewOnlyChecked { get; set; }
        public int ViewOnlyCount { get; private set; }
        public bool Copyable { get; set; }
        public int CopyCount { get; private set; }

        public TestView()
        {
            CommandMap.OnCommand(TestCommand.ViewOnly, () => ViewOnlyCount++);
            CommandMap.OnUpdateCommandUI(TestCommand.ViewOnly, cmdUI =>
            {
                cmdUI.Enable(ViewOnlyEnabled);
                cmdUI.SetCheck(ViewOnlyChecked);
            });
        }

        public override bool CanCopy => Copyable;
        public override void Copy() => CopyCount++;
    }

    public class TestApp : WFCApp
    {
        public WFCCommandMap Map => CommandMap;

        public TestApp() => AddDocTemplate(new WFCMultiDocTemplate<TestDocument, TestView>
        {
            Icon = SystemIcons.Application,
            Title = "Test",
            Description = "Test"
        });

        public override bool InitInstance() => true;
    }

    public class TestFrame(bool useMdi) : WFCFrame(useMdi)
    {
        public WFCCommandMap Map => CommandMap;
        protected override string? BarStatePath => null;

        public bool PressShortcut(Keys keys)
        {
            Message message = default;
            return ProcessCmdKey(ref message, keys);
        }
    }

    [STATestClass]
    public class CommandRoutingTests
    {
        private readonly TestApp app = new();
        private readonly List<string> log = [];

        private TestFrame Show(bool useMdi = false, bool openDocument = true)
        {
            TestFrame frame = new(useMdi) { App = app };
            frame.Show();
            if (openDocument)
                Assert.IsNotNull(frame.NewDocument(app.DocTemplates[0]));
            return frame;
        }

        private static TestView View(TestFrame frame) => (TestView)frame.GetActiveView()!;

        private static ToolStripMenuItem AddMenu(TestFrame frame)
        {
            ToolStripMenuItem menu = new("Test");
            frame.MainMenuStrip!.Items.Add(menu);
            return menu;
        }

        private static ToolStripButton AddButton(TestFrame frame, WFCToolBarButton button, out WFCToolBar toolBar)
        {
            toolBar = new WFCToolBar { Name = "Test", Title = "Test" };
            toolBar.ToolBarCtrl.AddButtons(button);
            frame.DockControlBar(toolBar);
            return (ToolStripButton)toolBar.ToolBarCtrl.Items[0];
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void CommandGoesToViewThenDocumentThenFrameThenApp(bool useMdi)
        {
            using TestFrame frame = Show(useMdi);
            app.Map.OnCommand(TestCommand.Shared, () => log.Add("app"));
            Assert.IsTrue(frame.ExecuteCommand(TestCommand.Shared));
            frame.Map.OnCommand(TestCommand.Shared, () => log.Add("frame"));
            frame.ExecuteCommand(TestCommand.Shared);
            ((TestDocument)frame.GetActiveDocument()!).Map.OnCommand(TestCommand.Shared, () => log.Add("document"));
            frame.ExecuteCommand(TestCommand.Shared);
            View(frame).Map.OnCommand(TestCommand.Shared, () => log.Add("view"));
            frame.ExecuteCommand(TestCommand.Shared);
            CollectionAssert.AreEqual(new[] { "app", "frame", "document", "view" }, log);
            Assert.IsFalse(frame.ExecuteCommand(TestCommand.Unhandled));
        }

        [TestMethod]
        public void OneHandlerUpdatesMenuItemAndToolBarButton()
        {
            using TestFrame frame = Show();
            ToolStripMenuItem menu = AddMenu(frame);
            ToolStripMenuItem item = frame.AddMenuCommand(menu, TestCommand.ViewOnly, "Item");
            ToolStripButton button = AddButton(frame, new() { Command = TestCommand.ViewOnly, Text = "Button" }, out _);

            View(frame).ViewOnlyChecked = true;
            menu.ShowDropDown();
            Application.RaiseIdle(EventArgs.Empty);
            Assert.IsTrue(item.Enabled && item.Checked && button.Enabled && button.Checked);
            menu.HideDropDown();

            View(frame).ViewOnlyChecked = false;
            View(frame).ViewOnlyEnabled = false;
            menu.ShowDropDown();
            Application.RaiseIdle(EventArgs.Empty);
            Assert.IsFalse(item.Enabled || item.Checked || button.Enabled || button.Checked);
            menu.HideDropDown();
        }

        [TestMethod]
        public void CommandWithoutHandlerIsDisabled()
        {
            using TestFrame frame = Show(openDocument: false);
            ToolStripButton button = AddButton(frame, new() { Command = TestCommand.ViewOnly, Text = "Button" }, out _);
            Application.RaiseIdle(EventArgs.Empty);
            Assert.IsFalse(button.Enabled);

            WFCDocument document = frame.NewDocument(app.DocTemplates[0])!;
            Application.RaiseIdle(EventArgs.Empty);
            Assert.IsTrue(button.Enabled);

            frame.CloseDocument(document);
            Application.RaiseIdle(EventArgs.Empty);
            Assert.IsFalse(button.Enabled);
        }

        [TestMethod]
        public void ButtonsOfExistingApplicationsKeepTheirState()
        {
            using TestFrame frame = Show();
            ToolStripButton integerButton = AddButton(frame, new() { CommandId = (int)TestCommand.Unhandled, Text = "A" }, out _);
            ToolStripButton eventButton = AddButton(frame, new() { Command = TestCommand.AppOnly, Text = "B" }, out WFCToolBar toolBar);
            toolBar.Command += (_, _) => log.Add("event");
            Application.RaiseIdle(EventArgs.Empty);
            Assert.IsTrue(integerButton.Enabled && eventButton.Enabled);
            eventButton.PerformClick();
            CollectionAssert.AreEqual(new[] { "event" }, log);
        }

        [TestMethod]
        public void DisabledCommandIsNotExecuted()
        {
            using TestFrame frame = Show();
            View(frame).ViewOnlyEnabled = false;
            Assert.IsFalse(frame.ExecuteCommand(TestCommand.ViewOnly));
            Assert.AreEqual(0, View(frame).ViewOnlyCount);
        }

        [TestMethod]
        public void ShortcutUsesTheCurrentStateOfTheCommand()
        {
            using TestFrame frame = Show();
            ToolStripMenuItem item = frame.AddMenuCommand(AddMenu(frame), TestCommand.ViewOnly, "Item", Keys.Control | Keys.T);
            item.Enabled = false;
            Assert.IsTrue(frame.PressShortcut(Keys.Control | Keys.T));
            Assert.AreEqual(1, View(frame).ViewOnlyCount);

            View(frame).ViewOnlyEnabled = false;
            Assert.IsTrue(frame.PressShortcut(Keys.Control | Keys.T));
            Assert.AreEqual(1, View(frame).ViewOnlyCount);
        }

        [TestMethod]
        public void ViewHandlesStandardCommandsAndTheRouteCanReplaceThem()
        {
            using TestFrame frame = Show();
            frame.PressShortcut(Keys.Control | Keys.C);
            Assert.AreEqual(0, View(frame).CopyCount);
            View(frame).Copyable = true;
            frame.PressShortcut(Keys.Control | Keys.C);
            Assert.AreEqual(1, View(frame).CopyCount);

            frame.Map.OnCommand(WFCCommand.EditCopy, () => log.Add("frame"));
            frame.PressShortcut(Keys.Control | Keys.C);
            Assert.AreEqual(1, View(frame).CopyCount);
            CollectionAssert.AreEqual(new[] { "frame" }, log);
        }

        [TestMethod]
        public void SaveIsDisabledWithoutDocument()
        {
            using TestFrame frame = Show(openDocument: false);
            ToolStripMenuItem file = (ToolStripMenuItem)frame.MainMenuStrip!.Items["fileToolStripMenuItem"]!;
            file.ShowDropDown();
            Assert.IsFalse(file.DropDownItems["saveToolStripMenuItem"]!.Enabled);
            Assert.IsTrue(file.DropDownItems["newToolStripMenuItem"]!.Enabled);
            file.HideDropDown();
        }

        [TestMethod]
        public void StatusLabelIsUpdatedWhenIdle()
        {
            using TestFrame frame = Show();
            StatusStrip status = new();
            ToolStripStatusLabel label = new();
            status.Items.Add(label);
            frame.Controls.Add(status);
            frame.BindCommand(label, TestCommand.AppOnly);
            app.Map.OnUpdateCommandUI(TestCommand.AppOnly, cmdUI => cmdUI.SetText("Line 1"));
            Application.RaiseIdle(EventArgs.Empty);
            Assert.AreEqual("Line 1", label.Text);
            Assert.IsTrue(label.Enabled);
        }

        [TestMethod]
        public void RangePassesTheCommand()
        {
            using TestFrame frame = Show();
            List<TestCommand> commands = [];
            frame.Map.OnCommandRange(TestCommand.First, TestCommand.Third, commands.Add);
            frame.Map.OnCommand(TestCommand.Second, () => log.Add("single"));
            frame.ExecuteCommand(TestCommand.First);
            frame.ExecuteCommand(TestCommand.Second);
            frame.ExecuteCommand(TestCommand.Third);
            CollectionAssert.AreEqual(new[] { TestCommand.First, TestCommand.Third }, commands);
            CollectionAssert.AreEqual(new[] { "single" }, log);
        }

        [TestMethod]
        public void ContinueRoutingOffersTheUpdateToTheNextObject()
        {
            using TestFrame frame = Show();
            View(frame).Map.OnUpdateCommandUI(TestCommand.Shared, cmdUI => { log.Add("view"); cmdUI.ContinueRouting(); });
            frame.Map.OnUpdateCommandUI(TestCommand.Shared, _ => log.Add("frame"));
            app.Map.OnUpdateCommandUI(TestCommand.Shared, _ => log.Add("app"));
            frame.ExecuteCommand(TestCommand.Shared);
            CollectionAssert.AreEqual(new[] { "view", "frame" }, log);
        }

        [TestMethod]
        public void ButtonKeepsItsEnumValue()
        {
            WFCToolBarButton button = new() { Command = TestCommand.Second };
            Assert.AreEqual((int)TestCommand.Second, button.CommandId);
            Assert.AreEqual(TestCommand.Second, (button with { Text = "A" }).Command);
            Assert.IsNull((button with { CommandId = 99 }).Command);
            using WFCToolBarCtrl toolBar = new();
            toolBar.AddButtons(button);
            Assert.AreEqual(TestCommand.Second, toolBar.GetButton(0).Command);
        }
    }
}
