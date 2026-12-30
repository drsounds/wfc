#if !WINDOWS
namespace System.ComponentModel
{
    /// <summary>
    /// Lets the code of the Windows Forms designer, which writes the full name of this class, load images on macOS and
    /// Linux. The class of .NET with this name only returns images of Windows.
    /// </summary>
    internal sealed class ComponentResourceManager(Type type) : Majorsilence.Forms.ComponentResourceManager(type)
    {
    }
}
#endif
