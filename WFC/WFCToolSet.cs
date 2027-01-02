using System.Collections.ObjectModel;

namespace DrSounds.WFC
{
    /// <summary>
    /// The tools that a <see cref="WFCToolBox"/> shows for a document type or a view. A new set contains
    /// <see cref="WFCTool.Pointer"/>; call <see cref="Collection{T}.Clear"/> first to do without it.
    /// </summary>
    public class WFCToolSet : Collection<WFCTool>
    {
        private WFCTool? defaultTool;

        /// <summary>Initializes a set with the pointer.</summary>
        public WFCToolSet() : this(null)
        {
        }

        /// <summary>Initializes a set with the pointer.</summary>
        /// <param name="name">
        /// The name under which the toolbox saves how the user has customized the set, or null for the document type or the
        /// view that has the set.
        /// </param>
        public WFCToolSet(string? name)
        {
            Name = name;
            Items.Add(WFCTool.Pointer);
        }

        /// <summary>Occurs when a tool is added or removed.</summary>
        internal event EventHandler? Changed;

        /// <summary>Gets the name under which the toolbox saves how the user has customized the set, or null.</summary>
        public string? Name { get; }

        /// <summary>Gets or sets the tool that is active until the user chooses another. The default is the first one.</summary>
        /// <exception cref="ArgumentException">The set does not contain the tool.</exception>
        public WFCTool DefaultTool
        {
            get => defaultTool ?? this.FirstOrDefault(tool => !tool.IsSeparator) ?? WFCTool.Pointer;
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                if (value.IsSeparator || !Contains(value))
                    throw new ArgumentException("The set does not contain the tool.", nameof(value));
                defaultTool = value;
            }
        }

        /// <summary>Whether the set has more than the pointer.</summary>
        internal bool HasTools => this.Any(tool => !tool.IsPointer && !tool.IsSeparator);

        internal WFCTool? Find(int commandId) => this.FirstOrDefault(tool => !tool.IsSeparator && tool.CommandId == commandId);

        /// <inheritdoc/>
        protected override void InsertItem(int index, WFCTool item)
        {
            Check(item, null);
            base.InsertItem(index, item);
            OnChanged();
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, WFCTool item)
        {
            Check(item, this[index]);
            base.SetItem(index, item);
            OnChanged();
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            OnChanged();
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            base.ClearItems();
            OnChanged();
        }

        private void Check(WFCTool item, WFCTool? replaced)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (!item.IsSeparator && this.Any(tool => tool != replaced && tool.Id == item.Id))
                throw new ArgumentException($"The set already contains a tool with the identifier '{item.Id}'.", nameof(item));
        }

        private void OnChanged()
        {
            if (defaultTool is not null && !Contains(defaultTool))
                defaultTool = null;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
