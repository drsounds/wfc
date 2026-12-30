using System.ComponentModel;
using System.ComponentModel.Design;

namespace DrSounds.WFC
{
    /// <summary>
    /// Adds the properties <b>CommandId</b> and <b>Prompt</b> to menu items and toolbar buttons in the Windows Forms designer, like the
    /// identifier in an MFC resource. Place one on a <see cref="WFCFrame"/> or <see cref="WFCView"/>.
    /// </summary>
    /// <remarks>
    /// Items with a command need no <c>Click</c> handler, and are enabled, checked, and disabled by the command route of the
    /// frame. Items without one work as in any Windows Forms application.
    /// </remarks>
    [ProvideProperty("CommandId", typeof(ToolStripItem))]
    [ProvideProperty("Prompt", typeof(ToolStripItem))]
    [ToolboxItem(true)]
    [Description("Connects menu items and toolbar buttons to the commands of a WFC frame.")]
    public class WFCCommandProvider : Component, IExtenderProvider, ISupportInitialize
    {
        private readonly Dictionary<ToolStripItem, Enum> commands = new();
        private readonly Dictionary<ToolStripItem, string> prompts = new();
        private WFCFrame? frame;

        /// <summary>Initializes the component.</summary>
        public WFCCommandProvider()
        {
        }

        /// <summary>Initializes the component and adds it to a container.</summary>
        /// <param name="container">The container that disposes the component.</param>
        public WFCCommandProvider(IContainer container)
        {
            ArgumentNullException.ThrowIfNull(container);
            container.Add(this);
        }

        /// <summary>
        /// Gets or sets the <see cref="WFCFrame"/> or <see cref="WFCView"/> with the items. The designer sets this.
        /// </summary>
        [DefaultValue((string?)null)]
        [Browsable(false)]
#if WINDOWS
        public ContainerControl? ContainerControl { get; set; }
#else
        // A form of Majorsilence.Forms is not a ContainerControl.
        public Component? ContainerControl { get; set; }
#endif

        /// <inheritdoc/>
        public override ISite? Site
        {
            get => base.Site;
            set
            {
                base.Site = value;
                if (value?.GetService(typeof(IDesignerHost)) is IDesignerHost { RootComponent: ContainerControl root })
                    ContainerControl = root;
            }
        }

        /// <summary>Gets the command of an item.</summary>
        /// <param name="item">The menu item or toolbar button.</param>
        /// <returns>The command, or null if the item has none.</returns>
        [Category("WFC")]
        [Description("The command that the item executes. List your own commands by putting [WFCCommands] on their enum.")]
        [DefaultValue((string?)null)]
        [TypeConverter(typeof(WFCCommandConverter))]
        public Enum? GetCommandId(ToolStripItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return commands.GetValueOrDefault(item);
        }

        /// <summary>Sets the command of an item.</summary>
        /// <param name="item">The menu item or toolbar button.</param>
        /// <param name="command">
        /// A value of <see cref="WFCCommand"/> or of an enum of the application, or null for no command.
        /// </param>
        public void SetCommandId(ToolStripItem item, Enum? command)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (command is null || WFCCommandId.From(command) == 0)
            {
                if (commands.Remove(item))
                {
                    if (!prompts.ContainsKey(item))
                        WFCPlatform.RemoveDisposed(item, Item_Disposed);
                    frame?.DisconnectDesignedItem(item);
                }
                return;
            }
            if (commands.TryAdd(item, command) && !prompts.ContainsKey(item))
                WFCPlatform.AddDisposed(item, Item_Disposed);
            commands[item] = command;
            frame?.ConnectDesignedItem(item, command);
            ApplyPrompt(item);
        }

        /// <summary>Gets the description of the command of an item.</summary>
        /// <param name="item">The menu item or toolbar button.</param>
        /// <returns>The description, or null if it is not set here.</returns>
        [Category("WFC")]
        [Description("The description of the command for the status bar. A second line is the tooltip of its toolbar buttons.")]
        [DefaultValue((string?)null)]
        [Localizable(true)]
        [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a",
            "System.Drawing.Design.UITypeEditor, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a")]
        public string? GetPrompt(ToolStripItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return prompts.GetValueOrDefault(item);
        }

        /// <summary>
        /// Sets the description of the command of an item, like the prompt of a menu item in an MFC resource. It applies to
        /// all items of the command, so set it for one of them.
        /// </summary>
        /// <param name="item">The menu item or toolbar button.</param>
        /// <param name="prompt">
        /// The text for <see cref="WFCFrame.SetMessageString"/>, with an optional tooltip on a second line, or null to remove it
        /// from the design.
        /// </param>
        public void SetPrompt(ToolStripItem item, string? prompt)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (string.IsNullOrEmpty(prompt))
            {
                if (prompts.Remove(item) && !commands.ContainsKey(item))
                    WFCPlatform.RemoveDisposed(item, Item_Disposed);
                return;
            }
            if (prompts.TryAdd(item, prompt) && !commands.ContainsKey(item))
                WFCPlatform.AddDisposed(item, Item_Disposed);
            prompts[item] = prompt;
            ApplyPrompt(item);
        }

        private void ApplyPrompt(ToolStripItem item)
        {
            if (frame is not null && prompts.TryGetValue(item, out string? prompt)
                && commands.TryGetValue(item, out Enum? command))
                frame.SetMessageString(command, prompt);
        }

        bool IExtenderProvider.CanExtend(object extendee) => extendee is ToolStripItem and not ToolStripSeparator;

        void ISupportInitialize.BeginInit()
        {
        }

        /// <summary>The designer calls this at the end of <c>InitializeComponent</c>, when all items exist.</summary>
        void ISupportInitialize.EndInit()
        {
            if (DesignMode)
                return;
            if (ContainerControl is WFCFrame container)
            {
                container.DockDesignedToolBars();
                Connect(container);
            }
            else if (ContainerControl is WFCView view && !view.CommandProviders.Contains(this))
            {
                // A view is not in a frame yet.
                view.CommandProviders.Add(this);
            }
        }

        internal void Connect(WFCFrame target)
        {
            frame = target;
            foreach ((ToolStripItem item, Enum command) in commands.ToArray())
            {
                target.ConnectDesignedItem(item, command);
                ApplyPrompt(item);
            }
        }

        private void Item_Disposed(object? sender, EventArgs e)
        {
            commands.Remove((ToolStripItem)sender!);
            prompts.Remove((ToolStripItem)sender!);
        }
    }

    /// <summary>
    /// Marks an enum with commands, so that the Windows Forms designer lists its values for the <b>CommandId</b> property
    /// of <see cref="WFCCommandProvider"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Enum)]
    public sealed class WFCCommandsAttribute : Attribute;
}
