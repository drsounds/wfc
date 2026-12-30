using System.ComponentModel;
using System.ComponentModel.Design;
using System.Globalization;
using System.Reflection;

namespace DrSounds.WFC
{
    /// <summary>Lists the commands of enums with <see cref="WFCCommandsAttribute"/> in the property grid.</summary>
    internal sealed class WFCCommandConverter : TypeConverter
    {
        private const string None = "(none)";

        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
            sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is not string text)
                return base.ConvertFrom(context, culture, value);
            text = text.Trim();
            if (text.Length == 0 || text == None)
                return null;
            return GetCommands(context).FirstOrDefault(command => ToText(command) == text)
                ?? GetCommands(context).FirstOrDefault(command =>
                    string.Equals(command.ToString(), text, StringComparison.OrdinalIgnoreCase))
                ?? throw new FormatException(
                    $"There is no command '{text}'. Put [WFCCommands] on the enum with your commands, and build the project.");
        }

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
            destinationType == typeof(string)
                ? value is Enum command ? ToText(command) : None
                : base.ConvertTo(context, culture, value, destinationType);

        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context) =>
            new(GetCommands(context).Cast<object?>().Prepend(null).ToArray());

        private static string ToText(Enum command) => $"{command.GetType().Name}.{command}";

        private static IEnumerable<Enum> GetCommands(ITypeDescriptorContext? context) => GetCommandTypes(context)
            .SelectMany(type => Enum.GetValues(type).Cast<Enum>())
            .Where(command => WFCCommandId.From(command) != 0);

        private static IEnumerable<Type> GetCommandTypes(ITypeDescriptorContext? context)
        {
            // The service knows the types of the project. The loaded assemblies are a fallback for designers without it.
            IEnumerable<Type> discovered =
                (context?.GetService(typeof(ITypeDiscoveryService)) as ITypeDiscoveryService)
                    ?.GetTypes(typeof(Enum), true).Cast<Type>() ?? [];
            string library = typeof(WFCCommandConverter).Assembly.GetName().Name!;
            IEnumerable<Type> loaded = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic &&
                    assembly.GetReferencedAssemblies().Any(reference => reference.Name == library))
                // The designer can have loaded several builds of the project.
                .Reverse()
                .SelectMany(GetTypes);
            return discovered.Concat(loaded)
                .Where(type => type.IsEnum && type.IsDefined(typeof(WFCCommandsAttribute), false))
                .Prepend(typeof(WFCCommand))
                .DistinctBy(type => type.FullName);
        }

        private static IEnumerable<Type> GetTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                return exception.Types.OfType<Type>();
            }
        }
    }
}
