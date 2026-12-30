using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;

namespace DrSounds.WFC
{
    /// <summary>Loads plugin assemblies, each with its own dependencies.</summary>
    internal static class WFCPluginLoader
    {
        private static readonly Assembly Library = typeof(WFCPluginLoader).Assembly;

        /// <summary>
        /// Loads the dependencies of a plugin from its folder, but shares WFC and everything else that the application has,
        /// so that both sides use the same types.
        /// </summary>
        private sealed class PluginLoadContext(string path) : AssemblyLoadContext(Path.GetFileNameWithoutExtension(path))
        {
            private readonly AssemblyDependencyResolver resolver = new(path);

            protected override Assembly? Load(AssemblyName assemblyName)
            {
                // Also if the plugin was built for another version of WFC, whose types would be different ones.
                if (assemblyName.Name == Library.GetName().Name)
                    return Library;
                try
                {
                    return Default.LoadFromAssemblyName(assemblyName);
                }
                catch (Exception exception) when (exception is FileNotFoundException or FileLoadException)
                {
                    return resolver.ResolveAssemblyToPath(assemblyName) is { } file ? LoadFromAssemblyPath(file) : null;
                }
            }

            protected override nint LoadUnmanagedDll(string unmanagedDllName) =>
                resolver.ResolveUnmanagedDllToPath(unmanagedDllName) is { } file ? LoadUnmanagedDllFromPath(file) : 0;
        }

        /// <summary>Gets whether a file is a .NET assembly that refers to WFC, without loading it.</summary>
        public static bool UsesWfc(string path)
        {
            try
            {
                using FileStream stream = File.OpenRead(path);
                using PEReader file = new(stream);
                if (!file.HasMetadata)
                    return false;
                MetadataReader reader = file.GetMetadataReader();
                return reader.AssemblyReferences.Any(handle =>
                    reader.GetString(reader.GetAssemblyReference(handle).Name) == Library.GetName().Name);
            }
            catch (Exception exception) when (exception is BadImageFormatException or IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>Creates the plugins of an assembly.</summary>
        public static WFCPlugin[] Load(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException($"The plugin '{path}' does not exist.", path);
            Assembly assembly = new PluginLoadContext(path).LoadFromAssemblyPath(path);
            Type[] types = assembly.GetExportedTypes()
                .Where(type => type is { IsAbstract: false, ContainsGenericParameters: false } && type.IsSubclassOf(typeof(WFCPlugin))
                    && type.GetConstructor(Type.EmptyTypes) is not null)
                .ToArray();
            if (types.Length == 0)
                throw new InvalidOperationException(
                    $"'{Path.GetFileName(path)}' has no public class that derives from WFCPlugin and has a constructor without parameters.");
            return types.Select(type =>
            {
                WFCPlugin plugin = (WFCPlugin)Activator.CreateInstance(type)!;
                plugin.FilePath = path;
                return plugin;
            }).ToArray();
        }

        /// <summary>Gets the exception that code of a plugin has thrown.</summary>
        public static Exception Unwrap(Exception exception) =>
            exception is TargetInvocationException { InnerException: { } inner } ? inner : exception;
    }
}
