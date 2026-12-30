using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Win32;

namespace DrSounds.WFC.Tests
{
    /// <summary>Tests windows, menus, the status bar, and starting the application.</summary>
    [STATestClass]
    public class MfcFeatureTests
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

        private sealed class FeatureFrame(WFCDocumentMode mode) : WFCFrame(mode)
        {
            public WFCCommandMap Map => CommandMap;
            public MenuStrip? CurrentMenu => ((Form)this).MainMenuStrip;

            public bool PressShortcut(Keys keys)
            {
                Message message = default;
                return ProcessCmdKey(ref message, keys);
            }

            public DragDropEffects Drop(params string[] files)
            {
                DataObject data = new(DataFormats.FileDrop, files);
                DragEventArgs e = new(data, 0, 0, 0, DragDropEffects.Copy | DragDropEffects.Move, DragDropEffects.None);
                OnDragEnter(e);
                OnDragDrop(e);
                return e.Effect;
            }
        }

        private sealed class PrintView : WFCView
        {
            public static List<(string Printer, bool Landscape, int LeftMargin)> Jobs { get; } = [];
            public override bool CanPrint => true;

            public override PrintDocument CreatePrintDocument()
            {
                PrintDocument document = new() { PrintController = new PreviewPrintController() };
                document.DefaultPageSettings.Margins = new Margins(70, 70, 70, 70);
                document.BeginPrint += (_, _) => Jobs.Add((document.PrinterSettings.PrinterName,
                    document.DefaultPageSettings.Landscape, document.DefaultPageSettings.Margins.Left));
                return document;
            }
        }

        private readonly App app = new();
        private readonly string directory = Directory.CreateTempSubdirectory("wfc").FullName;

        [TestCleanup]
        public void Cleanup() => Directory.Delete(directory, true);

        private WFCMultiDocTemplate<TestDocument, V> AddTemplate<V>(string title, string extension) where V : WFCView
        {
            WFCMultiDocTemplate<TestDocument, V> template = new()
            {
                Icon = SystemIcons.Shield,
                Title = title,
                Description = title,
                FileExtension = extension
            };
            app.AddDocTemplate(template);
            return template;
        }

        private WFCMultiDocTemplate<TestDocument, TestView> AddTemplate(string title = "Note", string extension = ".note") =>
            AddTemplate<TestView>(title, extension);

        private FeatureFrame Show(WFCDocumentMode mode, Action<FeatureFrame>? initialize = null)
        {
            FeatureFrame frame = new(mode) { App = app };
            initialize?.Invoke(frame);
            frame.Show();
            // Form.Shown is raised later.
            Application.DoEvents();
            return frame;
        }

        private string CreateFile(string name)
        {
            string path = Path.Combine(directory, name);
            File.WriteAllBytes(path, []);
            return path;
        }

        private static void WaitFor(Func<bool> condition)
        {
            for (int i = 0; i < 100 && !condition(); i++)
            {
                Application.DoEvents();
                Thread.Sleep(20);
            }
            Assert.IsTrue(condition());
        }

        private static ToolStripMenuItem[] Items(ToolStripMenuItem menu) => menu.DropDownItems.OfType<ToolStripMenuItem>().ToArray();

        [TestMethod]
        public void NewWindowShowsTheSameDocument()
        {
            WFCDocTemplate template = AddTemplate();
            using FeatureFrame frame = Show(WFCDocumentMode.Mdi);
            Assert.IsNull(frame.NewWindow(), "There is no document.");
            WFCDocument document = frame.NewDocument(template)!;
            WFCView first = frame.GetActiveView()!;
            Assert.IsTrue(frame.ExecuteCommand(WFCCommand.WindowNew));
            WFCView second = frame.GetActiveView()!;
            Assert.AreNotSame(first, second);
            Assert.AreSame(document, frame.GetActiveDocument());
            CollectionAssert.AreEqual(new[] { first, second }, document.Views);
            CollectionAssert.AreEqual(new[] { "Note1:1", "Note1:2" }, frame.MdiChildren.Select(child => child.Text).ToArray());

            // Closing one of several windows neither asks to save nor closes the document.
            document.SetModified();
            Assert.AreEqual("Note1:2* - WFC", frame.Text);
            frame.ActiveMdiChild!.Close();
            Assert.AreSame(document, frame.GetActiveDocument());
            CollectionAssert.AreEqual(new[] { first }, document.Views);
            Assert.AreEqual("Note1* - WFC", frame.Text);
            document.SetModified(false);

            frame.NewWindow();
            Assert.IsTrue(frame.ExecuteCommand(WFCCommand.FileClose), "File > Close closes the document with all windows.");
            Assert.AreEqual(0, frame.MdiChildren.Length);
            Assert.AreEqual(0, document.Views.Count);
            Assert.IsNull(frame.GetActiveDocument());
            Assert.IsNull(frame.NewWindow());

            frame.NewDocument(template);
            frame.NewWindow();
            frame.Close();
            Assert.IsTrue(frame.IsDisposed);
        }

        [TestMethod]
        [DataRow(WFCDocumentMode.Mdi)]
        [DataRow(WFCDocumentMode.Tabbed)]
        public void NewDocumentsAreNumbered(WFCDocumentMode mode)
        {
            WFCMultiDocTemplate<TestDocument, TestView> template = AddTemplate();
            using FeatureFrame frame = Show(mode);
            // There is no dialog to choose the only type.
            Assert.IsTrue(frame.ExecuteCommand(WFCCommand.FileNew));
            Assert.AreEqual("Note1", frame.GetActiveDocument()!.Title);
            Assert.AreEqual("file.note", frame.OpenDocument(CreateFile("file.note"))!.Title);
            Assert.AreEqual("Note2", frame.NewDocument(template)!.Title);
            if (mode == WFCDocumentMode.Mdi)
                Assert.AreSame(template.Icon, frame.ActiveMdiChild!.Icon);
        }

        [TestMethod]
        public void SdiDocumentIsNotNumbered()
        {
            AddTemplate();
            using FeatureFrame frame = Show(WFCDocumentMode.Sdi);
            frame.ExecuteCommand(WFCCommand.FileNew);
            Assert.AreEqual("Note", frame.GetActiveDocument()!.Title);
        }

        [TestMethod]
        public void CreateNewDialogHasDefaultButtons()
        {
            AddTemplate();
            using CreateNew dialog = new(app.DocTemplates);
            Assert.AreEqual("Create", ((Button)dialog.AcceptButton!).Text);
            Assert.AreEqual("Cancel", ((Button)dialog.CancelButton!).Text);
            using Timer timer = new() { Interval = 50 };
            timer.Tick += (_, _) => dialog.AcceptButton.PerformClick();
            timer.Start();
            Assert.AreEqual(DialogResult.OK, dialog.ShowDialog());
            Assert.AreSame(app.DocTemplates[0], dialog.SelectedTemplate);
        }

        [TestMethod]
        [DataRow("", WFCShellCommand.FileNew, "", "")]
        [DataRow("a.note", WFCShellCommand.FileOpen, "a.note", "")]
        [DataRow("-unknown|a.note|b.note", WFCShellCommand.FileOpen, "a.note", "")]
        [DataRow("/p|a.note", WFCShellCommand.FilePrint, "a.note", "")]
        [DataRow("/PT|a.note|Printer|Driver|Port", WFCShellCommand.FilePrintTo, "a.note", "Printer")]
        [DataRow("/dde|a.note", WFCShellCommand.FileShellOpen, "a.note", "")]
        public void CommandLineIsParsed(string arguments, WFCShellCommand command, string fileName, string printerName)
        {
            WFCCommandLineInfo info = new();
            app.ParseCommandLine(info, arguments.Split('|', StringSplitOptions.RemoveEmptyEntries));
            Assert.AreEqual(command, info.ShellCommand);
            Assert.AreEqual(fileName, info.FileName);
            Assert.AreEqual(printerName, info.PrinterName);
        }

        [TestMethod]
        [DataRow(WFCDocumentMode.Mdi)]
        [DataRow(WFCDocumentMode.Sdi)]
        public void StartsWithTheFileOnTheCommandLine(WFCDocumentMode mode)
        {
            AddTemplate();
            WFCCommandLineInfo info = new();
            app.ParseCommandLine(info, [CreateFile("start.note")]);
            Assert.IsTrue(app.ProcessShellCommand(info));
            using FeatureFrame frame = Show(mode);
            Assert.AreSame(frame, app.MainFrame);
            Assert.AreEqual("start.note - WFC", frame.Text);
            frame.Close();
            Assert.IsNull(app.MainFrame);
        }

        [TestMethod]
        public void StartsWithANewDocument()
        {
            AddTemplate();
            WFCCommandLineInfo info = new();
            app.ParseCommandLine(info, []);
            Assert.IsTrue(app.ProcessShellCommand(info));
            using FeatureFrame frame = Show(WFCDocumentMode.Mdi);
            Assert.AreEqual("Note1 - WFC", frame.Text);
        }

        [TestMethod]
        public void RunningApplicationOpensFileFromShell()
        {
            AddTemplate();
            WFCCommandLineInfo info = new() { ShellCommand = WFCShellCommand.FileShellOpen, FileName = CreateFile("shell.note") };
            Assert.IsTrue(new App().ProcessShellCommand(info), "Without a running application, this one opens the file.");
            app.EnableShellOpen();
            using FeatureFrame frame = Show(WFCDocumentMode.Mdi);
            // The pipe opens on another thread.
            WaitFor(() => !new App().ProcessShellCommand(info));
            WaitFor(() => frame.GetActiveDocument()?.Title == "shell.note");
            Assert.IsFalse(new App().ProcessShellCommand(info), "It can open several files.");
            frame.Close();
            WaitFor(() => new App().ProcessShellCommand(info));
        }

        [TestMethod]
        public void DroppedFilesAreOpened()
        {
            AddTemplate();
            using FeatureFrame frame = Show(WFCDocumentMode.Mdi);
            string[] files = [CreateFile("a.note"), CreateFile("b.note")];
            Assert.AreEqual(DragDropEffects.None, frame.Drop(files));
            frame.DragAcceptFiles();
            Assert.IsTrue(frame.AllowDrop);
            Assert.AreEqual(DragDropEffects.Copy, frame.Drop(files));
            Application.DoEvents();
            CollectionAssert.AreEqual(new[] { "a.note", "b.note" }, frame.MdiChildren.Select(child => child.Text).ToArray());
        }

#if WINDOWS
        [TestMethod]
        public void FileTypesAreRegistered()
        {
            const string typeId = "WFC.Tests.Registered";
            WFCDocTemplate template = AddTemplate("Registered type", ".wfctestregistered");
            Assert.IsTrue(template.FileTypeId.EndsWith(".Registeredtype"), template.FileTypeId);
            template.FileTypeId = typeId;
            app.EnableShellOpen();
            try
            {
                app.RegisterShellFileTypes(true);
                Assert.AreEqual(typeId, Read(template.FileExtension));
                Assert.AreEqual("Registered type", Read(typeId));
                Assert.AreEqual($"\"{Environment.ProcessPath}\" /dde \"%1\"", Read($@"{typeId}\shell\open\command"));
                Assert.AreEqual($"\"{Environment.ProcessPath}\" /p \"%1\"", Read($@"{typeId}\shell\print\command"));
                string icon = Read($@"{typeId}\DefaultIcon")!.Split('"')[1];
                using Icon saved = new(icon);
                Assert.IsTrue(saved.Width > 0);
            }
            finally
            {
                app.UnregisterShellFileTypes();
            }
            Assert.IsNull(Read(typeId));
            Assert.IsNull(Read(template.FileExtension));

            static string? Read(string path)
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{path}");
                return key?.GetValue(null) as string;
            }
        }
#endif

        [TestMethod]
        public void StatusBarDescribesCommands()
        {
            AddTemplate();
            using WFCStatusBar statusBar = new();
            statusBar.SetIndicators(null, WFCCommand.IndicatorNum, TestCommand.First);
            using FeatureFrame frame = Show(WFCDocumentMode.Tabbed, frame =>
            {
                Assert.IsNull(frame.StatusBar);
                frame.Controls.Add(statusBar);
                frame.SetMessageString(TestCommand.Shared, "Do this & that\nThis");
                frame.Map.OnCommand(TestCommand.Shared, () => { });
                frame.Map.OnUpdateCommandUI(TestCommand.First, cmdUI => cmdUI.SetText("Line 1"));
            });
            Assert.AreSame(statusBar, frame.StatusBar);
            Assert.AreEqual("Ready", statusBar.GetPaneText(0));
            Assert.AreEqual("NUM", statusBar.GetPaneText(statusBar.CommandToIndex(WFCCommand.IndicatorNum)));

            ToolStripMenuItem menu = new("Test");
            ToolStripMenuItem item = frame.AddMenuCommand(menu, TestCommand.Shared, "Shared");
            frame.MainMenuStrip!.Items.Add(menu);
            menu.ShowDropDown();
            item.Select();
            Application.RaiseIdle(EventArgs.Empty);
#if WINDOWS // In Majorsilence.Forms, only the pointer selects an item.
            Assert.AreEqual("Do this && that", statusBar.GetPaneText(0));
#endif
            Assert.AreEqual("Line 1", statusBar.GetPaneText(2));
            Assert.AreEqual(Control.IsKeyLocked(Keys.NumLock), statusBar.Items[1].Enabled);
            menu.HideDropDown();
            Application.RaiseIdle(EventArgs.Empty);
            Assert.AreEqual("Ready", statusBar.GetPaneText(0));
            frame.SetMessageText("Working");
            Application.RaiseIdle(EventArgs.Empty);
            Assert.AreEqual("Working", statusBar.GetPaneText(0));

            Assert.IsTrue(frame.ExecuteCommand(WFCCommand.ViewStatusBar));
            Assert.IsFalse(statusBar.Visible);
            string path = Path.Combine(directory, "bars.json");
            frame.SaveBarState(path);
            frame.ExecuteCommand(WFCCommand.ViewStatusBar);
            Assert.IsTrue(statusBar.Visible);
            Assert.IsTrue(frame.LoadBarState(path));
            Assert.IsFalse(statusBar.Visible);
        }

        [TestMethod]
        public void ToolBarButtonHasToolTipOfCommand()
        {
            AddTemplate();
            WFCToolBar toolBar = new() { Name = "Test", Title = "Test" };
            toolBar.SetButtons(TestCommand.First, TestCommand.Second, WFCCommand.EditCopy);
            toolBar.SetButtonToolTip(1, "Own");
            using FeatureFrame frame = Show(WFCDocumentMode.Tabbed, frame =>
            {
                frame.SetMessageString(TestCommand.First, "Do it\nFirst");
                frame.SetMessageString(TestCommand.Second, "Do it", "Second");
                frame.DockControlBar(toolBar);
            });
            toolBar.UpdateCmdUI();
            CollectionAssert.AreEqual(new[] { "First", "Own", "Copy" },
                toolBar.ToolBarCtrl.Items.Cast<ToolStripItem>().Select(item => item.ToolTipText).ToArray());
        }

        [TestMethod]
        [DataRow(WFCDocumentMode.Mdi)]
        [DataRow(WFCDocumentMode.Tabbed)]
        public void MenuFollowsTheActiveDocument(WFCDocumentMode mode)
        {
            WFCDocTemplate note = AddTemplate();
            WFCDocTemplate drawing = AddTemplate("Drawing", ".drawing");
            WFCDocTemplate plain = AddTemplate("Plain", ".plain");
            int count = 0;
            note.MenuFactory = frame => CreateMenu(frame, "Note", Keys.Control | Keys.T);
            drawing.MenuFactory = frame => CreateMenu(frame, "Drawing", Keys.Control | Keys.D);
            using FeatureFrame frame = Show(mode, frame => frame.Map.OnCommand(TestCommand.First, () => count++));
            MenuStrip main = frame.MainMenuStrip!;
            Assert.AreSame(main, frame.CurrentMenu);
            Assert.IsFalse(frame.PressShortcut(Keys.Control | Keys.T));

            WFCDocument first = frame.NewDocument(note)!;
            AssertMenu("Note");
            Assert.AreSame(main, frame.MainMenuStrip, "MainMenuStrip remains the menu of the frame.");
            if (mode == WFCDocumentMode.Mdi)
                frame.ActiveMdiChild!.WindowState = FormWindowState.Maximized;
            WFCDocument second = frame.NewDocument(drawing)!;
            AssertMenu("Drawing");
            Assert.IsFalse(frame.PressShortcut(Keys.Control | Keys.T));
            Assert.IsTrue(frame.PressShortcut(Keys.Control | Keys.D));
            Assert.AreEqual(1, count);
            WFCDocument third = frame.NewDocument(plain)!;
            AssertMenu(main.Name!);
            frame.CloseDocument(third);
            frame.CloseDocument(second);
            AssertMenu("Note");
            Assert.IsTrue(frame.PressShortcut(Keys.Control | Keys.T));
            frame.CloseDocument(first);
            AssertMenu(main.Name!);
            Assert.AreEqual(5, main.Items.Count, "The buttons of the maximized window are removed.");

            MenuStrip CreateMenu(WFCFrame owner, string name, Keys shortcut)
            {
                MenuStrip menu = new() { Name = name };
                ToolStripMenuItem window = new("Window");
                owner.AddMenuCommand(window, TestCommand.First, "First", shortcut);
                menu.Items.Add(window);
                menu.MdiWindowListItem = window;
                return menu;
            }

            void AssertMenu(string name)
            {
                Assert.AreEqual(name, frame.CurrentMenu!.Name);
                CollectionAssert.AreEqual(new[] { name }, frame.Controls.OfType<MenuStrip>().Select(menu => menu.Name).ToArray());
                Assert.AreEqual(0, frame.CurrentMenu.Top);
                if (mode != WFCDocumentMode.Mdi || frame.CurrentMenu == main)
                    return;
#if !WINDOWS
                // Majorsilence.Forms lists the windows when the menu opens.
                frame.CurrentMenu.MdiWindowListItem!.ShowDropDown();
                frame.CurrentMenu.MdiWindowListItem.HideDropDown();
#endif
                Assert.AreEqual(1 + frame.MdiChildren.Length, Items(frame.CurrentMenu.MdiWindowListItem!).Length);
            }
        }

        [TestMethod]
        public void MenusFromTheDesignerAreHidden()
        {
            WFCDocTemplate note = AddTemplate();
            MenuStrip designed = new() { Name = "designed", Visible = false };
            note.MenuFactory = _ => designed;
            using FeatureFrame frame = Show(WFCDocumentMode.Mdi, frame => frame.Controls.Add(designed));
            Assert.AreEqual(1, frame.Controls.OfType<MenuStrip>().Count());
            frame.NewDocument(note);
            Assert.AreSame(designed, frame.CurrentMenu);
            Assert.IsTrue(designed.Visible);
        }

        [TestMethod]
        public void AcceleratorsDoNotNeedMenuItems()
        {
            WFCDocTemplate template = AddTemplate();
            using FeatureFrame frame = Show(WFCDocumentMode.Mdi);
            frame.AddAccelerator(Keys.Control | Keys.D1, TestCommand.ViewOnly);
            frame.AddAccelerator(Keys.F9, TestCommand.ViewOnly);
            frame.AddAccelerator(Keys.Control | Keys.Insert, WFCCommand.EditCopy);
            frame.NewDocument(template);
            TestView view = (TestView)frame.GetActiveView()!;
            Assert.IsTrue(frame.PressShortcut(Keys.Control | Keys.D1));
            Assert.IsTrue(frame.PressShortcut(Keys.F9));
            Assert.AreEqual(2, view.ViewOnlyCount);
            view.ViewOnlyEnabled = false;
            frame.PressShortcut(Keys.F9);
            Assert.AreEqual(2, view.ViewOnlyCount);
            frame.PressShortcut(Keys.Control | Keys.Insert);
            Assert.AreEqual(0, view.CopyCount);
            view.Copyable = true;
            frame.PressShortcut(Keys.Control | Keys.Insert);
            Assert.AreEqual(1, view.CopyCount);
            Assert.IsTrue(frame.RemoveAccelerator(Keys.F9));
            Assert.IsFalse(frame.PressShortcut(Keys.F9));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => frame.AddAccelerator(Keys.Control, TestCommand.First));
        }

        [TestMethod]
        [DataRow(WFCDocumentMode.Mdi)]
        [DataRow(WFCDocumentMode.Tabbed)]
        public void TitleBarHasTheOrderOfMfc(WFCDocumentMode mode)
        {
            WFCDocTemplate template = AddTemplate();
            using FeatureFrame frame = Show(mode, frame => frame.PrefixTitle = false);
            frame.Text = "App";
            Assert.AreEqual("App", frame.Text);
            frame.NewDocument(template);
            Assert.AreEqual("App - Note1", frame.Text);
            frame.AddToTitle = false;
            Assert.AreEqual("App", frame.Text);
            frame.AddToTitle = true;
            frame.PrefixTitle = true;
            Assert.AreEqual("Note1 - App", frame.Text);
            if (mode != WFCDocumentMode.Mdi)
                return;

            // Windows adds the title of a maximized window.
            frame.ActiveMdiChild!.WindowState = FormWindowState.Maximized;
            Assert.AreEqual("App - [Note1]", frame.Text);
            frame.GetActiveDocument()!.SetModified();
            Assert.AreEqual("App - [Note1*]", frame.Text);
            frame.GetActiveDocument()!.SetModified(false);
            frame.NewDocument(template);
            Assert.AreEqual("App - [Note2]", frame.Text);
            frame.ActiveMdiChild!.WindowState = FormWindowState.Normal;
            Assert.AreEqual("Note2 - App", frame.Text);
        }

        [TestMethod]
        public void MdiWindowsHaveTheDefaultSizeOfWindows()
        {
            WFCDocTemplate template = AddTemplate();
            using FeatureFrame frame = Show(WFCDocumentMode.Mdi, frame => frame.ClientSize = new Size(900, 600));
            frame.NewDocument(template);
            Size area = frame.Controls.OfType<MdiClient>().Single().ClientSize;
            Form child = frame.ActiveMdiChild!;
            // Windows chooses the size, which is most of the area. A form of Windows Forms has 300 by 300 pixels.
            Assert.IsTrue(child.Width > area.Width / 2 && child.Width < area.Width, $"{child.Size} in {area}");
            Assert.IsTrue(child.Height > area.Height / 3 && child.Height < area.Height, $"{child.Size} in {area}");
            Assert.AreEqual(child.ClientSize, frame.GetActiveView()!.Size);
        }

        [TestMethod]
        public void ViewToolBarTogglesTheMainToolBar()
        {
            AddTemplate();
            WFCToolBar own = new() { Name = "Own", Title = "Own" };
            own.SetButtons(TestCommand.First);
            using FeatureFrame frame = Show(WFCDocumentMode.Tabbed, frame => frame.DockControlBar(own));
            ToolStripMenuItem menu = new("Test");
            ToolStripMenuItem item = frame.AddMenuCommand(menu, WFCCommand.ViewToolBar, "Toolbar");
            ToolStripMenuItem list = frame.AddMenuCommand(menu, WFCCommand.ViewToolBars, "Toolbars");
            frame.MainMenuStrip!.Items.Add(menu);
            AssertChecked(true);
            Assert.AreEqual(0, item.DropDownItems.Count);
            Assert.AreNotEqual(0, list.DropDownItems.Count);
            item.PerformClick();
            Assert.IsFalse(frame.StandardToolBar.ToolBarCtrl.Visible);
            Assert.IsTrue(own.ToolBarCtrl.Visible);
            AssertChecked(false);
            item.PerformClick();
            Assert.IsTrue(frame.StandardToolBar.ToolBarCtrl.Visible);

            frame.UseStandardBars = false;
            frame.ExecuteCommand(WFCCommand.ViewToolBar);
            Assert.IsFalse(own.ToolBarCtrl.Visible);

            void AssertChecked(bool expected)
            {
                menu.ShowDropDown();
                Assert.IsTrue(item.Enabled);
                Assert.AreEqual(expected, item.Checked);
                menu.HideDropDown();
            }
        }

        [TestMethod]
        [DataRow(WFCToolBarButtonStyle.Button)]
        [DataRow(WFCToolBarButtonStyle.DropDown)]
        public void DisabledImagesHaveNoWhiteSquares(WFCToolBarButtonStyle style)
        {
            using Bitmap image = new(16, 16);
            using (Graphics graphics = Graphics.FromImage(image))
            {
                graphics.Clear(Color.White);
                graphics.FillRectangle(Brushes.Black, 0, 0, 8, 16);
            }
            using WFCToolBarCtrl toolBar = new() { Dock = DockStyle.None, AutoSize = false, Size = new Size(100, 30) };
            toolBar.AddButtons(new WFCToolBarButton { CommandId = 1, Image = image, Style = style });
            using Bitmap empty = Draw(toolBar, item => item.Available = false);
            using Bitmap disabled = Draw(toolBar, item => (item.Available, item.Enabled) = (true, false));
            using Bitmap enabled = Draw(toolBar, item => item.Enabled = true);
            Point center = new(toolBar.Items[0].Bounds.X + 2 + 8, toolBar.Items[0].Bounds.Y + toolBar.Items[0].Height / 2);
            (int left, int right) = (center.X - 4, center.X + 4);
#if WINDOWS // Majorsilence.Forms draws a faint square.
            Assert.AreEqual(empty.GetPixel(right, center.Y), disabled.GetPixel(right, center.Y), "White is invisible.");
#endif
            Assert.AreEqual(Color.White.ToArgb(), enabled.GetPixel(right, center.Y).ToArgb());
            Assert.IsTrue(disabled.GetPixel(left, center.Y).GetBrightness() < empty.GetPixel(left, center.Y).GetBrightness() - 0.2,
                "Black is visible.");
            Assert.AreEqual(Color.Black.ToArgb(), enabled.GetPixel(left, center.Y).ToArgb());
#if WINDOWS
            Assert.AreSame(image, toolBar.Items[0].Image);
#endif
        }

        private static Bitmap Draw(WFCToolBarCtrl toolBar, Action<ToolStripItem>? change = null)
        {
            change?.Invoke((ToolStripItem)toolBar.Items[0]);
            toolBar.PerformLayout();
            Bitmap bitmap = new(toolBar.Width, toolBar.Height);
            toolBar.DrawToBitmap(bitmap, new Rectangle(Point.Empty, toolBar.Size));
            return bitmap;
        }

        [TestMethod]
        public void SeparatorsCanBeGaps()
        {
            using WFCToolBarCtrl toolBar = new() { Dock = DockStyle.None, AutoSize = false, Size = new Size(100, 30) };
            toolBar.AddButtons(new WFCToolBarButton { CommandId = 1, Text = "A" }, WFCToolBarButton.Separator());
            Assert.IsTrue(HasLine());
            toolBar.Flat = false;
            Assert.IsFalse(HasLine());

            bool HasLine()
            {
                using Bitmap bitmap = Draw(toolBar);
                Rectangle bounds = toolBar.Items[1].Bounds;
                int y = bounds.Y + bounds.Height / 2;
                return Enumerable.Range(bounds.X, bounds.Width).Select(x => bitmap.GetPixel(x, y)).Distinct().Count() > 1;
            }
        }

#if WINDOWS
        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ToolBarIsDraggedByItsEmptyParts(bool gripper)
        {
            const int WM_MOUSEMOVE = 0x200;
            const int WM_LBUTTONDOWN = 0x201;
            const int WM_LBUTTONUP = 0x202;
            AddTemplate();
            WFCToolBar toolBar = new() { Name = "Test", Title = "Test" };
            toolBar.SetButtons(TestCommand.First, null, TestCommand.Second);
            WFCReBarBand band = null!;
            using FeatureFrame frame = Show(WFCDocumentMode.Tabbed, frame =>
            {
                band = frame.DockControlBar(toolBar);
                band.ShowGripper = gripper;
            });
            Point original = Cursor.Position;
            try
            {
                Drag(0);
                Assert.IsFalse(band.IsFloating, "A button does not drag the toolbar.");
                frame.GetReBar(DockStyle.Top).Locked = true;
                Drag(1);
                Assert.IsFalse(band.IsFloating, "The toolbars are locked.");
                frame.GetReBar(DockStyle.Top).Locked = false;
                Drag(1);
                Assert.IsTrue(band.IsFloating);
            }
            finally
            {
                Cursor.Position = original;
            }

            void Drag(int index)
            {
                WFCToolBarCtrl ctrl = toolBar.ToolBarCtrl;
                Rectangle bounds = ctrl.GetItemRect(index);
                Point start = new(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
                Cursor.Position = ctrl.PointToScreen(start);
                SendMessage(ctrl.Handle, WM_LBUTTONDOWN, 1, start.Y << 16 | start.X);
                Cursor.Position = frame.PointToScreen(new Point(300, 300));
                PostMessage(frame.Handle, WM_MOUSEMOVE, 1, 0);
                Application.DoEvents();
                PostMessage(frame.Handle, WM_LBUTTONUP, 0, 0);
                Application.DoEvents();
            }
        }

        [DllImport("user32.dll")]
        private static extern nint GetLastActivePopup(nint window);

        [DllImport("user32.dll", EntryPoint = "PostMessageW")]
        private static extern bool PostMessage(nint window, int message, nint wParam, nint lParam);

        [TestMethod]
        public void PrintSetupAppliesToPrintJobs()
        {
            PrinterSettings printer = new();
            if (!printer.IsValid)
                Assert.Inconclusive("There is no printer.");
            _ = AddTemplate<PrintView>("Print", ".print");
            using FeatureFrame frame = Show(WFCDocumentMode.Mdi);
            PrintView.Jobs.Clear();

            // The user accepts the dialog of Windows.
            using Timer timer = new() { Interval = 200 };
            nint owner = frame.Handle;
            timer.Tick += (_, _) =>
            {
                if (GetLastActivePopup(owner) is var dialog && dialog != owner)
                    PostMessage(dialog, 0x111, 1, 0);
            };
            timer.Start();
            Assert.IsTrue(frame.ExecuteCommand(WFCCommand.FilePrintSetup));
            timer.Stop();
            Assert.IsNotNull(app.PageSettings, "The dialog was not accepted.");
            Assert.AreEqual(printer.PrinterName, app.PageSettings.PrinterSettings.PrinterName);

            app.PageSettings.Landscape = true;
            string file = CreateFile("job.print");
            Assert.IsTrue(app.ProcessShellCommand(new WFCCommandLineInfo { ShellCommand = WFCShellCommand.FilePrint, FileName = file }));
            CollectionAssert.AreEqual(new[] { (printer.PrinterName, true, 70) }, PrintView.Jobs);
        }
#endif
    }
}
