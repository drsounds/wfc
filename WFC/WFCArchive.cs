using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace DrSounds.WFC
{
    /// <summary>Specifies whether an archive reads or writes values.</summary>
    public enum WFCArchiveMode
    {
        /// <summary>Read values from the stream.</summary>
        Loading,
        /// <summary>Write values to the stream.</summary>
        Storing
    }

    /// <summary>Specifies how an archive encodes strings and counts.</summary>
    public enum WFCArchiveFormat
    {
        /// <summary>The format of WFC, with UTF-8 strings.</summary>
        Wfc,
        /// <summary>The format of <c>CArchive</c> in an MFC application that is built with Unicode.</summary>
        MfcUnicode,
        /// <summary>The format of <c>CArchive</c> in an MFC application that is built for ANSI or MBCS.</summary>
        MfcAnsi
    }

    /// <summary>
    /// An object that <see cref="WFCArchive.SerializeObject"/> can store, like a class derived from the MFC <c>CObject</c>.
    /// </summary>
    public interface IWFCSerializable
    {
        /// <summary>Reads or writes the contents of the object, like <c>CObject::Serialize</c>.</summary>
        /// <param name="archive">The archive to use.</param>
        void Serialize(WFCArchive archive);
    }

    /// <summary>Reads or writes one item of a collection.</summary>
    /// <typeparam name="T">The type of the item.</typeparam>
    /// <param name="archive">The archive to use.</param>
    /// <param name="item">The item to write, or the destination for a loaded item.</param>
    public delegate void WFCSerializeItem<T>(WFCArchive archive, ref T item);

    /// <summary>Reads or writes document values in a binary format.</summary>
    /// <remarks>
    /// Dispose the archive after use. The underlying stream remains open. Numbers are little-endian in all formats, as in the
    /// MFC <c>CArchive</c> class.
    /// </remarks>
    public sealed class WFCArchive : IDisposable
    {
        private sealed record SerialClass(string Name, int Schema, bool Versionable, Func<IWFCSerializable> Create);

        /// <summary>A class in the file, which can have another schema than the registered one.</summary>
        private sealed record StoredClass(SerialClass Class, int Schema);

        private const ushort NewClassTag = 0xFFFF;
        private const ushort BigObjectTag = 0x7FFF;
        private const ushort ClassTag = 0x8000;
        private const uint BigClassTag = 0x80000000;

        private static readonly ConcurrentDictionary<string, SerialClass> ClassesByName = new();
        private static readonly ConcurrentDictionary<Type, SerialClass> ClassesByType = new();

        private readonly Stream stream;
        private readonly BinaryReader? reader;
        private readonly BinaryWriter? writer;
        private readonly Encoding ansi;
        // CArchive numbers classes and objects in one sequence, where zero is null.
        private readonly List<object?> loadedObjects = [null];
        private readonly Dictionary<object, uint> storedObjects = new(ReferenceEqualityComparer.Instance);
        private bool disposed;

        /// <summary>Creates an archive over a readable or writable stream.</summary>
        /// <param name="stream">The stream used for serialization.</param>
        /// <param name="mode">Whether to load or store values.</param>
        public WFCArchive(Stream stream, WFCArchiveMode mode) : this(stream, mode, WFCArchiveFormat.Wfc)
        {
        }

        /// <summary>Creates an archive that can read and write the files of an MFC application.</summary>
        /// <param name="stream">The stream used for serialization.</param>
        /// <param name="mode">Whether to load or store values.</param>
        /// <param name="format">How to encode strings and counts.</param>
        /// <param name="ansiCodePage">
        /// The code page of ANSI strings, or zero for the ANSI code page of Windows, which MFC uses.
        /// </param>
        /// <exception cref="ArgumentException">
        /// The stream does not support <paramref name="mode"/>, or <paramref name="ansiCodePage"/> does not exist.
        /// </exception>
        public WFCArchive(Stream stream, WFCArchiveMode mode, WFCArchiveFormat format, int ansiCodePage = 0)
        {
            ArgumentNullException.ThrowIfNull(stream);
            if (!Enum.IsDefined(mode))
                throw new ArgumentOutOfRangeException(nameof(mode));
            if (!Enum.IsDefined(format))
                throw new ArgumentOutOfRangeException(nameof(format));
            if (mode == WFCArchiveMode.Loading && !stream.CanRead)
                throw new ArgumentException("The stream must be readable.", nameof(stream));
            if (mode == WFCArchiveMode.Storing && !stream.CanWrite)
                throw new ArgumentException("The stream must be writable.", nameof(stream));

            this.stream = stream;
            Mode = mode;
            Format = format;
            // Unlike Encoding.GetEncoding, the provider knows the ANSI code pages, and that of Windows as zero.
            ansi = format == WFCArchiveFormat.Wfc ? Encoding.UTF8
                : CodePagesEncodingProvider.Instance.GetEncoding(ansiCodePage) ?? Encoding.GetEncoding(ansiCodePage);
            if (mode == WFCArchiveMode.Loading)
                reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            else
                writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        }

        /// <summary>Gets the archive mode.</summary>
        public WFCArchiveMode Mode { get; }
        /// <summary>Gets how the archive encodes strings and counts.</summary>
        public WFCArchiveFormat Format { get; }
        /// <summary>Gets whether values are being loaded.</summary>
        public bool IsLoading => Mode == WFCArchiveMode.Loading;
        /// <summary>Gets whether values are being stored.</summary>
        public bool IsStoring => Mode == WFCArchiveMode.Storing;

        /// <summary>
        /// Gets the stream at the position of the archive, like <c>CArchive::GetFile</c>, for data that does not use the
        /// format of the archive, such as XML.
        /// </summary>
        public Stream BaseStream
        {
            get
            {
                Flush();
                return stream;
            }
        }

        /// <summary>
        /// Gets the schema of the object that <see cref="SerializeObject"/> is loading, like
        /// <c>CArchive::GetObjectSchema</c>, or -1 if there is none.
        /// </summary>
        public int ObjectSchema { get; private set; } = -1;

        /// <summary>
        /// Registers a class for <see cref="SerializeObject"/>, like the MFC <c>IMPLEMENT_SERIAL</c> macro. Call this once, for
        /// example in <see cref="WFCApp.InitInstance"/>.
        /// </summary>
        /// <typeparam name="T">The class.</typeparam>
        /// <param name="className">The name in the file. For files of an MFC application, this is the name of the C++ class.</param>
        /// <param name="schema">The version of the format of the class.</param>
        /// <param name="versionable">
        /// Whether the class can also load other schemas, like <c>VERSIONABLE_SCHEMA</c>. It must then check
        /// <see cref="ObjectSchema"/>.
        /// </param>
        public static void RegisterClass<T>(string className, int schema, bool versionable = false)
            where T : class, IWFCSerializable, new()
        {
            ArgumentException.ThrowIfNullOrEmpty(className);
            if (!Ascii.IsValid(className) || className.Length > 63)
                throw new ArgumentException("The name must have at most 63 ASCII characters.", nameof(className));
            ArgumentOutOfRangeException.ThrowIfNegative(schema);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(schema, ushort.MaxValue);
            SerialClass serialClass = new(className, schema, versionable, () => new T());
            ClassesByName[className] = serialClass;
            ClassesByType[typeof(T)] = serialClass;
        }

        /// <summary>Reads or writes a Boolean value in one byte, like the C++ type <c>bool</c>.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref bool value)
        {
            if (IsLoading) value = reader!.ReadBoolean();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a Boolean value in four bytes, like the Windows type <c>BOOL</c>.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void SerializeBool32(ref bool value)
        {
            if (IsLoading) value = reader!.ReadInt32() != 0;
            else writer!.Write(value ? 1 : 0);
        }

        /// <summary>Reads or writes a byte value.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref byte value)
        {
            if (IsLoading) value = reader!.ReadByte();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a 16-bit integer.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref short value)
        {
            if (IsLoading) value = reader!.ReadInt16();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes an unsigned 16-bit integer, such as a <c>WORD</c>.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref ushort value)
        {
            if (IsLoading) value = reader!.ReadUInt16();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a 32-bit integer.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref int value)
        {
            if (IsLoading) value = reader!.ReadInt32();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes an unsigned 32-bit integer, such as a <c>DWORD</c> or <c>COLORREF</c>.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref uint value)
        {
            if (IsLoading) value = reader!.ReadUInt32();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a 64-bit integer.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref long value)
        {
            if (IsLoading) value = reader!.ReadInt64();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes an unsigned 64-bit integer.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref ulong value)
        {
            if (IsLoading) value = reader!.ReadUInt64();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a single-precision value.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref float value)
        {
            if (IsLoading) value = reader!.ReadSingle();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a double-precision value.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref double value)
        {
            if (IsLoading) value = reader!.ReadDouble();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a point, like <c>CPoint</c>.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref Point value)
        {
            int x = value.X, y = value.Y;
            Serialize(ref x);
            Serialize(ref y);
            value = new Point(x, y);
        }

        /// <summary>Reads or writes a size, like <c>CSize</c>.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref Size value)
        {
            int width = value.Width, height = value.Height;
            Serialize(ref width);
            Serialize(ref height);
            value = new Size(width, height);
        }

        /// <summary>Reads or writes a rectangle as its left, top, right, and bottom edges, like <c>CRect</c>.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref Rectangle value)
        {
            int left = value.Left, top = value.Top, right = value.Right, bottom = value.Bottom;
            Serialize(ref left);
            Serialize(ref top);
            Serialize(ref right);
            Serialize(ref bottom);
            value = Rectangle.FromLTRB(left, top, right, bottom);
        }

        /// <summary>Reads or writes a non-null string, like <c>CString</c> in the MFC formats.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        /// <remarks>
        /// Both MFC formats can load the strings of the other. <see cref="WFCArchiveFormat.MfcAnsi"/> stores a question mark for
        /// characters that the code page does not have.
        /// </remarks>
        public void Serialize(ref string value)
        {
            if (IsLoading)
            {
                value = Format == WFCArchiveFormat.Wfc ? reader!.ReadString() : ReadCString();
                return;
            }
            ArgumentNullException.ThrowIfNull(value);
            if (Format == WFCArchiveFormat.Wfc)
                writer!.Write(value);
            else
                WriteCString(value);
        }

        /// <summary>Reads or writes raw bytes, like <c>CArchive::Read</c> and <c>Write</c>, without their number.</summary>
        /// <param name="buffer">The bytes to write, or the destination, which is filled completely.</param>
        /// <exception cref="EndOfStreamException">The stream ends before the buffer is full.</exception>
        public void SerializeBytes(Span<byte> buffer)
        {
            if (IsLoading) reader!.BaseStream.ReadExactly(buffer);
            else writer!.Write(buffer);
        }

        /// <summary>
        /// Reads or writes the number of items in a collection, like <c>ReadCount</c> and <c>WriteCount</c> of <c>CArchive</c>.
        /// </summary>
        /// <param name="count">The number to write, or the destination for a loaded number.</param>
        /// <exception cref="InvalidDataException">The number in the file is not valid.</exception>
        public void SerializeCount(ref int count)
        {
            if (IsStoring)
            {
                ArgumentOutOfRangeException.ThrowIfNegative(count);
                if (Format == WFCArchiveFormat.Wfc)
                    writer!.Write(count);
                else if (count < 0xFFFF)
                    writer!.Write((ushort)count);
                else
                {
                    writer!.Write((ushort)0xFFFF);
                    writer.Write(count);
                }
                return;
            }

            uint loaded = Format == WFCArchiveFormat.Wfc ? reader!.ReadUInt32() : reader!.ReadUInt16();
            if (Format != WFCArchiveFormat.Wfc && loaded == 0xFFFF)
                loaded = reader.ReadUInt32();
            count = loaded <= int.MaxValue ? (int)loaded : throw new InvalidDataException("The file has an invalid count.");
        }

        /// <summary>
        /// Reads or writes the number of items and each item, like the <c>Serialize</c> method of <c>CArray</c>, <c>CList</c>,
        /// <c>CStringArray</c>, and <c>CObList</c>.
        /// </summary>
        /// <typeparam name="T">The type of the items.</typeparam>
        /// <param name="items">The items to write, or the list whose items the loaded ones replace.</param>
        /// <param name="serializeItem">Reads or writes one item, such as <c>(ar, ref item) => ar.Serialize(ref item)</c>.</param>
        public void SerializeList<T>(IList<T> items, WFCSerializeItem<T> serializeItem)
        {
            ArgumentNullException.ThrowIfNull(items);
            ArgumentNullException.ThrowIfNull(serializeItem);
            int count = items.Count;
            SerializeCount(ref count);
            if (IsLoading)
                items.Clear();
            for (int i = 0; i < count; i++)
            {
                T item = IsLoading ? default! : items[i];
                serializeItem(this, ref item);
                if (IsLoading)
                    items.Add(item);
            }
        }

        /// <summary>
        /// Reads or writes a reference to an object, like a <c>CObject*</c> in <c>CArchive</c>. An object that several others
        /// refer to is stored once.
        /// </summary>
        /// <typeparam name="T">The class of the object, or a base class or interface of it.</typeparam>
        /// <param name="value">The object to write, or the destination for a loaded object. It can be null.</param>
        /// <exception cref="InvalidDataException">The file has a class that is not registered, or is damaged.</exception>
        /// <exception cref="InvalidOperationException">
        /// The class of <paramref name="value"/> is not registered with <see cref="RegisterClass{T}"/>.
        /// </exception>
        public void SerializeObject<T>(ref T? value) where T : class, IWFCSerializable
        {
            if (IsStoring)
                WriteObject(value);
            else
                value = ReadObject() switch
                {
                    null => null,
                    T loaded => loaded,
                    var other => throw new InvalidDataException($"The file has an unexpected {other.GetType().Name}.")
                };
        }

        /// <summary>Flushes buffered output when storing; does nothing when loading.</summary>
        public void Flush() => writer?.Flush();

        /// <summary>Flushes and releases the archive while leaving the underlying stream open.</summary>
        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            Flush();
            reader?.Dispose();
            writer?.Dispose();
        }

        private string ReadCString()
        {
            // The length has 1 byte, or FF and 2 bytes, or FF FF FF and 4 bytes. FF FE FF comes before a Unicode string.
            bool unicode = false;
            uint length = reader!.ReadByte();
            if (length == 0xFF)
            {
                length = reader.ReadUInt16();
                if (length == 0xFFFE)
                {
                    unicode = true;
                    length = reader.ReadByte();
                    if (length == 0xFF)
                        length = reader.ReadUInt16();
                }
                if (length == 0xFFFF)
                    length = reader.ReadUInt32();
            }
            return unicode
                // Not Encoding.Unicode, which would change invalid surrogates.
                ? new string(MemoryMarshal.Cast<byte, char>(ReadBytes(length * 2L)))
                : ansi.GetString(ReadBytes(length));
        }

        private void WriteCString(string value)
        {
            bool unicode = Format == WFCArchiveFormat.MfcUnicode;
            ReadOnlySpan<byte> bytes = unicode ? MemoryMarshal.AsBytes(value.AsSpan()) : ansi.GetBytes(value);
            int length = unicode ? value.Length : bytes.Length;
            if (unicode)
            {
                writer!.Write((byte)0xFF);
                writer.Write((ushort)0xFFFE);
            }
            if (length < 0xFF)
                writer!.Write((byte)length);
            else
            {
                writer!.Write((byte)0xFF);
                if (length < 0xFFFE)
                    writer.Write((ushort)length);
                else
                {
                    writer.Write((ushort)0xFFFF);
                    writer.Write(length);
                }
            }
            writer.Write(bytes);
        }

        private byte[] ReadBytes(long count)
        {
            // A damaged length must not allocate gigabytes.
            if (count > Array.MaxLength || (stream.CanSeek && count > stream.Length - stream.Position))
                throw new EndOfStreamException();
            byte[] bytes = new byte[count];
            stream.ReadExactly(bytes);
            return bytes;
        }

        private void WriteObject(IWFCSerializable? value)
        {
            if (value is null)
            {
                writer!.Write((ushort)0);
                return;
            }
            if (storedObjects.TryGetValue(value, out uint index))
            {
                WriteTag(index, 0, 0);
                return;
            }

            if (!ClassesByType.TryGetValue(value.GetType(), out SerialClass? serialClass))
                throw new InvalidOperationException($"{value.GetType().FullName} is not registered with {nameof(RegisterClass)}.");
            if (storedObjects.TryGetValue(serialClass, out index))
            {
                WriteTag(index, ClassTag, BigClassTag);
            }
            else
            {
                writer!.Write(NewClassTag);
                writer.Write((ushort)serialClass.Schema);
                writer.Write((ushort)serialClass.Name.Length);
                writer.Write(Encoding.ASCII.GetBytes(serialClass.Name));
                storedObjects.Add(serialClass, (uint)storedObjects.Count + 1);
            }
            // The object gets its number before its contents, which can refer to it.
            storedObjects.Add(value, (uint)storedObjects.Count + 1);
            value.Serialize(this);
        }

        private void WriteTag(uint index, ushort flag, uint bigFlag)
        {
            if (index < BigObjectTag)
            {
                writer!.Write((ushort)(index | flag));
                return;
            }
            writer!.Write(BigObjectTag);
            writer.Write(index | bigFlag);
        }

        private IWFCSerializable? ReadObject()
        {
            ushort shortTag = reader!.ReadUInt16();
            StoredClass storedClass;
            if (shortTag == NewClassTag)
            {
                int schema = reader.ReadUInt16();
                string name = Encoding.ASCII.GetString(ReadBytes(reader.ReadUInt16()));
                if (!ClassesByName.TryGetValue(name, out SerialClass? serialClass))
                    throw new InvalidDataException($"The file has the class {name}, which is not registered.");
                if (schema != serialClass.Schema && !serialClass.Versionable)
                    throw new InvalidDataException($"The file has schema {schema} of the class {name}, which is not supported.");
                storedClass = new StoredClass(serialClass, schema);
                loadedObjects.Add(storedClass);
            }
            else
            {
                uint tag = shortTag == BigObjectTag
                    ? reader.ReadUInt32()
                    : ((uint)(shortTag & ClassTag) << 16) | (uint)(shortTag & ~ClassTag);
                uint index = tag & ~BigClassTag;
                object? known = index < loadedObjects.Count ? loadedObjects[(int)index] : ThrowDamaged();
                if ((tag & BigClassTag) == 0)
                    return known is null or IWFCSerializable ? (IWFCSerializable?)known : ThrowDamaged();
                storedClass = known as StoredClass ?? ThrowDamaged<StoredClass>();
            }

            IWFCSerializable value = storedClass.Class.Create();
            // The object gets its number before its contents, which can refer to it.
            loadedObjects.Add(value);
            int outerSchema = ObjectSchema;
            ObjectSchema = storedClass.Schema;
            try
            {
                value.Serialize(this);
            }
            finally
            {
                ObjectSchema = outerSchema;
            }
            return value;
        }

        [DoesNotReturn]
        private static IWFCSerializable ThrowDamaged() => ThrowDamaged<IWFCSerializable>();

        [DoesNotReturn]
        private static T ThrowDamaged<T>() => throw new InvalidDataException("The file has an invalid object tag.");
    }
}
