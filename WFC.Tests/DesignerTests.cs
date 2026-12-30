using System.CodeDom;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.ComponentModel.Design.Serialization;
using System.Reflection;
using System.Runtime.CompilerServices;
using DrSounds.WFC.Example;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>
    /// Opens frames and views in the designer of Windows Forms, edits them, and compiles the code that it writes. Visual
    /// Studio uses the same designer infrastructure.
    /// </summary>
    [STATestClass]
    public class DesignerTests
    {
        /// <summary>The loader that Visual Studio derives its own from, with CodeDOM instead of files.</summary>
        private sealed class Loader(CodeTypeDeclaration declaration) : CodeDomDesignerLoader
        {
            public CodeTypeDeclaration? Saved { get; private set; }

            protected override CodeDomProvider CodeDomProvider { get; } = new CSharpCodeProvider();

            protected override ITypeResolutionService TypeResolutionService { get; } = new TypeResolver();

            protected override CodeCompileUnit Parse() =>
                new() { Namespaces = { new CodeNamespace("Designed") { Types = { declaration } } } };

            protected override void Write(CodeCompileUnit unit) => Saved = unit.Namespaces[0].Types[0];

            public CodeTypeDeclaration Save()
            {
                Modified = true;
                Flush();
                return Saved!;
            }
        }

        private sealed class TypeResolver : ITypeResolutionService
        {
            private static Type? Find(string name) => Type.GetType(name, false)
                ?? new[] { typeof(WFCFrame).Assembly, typeof(ExampleFrame).Assembly, typeof(DesignSurface).Assembly }
                    .Concat(AppDomain.CurrentDomain.GetAssemblies())
                    .Select(assembly => assembly.GetType(name.Split(',')[0])).FirstOrDefault(type => type is not null);

            public Assembly? GetAssembly(AssemblyName name) => Assembly.Load(name);
            public Assembly? GetAssembly(AssemblyName name, bool throwOnError) => Assembly.Load(name);
            public string? GetPathOfAssembly(AssemblyName name) => Assembly.Load(name).Location;
            public Type? GetType(string name) => Find(name);
            public Type? GetType(string name, bool throwOnError) => Find(name);
            public Type? GetType(string name, bool throwOnError, bool ignoreCase) => Find(name);
            public void ReferenceAssembly(AssemblyName name) { }
        }

        private sealed class Surface(CodeTypeDeclaration declaration) : DesignSurface
        {
            public Loader Loader { get; } = new(declaration);

            /// <summary>Visual Studio saves resources, such as images, in a .resx file.</summary>
            public Surface AddResources()
            {
                ServiceContainer.AddService(typeof(IResourceService), new Resources());
                return this;
            }
        }

        private sealed class Resources : IResourceService
        {
            public System.Resources.IResourceReader? GetResourceReader(System.Globalization.CultureInfo info) => null;
            public System.Resources.IResourceWriter GetResourceWriter(System.Globalization.CultureInfo info) =>
                new System.Resources.ResXResourceWriter(new StringWriter());
        }

        private static DesignSurface Open(CodeTypeDeclaration declaration)
        {
            Surface surface = new Surface(declaration).AddResources();
            surface.BeginLoad(surface.Loader);
            string errors = string.Join(Environment.NewLine, surface.LoadErrors.Cast<object>());
            Assert.IsTrue(surface.IsLoaded, errors);
            Assert.AreEqual(string.Empty, errors);
            return surface;
        }

        private static DesignSurface Create(Type baseType) =>
            Open(new CodeTypeDeclaration("Designed")
            {
                BaseTypes = { baseType },
                Members = { new CodeMemberMethod { Name = "InitializeComponent" } }
            });

        private static IDesignerHost Host(DesignSurface surface) => (IDesignerHost)surface.GetService(typeof(IDesignerHost))!;

        private static CodeTypeDeclaration Save(DesignSurface surface) => ((Surface)surface).Loader.Save();

        private static string ToCode(CodeTypeDeclaration declaration)
        {
            using CSharpCodeProvider provider = new();
            using StringWriter writer = new();
            provider.GenerateCodeFromType(declaration, writer, new CodeGeneratorOptions { BracingStyle = "C" });
            return writer.ToString();
        }

        private static Type Compile(string code)
        {
            string trusted = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
            IEnumerable<string> paths = trusted.Split(Path.PathSeparator)
                .Append(typeof(WFCFrame).Assembly.Location).Append(typeof(ExampleFrame).Assembly.Location).Distinct();
            CSharpCompilation compilation = CSharpCompilation.Create($"Designed{Guid.NewGuid():N}",
                [CSharpSyntaxTree.ParseText(code)], paths.Select(path => MetadataReference.CreateFromFile(path)),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            using MemoryStream stream = new();
            Microsoft.CodeAnalysis.Emit.EmitResult result = compilation.Emit(stream);
            Assert.IsTrue(result.Success, string.Join(Environment.NewLine, result.Diagnostics) + code);
            return Assembly.Load(stream.ToArray()).GetTypes().First(type => type.Name is "Designed" or "ExampleFrame" or "ContactView");
        }

        private static WFCFrame Run(CodeTypeDeclaration declaration, WFCApp app)
        {
            WFCFrame frame = (WFCFrame)Activator.CreateInstance(Compile(ToCode(declaration)), true)!;
            frame.App = app;
            return frame;
        }

        private static void SetProperty(object component, string name, object? value)
        {
            PropertyDescriptor property = TypeDescriptor.GetProperties(component)[name]!;
            property.SetValue(component, value is string text && property.PropertyType != typeof(string)
                ? property.Converter.ConvertFromString(text) : value);
        }

        private static string SourcePath(string file, [CallerFilePath] string path = "") =>
            Path.Combine(Path.GetDirectoryName(path)!, "..", "WFC.Example", file);

        private static CodeTypeDeclaration Parse(string file) => DesignerFileParser.Parse(File.ReadAllText(SourcePath(file)),
            file.StartsWith("Contact") ? typeof(WFCFormView) : typeof(WFCFrame));

        [TestMethod]
        public void NewFrameSavesNothingAboutTheStandardBars()
        {
            using DesignSurface surface = Create(typeof(WFCFrame));
            string code = ToCode(Save(surface));
            Assert.IsFalse(code.Contains("MenuStrip"), code);
            Assert.IsFalse(code.Contains("ToolStrip"), code);
            Assert.IsFalse(code.Contains("SetChildIndex"), code);
            Assert.AreEqual(1, Host(surface).Container.Components.Count, "The frame must not show locked controls.");
        }

        [TestMethod]
        public void MenuAndToolBarAddedInDesignerWork()
        {
            CodeTypeDeclaration saved;
            using (DesignSurface surface = Create(typeof(WFCFrame)))
            {
                IDesignerHost host = Host(surface);
                WFCFrame root = (WFCFrame)host.RootComponent;
                SetProperty(root, nameof(WFCFrame.UseStandardBars), false);
                SetProperty(root, nameof(WFCFrame.DocumentMode), WFCDocumentMode.Sdi);
                SetProperty(root, "Text", "My application");
                WFCCommandProvider provider = (WFCCommandProvider)host.CreateComponent(typeof(WFCCommandProvider), "commandProvider1");
                Assert.AreSame(root, provider.ContainerControl);

                MenuStrip menu = (MenuStrip)host.CreateComponent(typeof(MenuStrip), "menuStrip1");
                ToolStripMenuItem edit = (ToolStripMenuItem)host.CreateComponent(typeof(ToolStripMenuItem), "editToolStripMenuItem");
                ToolStripMenuItem copy = (ToolStripMenuItem)host.CreateComponent(typeof(ToolStripMenuItem), "copyToolStripMenuItem");
                menu.Items.Add(edit);
                edit.DropDownItems.Add(copy);
                WFCToolBarCtrl bar = (WFCToolBarCtrl)host.CreateComponent(typeof(WFCToolBarCtrl), "mainToolBar");
                ToolStripButton button = (ToolStripButton)host.CreateComponent(typeof(ToolStripButton), "copyToolStripButton");
                button.Text = "Copy";
                button.Image = null;
                bar.Items.Add(button);
                root.Controls.Add(bar);
                root.Controls.Add(menu);
                // The toolbox does this when a menu is dropped on a form.
                SetProperty(root, nameof(WFCFrame.MainMenuStrip), menu);
                SetProperty(copy, "CommandId", "WFCCommand.EditCopy");
                SetProperty(button, "CommandId", "WFCCommand.EditCopy");
                saved = Save(surface);
            }

            // Open the saved code again, and remove, move, and change things.
            using (DesignSurface surface = Open(saved))
            {
                IDesignerHost host = Host(surface);
                WFCFrame root = (WFCFrame)host.RootComponent;
                Assert.IsFalse(root.UseStandardBars);
                Assert.AreEqual(WFCDocumentMode.Sdi, root.DocumentMode);
                Component copy = (Component)host.Container.Components["copyToolStripMenuItem"]!;
                Assert.AreEqual(WFCCommand.EditCopy, TypeDescriptor.GetProperties(copy)["CommandId"]!.GetValue(copy));
                SetProperty(copy, "CommandId", "(none)");
                SetProperty(copy, "CommandId", "ExampleCommand.WordWrap");
                WFCToolBarCtrl bar = (WFCToolBarCtrl)host.Container.Components["mainToolBar"]!;
                Assert.AreSame(root, bar.Parent, "Toolbars must stay editable in the designer.");
                SetProperty(bar, "Dock", DockStyle.Left);
                SetProperty(copy, "Prompt", "Wrap lines\r\nWrap");
                saved = Save(surface);
            }

            TestApp app = new();
            using WFCFrame frame = Run(saved, app);
            frame.Show();
            Application.DoEvents();
            Assert.AreEqual("Test - My application", frame.Text);
            Assert.AreEqual("menuStrip1", frame.MainMenuStrip!.Name);
            Assert.AreEqual(1, frame.Controls.OfType<MenuStrip>().Count());
            Assert.AreEqual(1, frame.GetReBar(DockStyle.Left).Bands.Count);
            Assert.AreEqual(0, frame.GetReBar(DockStyle.Top).Bands.Count);

            TestView view = (TestView)frame.GetActiveView()!;
            view.Copyable = true;
            WFCToolBar toolBar = frame.GetReBar(DockStyle.Left).Bands[0].ToolBar!;
            toolBar.UpdateCmdUI();
            Assert.IsTrue(toolBar.ToolBarCtrl.Items[0].Enabled);
            toolBar.ToolBarCtrl.Items[0].PerformClick();
            Assert.AreEqual(1, view.CopyCount);
            int wordWraps = 0;
            app.Map.OnCommand(ExampleCommand.WordWrap, () => wordWraps++);
            Assert.AreEqual("Wrap lines", frame.GetMessageString((int)ExampleCommand.WordWrap));
            Assert.AreEqual("Wrap", frame.GetToolTipString((int)ExampleCommand.WordWrap));
            ((ToolStripMenuItem)frame.MainMenuStrip.Items[0]).DropDownItems[0].PerformClick();
            Assert.AreEqual(1, wordWraps);
        }

        [TestMethod]
        public void ExampleFrameOpensAndSavesUnchanged()
        {
            using DesignSurface surface = Open(Parse("ExampleFrame.Designer.cs"));
            WFCFrame root = (WFCFrame)Host(surface).RootComponent;
            Assert.AreEqual("menuStrip1", root.MainMenuStrip!.Name);
            Assert.AreEqual(3, root.Controls.OfType<WFCToolBarCtrl>().Count());
            string first = ToCode(Save(surface));
            using DesignSurface again = Open(Save(surface));
            Assert.AreEqual(first, ToCode(Save(again)));
            foreach (string expected in new[]
            {
                "this.commandProvider1.SetCommandId(this.newToolStripMenuItem, DrSounds.WFC.WFCCommand.FileNew);",
                "this.commandProvider1.SetCommandId(this.wordWrapToolStripButton, DrSounds.WFC.Example.ExampleCommand.WordWrap);",
                "this.menuStrip1.MdiWindowListItem = this.windowToolStripMenuItem;",
                "this.editToolBar.StartsRow = false;",
                "this.commandProvider1.ContainerControl = this;",
                "this.commandProvider1.SetCommandId(this.capsPane, DrSounds.WFC.WFCCommand.IndicatorCaps);",
                "this.Controls.Add(this.statusBar1);",
                "((System.ComponentModel.ISupportInitialize)(this.commandProvider1)).EndInit();",
                "this.UseStandardBars = false;"
            })
                StringAssert.Contains(first, expected);
        }

        [TestMethod]
        public void BarsAreArrangedAroundDocumentsInDesigner()
        {
            using DesignSurface surface = Open(Parse("ExampleFrame.Designer.cs"));
            IDesignerHost host = Host(surface);
            WFCFrame root = (WFCFrame)host.RootComponent;
            Panel panel = (Panel)host.CreateComponent(typeof(Panel), "panel1");
            panel.Dock = DockStyle.Left;
            root.Controls.Add(panel);
            // As the designer does for controls of an inherited form.
            root.Controls.SetChildIndex(panel, 0);
            _ = surface.View;
            root.PerformLayout();
            Assert.IsInstanceOfType<MdiClient>(root.Controls[0]);
            Assert.AreEqual(0, root.MainMenuStrip!.Top);
            Assert.IsTrue(panel.Top >= root.MainMenuStrip.Height + 3 * 20, $"{panel.Bounds}");
        }

        [TestMethod]
        public void FormViewOpensAndSaves()
        {
            CodeTypeDeclaration declaration = Parse("ContactView.Designer.cs");
            using DesignSurface surface = Open(declaration);
            WFCFormView root = (WFCFormView)Host(surface).RootComponent;
            Assert.AreEqual(7, root.Controls.Count);
            string code = ToCode(Save(surface));
            StringAssert.Contains(code, "this.nameTextBox");
            Assert.IsFalse(code.Contains("AutoScrollMinSize"), code);
        }

        [TestMethod]
        public void CommandsAreListedInPropertyGrid()
        {
            using DesignSurface surface = Create(typeof(WFCFrame));
            IDesignerHost host = Host(surface);
            host.CreateComponent(typeof(WFCCommandProvider), "commandProvider1");
            IComponent item = host.CreateComponent(typeof(ToolStripMenuItem), "item1");
            _ = typeof(ExampleCommand).Assembly;
            string?[] names = TypeDescriptor.GetProperties(item)["CommandId"]!.Converter.GetStandardValues()!
                .Cast<object?>().Select(value => value?.ToString()).ToArray();
            CollectionAssert.Contains(names, "FileNew", string.Join(", ", names));
            CollectionAssert.Contains(names, "WordWrap", string.Join(", ", names));
            CollectionAssert.DoesNotContain(names, nameof(TestCommand.Unhandled));
            CollectionAssert.DoesNotContain(names, "None");
        }
    }

    /// <summary>Converts the statements that the designer writes to CodeDOM, like the parser of Visual Studio.</summary>
    internal static class DesignerFileParser
    {
        private static readonly Dictionary<string, string> Fields = new();

        public static CodeTypeDeclaration Parse(string code, Type baseType)
        {
            ClassDeclarationSyntax type = CSharpSyntaxTree.ParseText(code).GetRoot().DescendantNodes()
                .OfType<ClassDeclarationSyntax>().First();
            CodeTypeDeclaration declaration = new(type.Identifier.Text) { BaseTypes = { baseType } };
            Fields.Clear();
            foreach (FieldDeclarationSyntax field in type.Members.OfType<FieldDeclarationSyntax>())
            {
                string name = field.Declaration.Variables[0].Identifier.Text;
                string typeName = field.Declaration.Type.ToString();
                Fields.Add(name, typeName);
                declaration.Members.Add(new CodeMemberField(Resolve(typeName), name));
            }
            CodeMemberMethod method = new() { Name = "InitializeComponent", ReturnType = new CodeTypeReference(typeof(void)) };
            foreach (StatementSyntax statement in type.Members.OfType<MethodDeclarationSyntax>()
                .First(method => method.Identifier.Text == "InitializeComponent").Body!.Statements)
            {
                CodeStatement? converted = Convert(statement);
                if (converted is not null)
                    method.Statements.Add(converted);
            }
            declaration.Members.Add(method);
            return declaration;
        }

        private static CodeStatement? Convert(StatementSyntax statement)
        {
            // The resources of the example are not needed to test the structure.
            if (statement.ToString().Contains("resources"))
                return null;
            return ((ExpressionStatementSyntax)statement).Expression switch
            {
                AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.AddAssignmentExpression } => null,
                AssignmentExpressionSyntax assignment =>
                    new CodeAssignStatement(Convert(assignment.Left), Convert(assignment.Right)),
                ExpressionSyntax expression => new CodeExpressionStatement(Convert(expression))
            };
        }

        private static CodeExpression Convert(ExpressionSyntax expression)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    return Convert(parenthesized.Expression);
                case ThisExpressionSyntax:
                    return new CodeThisReferenceExpression();
                case LiteralExpressionSyntax literal:
                    return new CodePrimitiveExpression(literal.Token.Value);
                case CastExpressionSyntax cast:
                    return new CodeCastExpression(Resolve(cast.Type.ToString()), Convert(cast.Expression));
                case BinaryExpressionSyntax binary:
                    return new CodeBinaryOperatorExpression(Convert(binary.Left), CodeBinaryOperatorType.BitwiseOr, Convert(binary.Right));
                case ObjectCreationExpressionSyntax creation:
                    return new CodeObjectCreateExpression(Resolve(creation.Type.ToString()),
                        creation.ArgumentList!.Arguments.Select(argument => Convert(argument.Expression)).ToArray());
                case ArrayCreationExpressionSyntax array:
                    return new CodeArrayCreateExpression(Resolve(array.Type.ElementType.ToString()),
                        array.Initializer!.Expressions.Select(Convert).ToArray());
                case InvocationExpressionSyntax invocation:
                    CodeExpression[] arguments = invocation.ArgumentList.Arguments.Select(argument => Convert(argument.Expression)).ToArray();
                    return invocation.Expression is MemberAccessExpressionSyntax target
                        ? new CodeMethodInvokeExpression(Convert(target.Expression), target.Name.Identifier.Text, arguments)
                        : new CodeMethodInvokeExpression(new CodeThisReferenceExpression(), invocation.Expression.ToString(), arguments);
                case MemberAccessExpressionSyntax member:
                    return Find(member.Expression.ToString()) is { } type
                        ? new CodeFieldReferenceExpression(new CodeTypeReferenceExpression(type), member.Name.Identifier.Text)
                        : new CodePropertyReferenceExpression(Convert(member.Expression), member.Name.Identifier.Text);
                case IdentifierNameSyntax identifier:
                    return Fields.ContainsKey(identifier.Identifier.Text)
                        ? new CodeFieldReferenceExpression(new CodeThisReferenceExpression(), identifier.Identifier.Text)
                        : new CodePropertyReferenceExpression(new CodeThisReferenceExpression(), identifier.Identifier.Text);
                default:
                    throw new NotSupportedException(expression.ToString());
            }
        }

        private static Type Resolve(string name) => Find(name) ?? throw new NotSupportedException(name);

        private static Type? Find(string name) =>
            // A property such as AutoScaleMode has the name of its type.
            Fields.ContainsKey(name) ? null : new[]
            {
                typeof(WFCFrame), typeof(ExampleFrame), typeof(Form), typeof(Point), typeof(SystemColors), typeof(ContentAlignment), typeof(IContainer), typeof(Container)
            }.Select(known => known.Assembly.GetType(name.Contains('.') ? name : $"{known.Namespace}.{name}"))
            .FirstOrDefault(type => type is not null);
    }
}
