using System.Globalization;

namespace DrSounds.WFC
{
    /// <summary>A setting of a <see cref="WFCAspect"/> that the user can change in the Preferences dialog.</summary>
    public abstract class WFCPreference
    {
        private protected WFCPreference(WFCAspect aspect, string key, string title, string description)
        {
            Aspect = aspect;
            Key = key;
            Title = title;
            Description = description;
        }

        /// <summary>Gets the aspect that the setting belongs to.</summary>
        public WFCAspect Aspect { get; }

        /// <summary>Gets the name that the value is saved with.</summary>
        public string Key { get; }

        /// <summary>Gets the title for the user.</summary>
        public string Title { get; }

        /// <summary>Gets the description for the user.</summary>
        public string Description { get; }

        /// <summary>Gets the type of the value.</summary>
        public abstract Type ValueType { get; }

        /// <summary>Gets or sets the value without knowing its type.</summary>
        internal abstract object UntypedValue { get; set; }
    }

    /// <summary>A setting with a value of a certain type.</summary>
    /// <typeparam name="T"><see cref="bool"/>, <see cref="int"/>, <see cref="string"/>, or an enum.</typeparam>
    public sealed class WFCPreference<T> : WFCPreference where T : notnull
    {
        internal WFCPreference(WFCAspect aspect, string key, string title, T defaultValue, string description)
            : base(aspect, key, title, description)
        {
            if (typeof(T) != typeof(bool) && typeof(T) != typeof(int) && typeof(T) != typeof(string) && !typeof(T).IsEnum)
                throw new NotSupportedException($"A preference cannot be of type {typeof(T).Name}. Use bool, int, string, or an enum.");
            ArgumentNullException.ThrowIfNull(defaultValue);
            DefaultValue = defaultValue;
        }

        /// <summary>Occurs when the value changes.</summary>
        public event EventHandler? ValueChanged;

        /// <summary>Gets the value until the user chooses another one.</summary>
        public T DefaultValue { get; }

        /// <summary>
        /// Gets or sets the value, which is saved in the user's <see cref="WFCApp.ProfileDirectory"/> as readable text.
        /// </summary>
        /// <exception cref="InvalidOperationException">The value is set while the aspect is not registered.</exception>
        /// <remarks>While the aspect is not registered, this is the default.</remarks>
        public T Value
        {
            get => Aspect.App?.PreferenceStore.GetValue(Aspect.Id, Key) is { } text && TryParse(text, out T value)
                ? value
                : DefaultValue;
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WFCApp app = Aspect.App ?? throw new InvalidOperationException("The aspect is not registered.");
                if (EqualityComparer<T>.Default.Equals(Value, value))
                    return;
                app.PreferenceStore.SetValue(Aspect.Id, Key, Convert.ToString(value, CultureInfo.InvariantCulture)!);
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <inheritdoc/>
        public override Type ValueType => typeof(T);

        internal override object UntypedValue
        {
            get => Value;
            set => Value = (T)value;
        }

        private static bool TryParse(string text, out T value)
        {
            object? result = null;
            if (typeof(T) == typeof(string))
                result = text;
            else if (typeof(T) == typeof(bool))
                result = bool.TryParse(text, out bool flag) ? flag : null;
            else if (typeof(T) == typeof(int))
                result = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ? number : null;
            else if (Enum.TryParse(typeof(T), text, out object? member))
                result = member;
            value = result is T typed ? typed : default!;
            return result is T;
        }
    }
}
