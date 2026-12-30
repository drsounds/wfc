using System.ComponentModel;
using System.ComponentModel.Design;

namespace DrSounds.WFC
{
    /// <summary>
    /// Adds a <b>CommandId</b> property to menu items and toolbar buttons in the Windows Forms designer, like the
    /// identifier in an MFC resource. Place one on a <see cref="WFCFrame"/> or <see cref="WFCView"/>.
    /// </summary>
    /// <remarks>
    /// Items with a command need no <c>Click</c> handler, and are enabled, checked, and disabled by the command route of the
    /// frame. Items without one work as in any Windows Forms application.
    /// </remarks>
    [ProvideProperty("CommandId", typeof(ToolStripItem))]
    [ToolboxItem(true)]
    [Description("Connects menu items and toolbar buttons to the commands of a WFC frame.")]
    public class WFCCommandProvider : Component, IExtenderProvider, ISupportInitialize
    {
        private readonly Dictionary<ToolStripItem, Enum> commands = new();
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
        public ContainerControl? ContainerControl { get; set; }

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
                    item.Disposed -= Item_Disposed;
                    frame?.DisconnectDesignedItem(item);
                }
                return;
            }
            if (commands.TryAdd(item, command))
                item.Disposed += Item_Disposed;
            commands[item] = command;
            frame?.ConnectDesignedItem(item, command);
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
                target.ConnectDesignedItem(item, command);
        }

        private void Item_Disposed(object? sender, EventArgs e) => commands.Remove((ToolStripItem)sender!);
    }

    /// <summary>
    /// Marks an enum with commands, so that the Windows Forms designer lists its values for the <b>CommandId</b> property
    /// of <see cref="WFCCommandProvider"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Enum)]
    public sealed class WFCCommandsAttribute : Attribute;
}
