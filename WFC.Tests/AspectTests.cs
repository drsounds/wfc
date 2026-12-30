using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>Tests services, features, concepts, plugins, and preferences.</summary>
    [STATestClass]
    public class AspectTests
    {
        private sealed class App : WFCApp
        {
            public App(string directory)
            {
                ProfileDirectory = directory;
                AddDocTemplate(Template("Note"));
            }

            public override bool InitInstance() => true;
        }

        private enum Mode { Fast, Slow }

        private interface IGreeter
        {
            string Greet();
        }

        private sealed class Greeter(List<string> log) : WFCService, IGreeter
        {
            public string Greet() => "Hello";
            protected override void OnRegister(WFCAspectManager manager) => log.Add("register");
            protected override void OnStart() => log.Add("start");
            protected override void OnStop() => log.Add("stop");
            protected override void OnUnregister() => log.Add("unregister");
        }

        private sealed class Failing : WFCService
        {
            protected override void OnStart() => throw new InvalidOperationException("No connection.");
        }

        private sealed class Pane : WFCDockablePane
        {
            public Pane() => Name = Text = "PluginPane";
        }

        private sealed class Feature : WFCFeature
        {
            public Feature()
            {
                Command = RegisterCommand("Run");
                Wide = AddPreference("Wide", "Wide", false);
                Size = AddPreference("Size", "Size", 3);
                Label = AddPreference("Label", "Label", "x");
                Speed = AddPreference("Speed", "Speed", Mode.Fast);
                CommandMap.OnCommand(Command, () => Executed++);
            }

            public WFCCommand Command { get; }
            public WFCPreference<bool> Wide { get; }
            public WFCPreference<int> Size { get; }
            public WFCPreference<string> Label { get; }
            public WFCPreference<Mode> Speed { get; }
            public int Executed { get; private set; }
            public int Detached { get; private set; }

            protected override void OnAttachFrame(WFCFrameContext context)
            {
                context.AddMenuCommand("Tools", Command, "Run", Keys.Control | Keys.R);
                context.AddMenuCommand("&Edit", Command, "Run from Edit");
                context.AddAccelerator(Keys.F9, Command);
                WFCToolBar toolBar = new() { Name = "PluginBar", Title = "Plugin" };
                toolBar.ToolBarCtrl.AddButtons(new WFCToolBarButton { Command = Command, Text = "Run" });
                context.AddToolBar(toolBar);
                context.AddPane(new Pane(), DockStyle.Right);
                context.OnDetach(() => Detached++);
            }
        }

        private sealed class Concept(params WFCAspect[] aspects) : WFCConcept
        {
            public WFCDocTemplate Type { get; } = Template("Plugin Document");
            public bool Deactivated { get; private set; }

            protected override void OnActivate(WFCAspectContext context)
            {
                context.AddDocTemplate(Type);
                foreach (WFCAspect aspect in aspects)
                    context.Register(aspect);
            }

            protected override void OnDeactivate() => Deactivated = true;
        }

        private sealed class Plugin(params WFCAspect[] aspects) : WFCPlugin
        {
            protected override void OnActivate(WFCAspectContext context)
            {
                foreach (WFCAspect aspect in aspects)
                    context.Register(aspect);
            }
        }

        private abstract class Importer : WFCAspect;
        private sealed class TextImporter : Importer;
        private sealed class ImporterManager(WFCApp app) : WFCAspectManager<Importer>(app)
        {
            public int Registered { get; private set; }
            protected override void OnRegistered(Importer aspect) => Registered++;
        }

        private readonly string directory = Directory.CreateTempSubdirectory("wfc").FullName;

        [TestCleanup]
        public void Cleanup() => Directory.Delete(directory, true);

        private static WFCDocTemplate Template(string title) => new WFCMultiDocTemplate<TestDocument, TestView>
        {
            Icon = SystemIcons.Application,
            Title = title,
            Description = title
        };

        private static WFCFrame Show(WFCApp app, Action<WFCFrame>? initialize = null)
        {
            WFCFrame frame = new(WFCDocumentMode.Tabbed) { App = app, ClientSize = new Size(900, 600) };
            initialize?.Invoke(frame);
            frame.Show();
            Application.DoEvents();
            return frame;
        }

        private static string[] MenuItems(MenuStrip menu, string name) => menu.Items.OfType<ToolStripMenuItem>()
            .Where(item => item.Text!.Replace("&", "") == name)
            .SelectMany(item => item.DropDownItems.OfType<ToolStripMenuItem>()).Select(item => item.Text!).ToArray();

        private static string[] Menus(MenuStrip menu) =>
            menu.Items.OfType<ToolStripMenuItem>().Select(item => item.Text!.Replace("&", "")).ToArray();

        [TestMethod]
        public void AnApplicationWithoutAspectsIsUnchanged()
        {
            using WFCFrame frame = Show(new App(directory));
            CollectionAssert.AreEqual(new[] { "File", "Edit", "View", "Window", "Help" }, Menus(frame.MainMenuStrip!));
            Assert.IsFalse(File.Exists(Path.Combine(directory, "Preferences.json")));
        }

        [TestMethod]
        public void ServicesFollowTheApplication()
        {
            App app = new(directory);
            List<string> log = new();
            Greeter greeter = new(log);
            app.Services.Register(greeter);
            CollectionAssert.AreEqual(new[] { "register" }, log);
            Assert.AreEqual("Hello", app.Services.GetFirst<IGreeter>()!.Greet());
            Assert.AreEqual(1, app.Services.GetAll<IGreeter>().Count);
            Assert.AreSame(greeter, app.Services.Get(typeof(Greeter).FullName!));
            Assert.ThrowsExactly<InvalidOperationException>(() => app.Services.Register(new Greeter(log)));

            using WFCFrame frame = Show(app);
            Assert.IsTrue(greeter.IsRunning);
            frame.Close();
            CollectionAssert.AreEqual(new[] { "register", "start", "stop", "unregister" }, log);
            Assert.IsNull(greeter.App);
        }

        [TestMethod]
        public void AFailingServiceOfTheApplicationIsNotRegistered()
        {
            App app = new(directory);
            using WFCFrame frame = Show(app);
            Failing failing = new();
            Assert.ThrowsExactly<InvalidOperationException>(() => app.Services.Register(failing));
            Assert.AreEqual(0, app.Services.All.Count);
            Assert.IsNull(failing.App);
        }

        [TestMethod]
        public void DisablingAPluginRemovesEverything()
        {
            App app = new(directory);
            Feature feature = new();
            Concept concept = new(feature);
            Plugin plugin = new(concept);
            app.Plugins.Register(plugin);
            Assert.AreSame(plugin, feature.Plugin);
            Assert.AreSame(plugin, concept.Type.Plugin);

            using WFCFrame frame = Show(app);
            MenuStrip menu = frame.MainMenuStrip!;
            CollectionAssert.AreEqual(new[] { "File", "Edit", "View", "Tools", "Window", "Help" }, Menus(menu));
            CollectionAssert.AreEqual(new[] { "Run", "&Preferences..." }, MenuItems(menu, "Tools"));
            CollectionAssert.Contains(MenuItems(menu, "Edit"), "Run from Edit");
            Assert.AreEqual(1, frame.Panes.Count);
            int bands = frame.GetReBar(DockStyle.Top).Bands.Count;
            Assert.IsTrue(frame.ExecuteCommand(feature.Command));
            Assert.AreEqual(1, feature.Executed);
            frame.NewDocument(app.DocTemplates[0]);
            frame.NewDocument(concept.Type);

            Assert.IsTrue(app.Plugins.SetEnabled(plugin, false));
            Assert.IsTrue(concept.Deactivated);
            Assert.AreEqual(1, feature.Detached);
            Assert.AreEqual(0, app.Features.All.Count + app.Concepts.All.Count);
            Assert.AreEqual(1, app.DocTemplates.Count);
            Assert.AreEqual("Note1", frame.GetActiveDocument()!.Title);
            Assert.AreEqual(0, frame.Panes.Count);
            Assert.AreEqual(bands - 1, frame.GetReBar(DockStyle.Top).Bands.Count);
            CollectionAssert.AreEqual(new[] { "&Preferences..." }, MenuItems(menu, "Tools"));
            CollectionAssert.DoesNotContain(MenuItems(menu, "Edit"), "Run from Edit");
            Assert.IsFalse(frame.ExecuteCommand(feature.Command));
            Assert.IsFalse(frame.RemoveAccelerator(Keys.F9));

            Assert.IsTrue(app.Plugins.SetEnabled(plugin, true));
            Assert.AreEqual(1, frame.Panes.Count);
            Assert.AreEqual(bands, frame.GetReBar(DockStyle.Top).Bands.Count);
            Assert.IsTrue(frame.ExecuteCommand(feature.Command));
        }

        [TestMethod]
        public void AReenabledPluginKeepsItsLayout()
        {
            App app = new(directory);
            Plugin plugin = new(new Feature());
            app.Plugins.Register(plugin);
            using WFCFrame frame = Show(app);
            frame.DockPane(frame.Panes[0], DockStyle.Left);
            app.Plugins.SetEnabled(plugin, false);
            app.Plugins.SetEnabled(plugin, true);
            Assert.AreEqual(DockStyle.Left, frame.Panes[0].DockSide);
        }

        [TestMethod]
        public void DisabledPluginsAndPreferencesAreSaved()
        {
            App app = new(directory);
            Feature feature = new();
            Plugin plugin = new();
            app.Features.Register(feature);
            app.Plugins.Register(plugin);
            int changes = 0;
            feature.Size.ValueChanged += (_, _) => changes++;
            feature.Wide.Value = true;
            feature.Size.Value = 7;
            feature.Size.Value = 7;
            feature.Label.Value = "å";
            feature.Speed.Value = Mode.Slow;
            Assert.AreEqual(1, changes);
            Assert.IsTrue(app.Plugins.SetEnabled(plugin, false));

            App next = new(directory);
            Feature loaded = new();
            Plugin loadedPlugin = new(new Concept());
            next.Features.Register(loaded);
            next.Plugins.Register(loadedPlugin);
            Assert.IsTrue(loaded.Wide.Value);
            Assert.AreEqual(7, loaded.Size.Value);
            Assert.AreEqual("å", loaded.Label.Value);
            Assert.AreEqual(Mode.Slow, loaded.Speed.Value);
            Assert.IsFalse(loadedPlugin.IsEnabled || loadedPlugin.IsActive);
            Assert.AreEqual(0, next.Concepts.All.Count);

            File.WriteAllText(Path.Combine(directory, "Preferences.json"), "{ broken");
            Feature unreadable = new();
            new App(directory).Features.Register(unreadable);
            Assert.AreEqual(3, unreadable.Size.Value);
        }

        [TestMethod]
        public void AFailingPluginDoesNotStopTheApplication()
        {
            App app = new(directory);
            // The first plugin only fails when the services start.
            Concept concept = new(new Failing());
            Plugin late = new(concept);
            app.Plugins.Register(late);
            Assert.IsTrue(late.IsActive);
            using WFCFrame frame = Show(app);
            Assert.IsFalse(late.IsActive);
            Assert.IsTrue(late.IsEnabled);
            Assert.AreEqual("No connection.", late.Error!.Message);
            Assert.AreEqual(0, app.Concepts.All.Count + app.Services.All.Count);
            Assert.AreEqual(1, app.DocTemplates.Count);
            Assert.IsFalse(app.Plugins.SetEnabled(late, true));
        }

        [TestMethod]
        public void PluginsCanContributeAspectsThatOnlyTheApplicationKnows()
        {
            App app = new(directory);
            Plugin plugin = new(new TextImporter());
            app.Plugins.Register(plugin);
            Assert.IsNotNull(plugin.Error);

            ImporterManager importers = new(app);
            app.AddAspectManager(importers);
            Assert.AreSame(importers, app.GetAspectManager<Importer>());
            Assert.IsTrue(app.Plugins.SetEnabled(plugin, true));
            Assert.AreEqual(1, importers.Registered);
            Assert.AreSame(plugin, importers.All.Single().Plugin);
            Assert.ThrowsExactly<InvalidOperationException>(() => app.AddAspectManager(new ImporterManager(app)));
        }

        [TestMethod]
        public void MenusOfDocumentTypesGetTheItemsToo()
        {
            App app = new(directory);
            app.Features.Register(new Feature());
            app.DocTemplates[0].MenuFactory = _ =>
            {
                MenuStrip menu = new();
                menu.Items.Add(new ToolStripMenuItem("File"));
                return menu;
            };
            using WFCFrame frame = Show(app);
            frame.NewDocument(app.DocTemplates[0]);
            MenuStrip shown = frame.Controls.OfType<MenuStrip>().Single();
            CollectionAssert.AreEqual(new[] { "Run", "&Preferences..." }, MenuItems(shown, "Tools"));
        }

        [TestMethod]
        public void CommandNumbersAreStable()
        {
            int id = WFCCommandId.Register("a");
            Assert.AreEqual(id, WFCCommandId.Register("a"));
            Assert.AreNotEqual(id, WFCCommandId.Register("b"));
            // FNV-1a of "a" is 0xE40C292C. The user's toolbars contain these numbers.
            Assert.AreEqual(0x640C292C, id);
        }

        [TestMethod]
        public void PluginsAreLoadedFromFiles()
        {
            App app = new(directory);
            string plugins = Path.Combine(directory, "Plugins");
            Directory.CreateDirectory(plugins);
            string source = Path.Combine(AppContext.BaseDirectory, "Plugins", "WFC.Example.Plugin.dll");
            // Not a plugin, so it is ignored. The other one is meant to be a plugin because of its folder.
            File.WriteAllText(Path.Combine(plugins, "native.dll"), "x");
            Directory.CreateDirectory(Path.Combine(plugins, "Broken"));
            File.WriteAllText(Path.Combine(plugins, "Broken", "Broken.dll"), "x");
            app.Plugins.Directories.Add(Path.GetDirectoryName(source)!);
            app.Plugins.Directories.Add(plugins);
            app.Plugins.Directories.Add(Path.Combine(directory, "Missing"));
            app.Plugins.LoadPlugins();

            WFCPlugin plugin = app.Plugins.All.Single();
            Assert.IsNull(plugin.Error);
            Assert.AreEqual("Word Count", plugin.Title);
            Assert.AreEqual("1.0.0", plugin.Version);
            Assert.AreEqual(source, plugin.FilePath);
            Assert.IsNotNull(plugin.Icon);
            Assert.AreEqual("Broken.dll", Path.GetFileName(app.Plugins.LoadErrors.Single().FilePath));
            Assert.ThrowsExactly<InvalidOperationException>(() => app.Plugins.Load(source));
            Assert.ThrowsExactly<InvalidOperationException>(() => app.Plugins.Load(typeof(WFCApp).Assembly.Location));

            using WFCFrame frame = Show(app);
            Assert.AreEqual("Word Count", frame.Panes.Single().Text);
            CollectionAssert.AreEqual(new[] { "&Count Words", "&Preferences..." }, MenuItems(frame.MainMenuStrip!, "Tools"));
        }

        [TestMethod]
        public void ThePreferencesDialogChangesPluginsAndSettings()
        {
            App app = new(directory);
            Feature feature = new();
            Plugin plugin = new(new Concept());
            app.Features.Register(feature);
            app.Plugins.Register(plugin);
            using WFCFrame frame = Show(app);

            using WFCPreferencesDialog dialog = new(app);
            dialog.Show();
            Application.DoEvents();
            CheckedListBox list = Find<CheckedListBox>(dialog, "Plugins");
            Assert.IsTrue(list.GetItemChecked(0));
            StringAssert.Contains(Find<Label>(dialog, "Details").Text, "Adds: Concept, Plugin Document");
            Find<TabControl>(dialog, null).SelectedIndex = 1;
            Find<CheckBox>(dialog, "Wide").Checked = true;
            Find<NumericUpDown>(dialog, "Size").Value = 9;
            Find<TextBox>(dialog, "Label").Text = "y";
            Find<ComboBox>(dialog, "Speed").SelectedIndex = 1;
            list.SetItemChecked(0, false);
            dialog.DialogResult = DialogResult.OK;
            dialog.Close();

            Assert.IsTrue(feature.Wide.Value);
            Assert.AreEqual(9, feature.Size.Value);
            Assert.AreEqual("y", feature.Label.Value);
            Assert.AreEqual(Mode.Slow, feature.Speed.Value);
            Assert.IsFalse(plugin.IsActive);
        }

        private static T Find<T>(Form form, string? name) where T : Control =>
            Descendants(form.Controls).OfType<T>().First(control => name is null || control.Name == name);

        private static IEnumerable<Control> Descendants(Control.ControlCollection controls) =>
            controls.Cast<Control>().SelectMany(control => Descendants(control.Controls).Prepend(control));
    }
}
