#if WINDOWS
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace DrSounds.WFC
{
    /// <summary>Registers document types for the current user, in the way that MFC does for all users.</summary>
    internal static class WFCShellFileTypes
    {
        private const string ClassesPath = @"Software\Classes";
        private const string ContentTypeName = "Content Type";
        private const int SHCNE_ASSOCCHANGED = 0x08000000;

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int eventId, uint flags, nint item1, nint item2);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEINFO
        {
            public nint Icon;
            public int IconIndex;
            public uint Attributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string DisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string TypeName;
        }

        [DllImport("shell32.dll", EntryPoint = "SHGetFileInfoW", CharSet = CharSet.Unicode)]
        private static extern nint SHGetFileInfo(string path, uint attributes, ref SHFILEINFO info, int size, uint flags);

        /// <summary>Gets the name of a file as Windows Explorer shows it, with or without the extension.</summary>
        public static string GetDisplayName(string filePath)
        {
            const uint FILE_ATTRIBUTE_NORMAL = 0x80;
            const uint SHGFI_DISPLAYNAME = 0x200;
            const uint SHGFI_USEFILEATTRIBUTES = 0x10;
            SHFILEINFO info = default;
            // With the attributes, Windows only looks at the name and not at the file, which can be on a slow drive.
            nint result = SHGetFileInfo(filePath, FILE_ATTRIBUTE_NORMAL, ref info, Marshal.SizeOf<SHFILEINFO>(),
                SHGFI_DISPLAYNAME | SHGFI_USEFILEATTRIBUTES);
            return result != 0 && !string.IsNullOrEmpty(info.DisplayName) ? info.DisplayName : Path.GetFileName(filePath);
        }

        public static void Register(IEnumerable<WFCDocTemplate> templates, string iconDirectory, bool shellOpen, bool print)
        {
            string program = Environment.ProcessPath
                ?? throw new InvalidOperationException("The path of the application is not known.");
            using RegistryKey classes = Registry.CurrentUser.CreateSubKey(ClassesPath);
            bool changed = false;
            foreach (WFCDocTemplate template in templates)
            {
                string typeId = template.FileTypeId;
                Set(typeId, null, template.FileTypeName);
                if (SaveIcon(template, iconDirectory) is { } iconPath)
                    Set($@"{typeId}\DefaultIcon", null, $"\"{iconPath}\",0");
                Set($@"{typeId}\shell\open\command", null, $"\"{program}\" {(shellOpen ? "/dde " : string.Empty)}\"%1\"");
                if (print)
                {
                    Set($@"{typeId}\shell\print\command", null, $"\"{program}\" /p \"%1\"");
                    Set($@"{typeId}\shell\printto\command", null, $"\"{program}\" /pt \"%1\" \"%2\" \"%3\" \"%4\"");
                }

                // As in MFC, the type of another application stays the default. Windows then lists this one in Open with.
                string extension = template.FileExtension.ToLowerInvariant();
                using (RegistryKey? current = Registry.ClassesRoot.OpenSubKey(extension))
                {
                    if (current?.GetValue(null) is not string { Length: > 0 })
                        Set(extension, null, typeId);
                    if (template.ContentType is { } contentType && current?.GetValue(ContentTypeName) is null)
                        Set(extension, ContentTypeName, contentType);
                }
                Set($@"{extension}\OpenWithProgids", typeId, string.Empty);
            }
            if (changed)
                SHChangeNotify(SHCNE_ASSOCCHANGED, 0, 0, 0);

            void Set(string path, string? name, string value)
            {
                using RegistryKey key = classes.CreateSubKey(path);
                if (key.GetValue(name) as string == value)
                    return;
                key.SetValue(name, value);
                changed = true;
            }
        }

        public static void Unregister(IEnumerable<WFCDocTemplate> templates)
        {
            using RegistryKey classes = Registry.CurrentUser.CreateSubKey(ClassesPath);
            foreach (WFCDocTemplate template in templates)
            {
                string typeId = template.FileTypeId;
                classes.DeleteSubKeyTree(typeId, false);
                using RegistryKey? extension = classes.OpenSubKey(template.FileExtension.ToLowerInvariant(), true);
                if (extension is null)
                    continue;
                if (extension.GetValue(null) as string == typeId)
                {
                    extension.DeleteValue(string.Empty, false);
                    if (template.ContentType is { } contentType && extension.GetValue(ContentTypeName) as string == contentType)
                        extension.DeleteValue(ContentTypeName, false);
                }
                using RegistryKey? programs = extension.OpenSubKey("OpenWithProgids", true);
                programs?.DeleteValue(typeId, false);
            }
            SHChangeNotify(SHCNE_ASSOCCHANGED, 0, 0, 0);
        }

        /// <summary>Gets whether the current user has the file type, and it opens with this program.</summary>
        public static bool IsRegistered(WFCDocTemplate template)
        {
            string typeId = template.FileTypeId;
            using RegistryKey? open = Registry.CurrentUser.OpenSubKey($@"{ClassesPath}\{typeId}\shell\open\command");
            using RegistryKey? programs = Registry.CurrentUser.OpenSubKey(
                $@"{ClassesPath}\{template.FileExtension.ToLowerInvariant()}\OpenWithProgids");
            return Environment.ProcessPath is { } program && programs?.GetValue(typeId) is not null
                && open?.GetValue(null) is string command
                && command.StartsWith($"\"{program}\" ", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Writes the icon to a file, because Windows cannot read it from a .NET resource.</summary>
        private static string? SaveIcon(WFCDocTemplate template, string directory)
        {
            string path = Path.GetFullPath(Path.Combine(directory, $"{template.FileExtension.TrimStart('.').ToLowerInvariant()}.ico"));
            try
            {
                using MemoryStream stream = new();
                template.Icon.Save(stream);
                byte[] content = stream.ToArray();
                if (!File.Exists(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(content))
                {
                    Directory.CreateDirectory(directory);
                    File.WriteAllBytes(path, content);
                }
                return path;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ExternalException)
            {
                // The file type also works without an icon.
                System.Diagnostics.Trace.TraceWarning($"The icon of a file type could not be saved: {exception.Message}");
                return null;
            }
        }
    }
}
#else
namespace DrSounds.WFC
{
    /// <summary>
    /// macOS and Linux take the document types of an application from its bundle or its .desktop file, so there is nothing
    /// to register when it runs.
    /// </summary>
    internal static class WFCShellFileTypes
    {
        public static string GetDisplayName(string filePath) => Path.GetFileName(filePath);

        public static void Register(IEnumerable<WFCDocTemplate> templates, string iconDirectory, bool shellOpen, bool print)
        {
        }

        public static void Unregister(IEnumerable<WFCDocTemplate> templates)
        {
        }

        public static bool IsRegistered(WFCDocTemplate template) => false;
    }
}
#endif
