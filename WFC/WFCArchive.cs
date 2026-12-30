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

    /// <summary>Reads or writes document values in a binary format.</summary>
    /// <remarks>Dispose the archive after use. The underlying stream remains open.</remarks>
    public sealed class WFCArchive : IDisposable
    {
        private readonly BinaryReader? reader;
        private readonly BinaryWriter? writer;
        private bool disposed;

        /// <summary>Creates an archive over a readable or writable stream.</summary>
        /// <param name="stream">The stream used for serialization.</param>
        /// <param name="mode">Whether to load or store values.</param>
        public WFCArchive(Stream stream, WFCArchiveMode mode)
        {
            ArgumentNullException.ThrowIfNull(stream);
            if (!Enum.IsDefined(mode))
                throw new ArgumentOutOfRangeException(nameof(mode));
            if (mode == WFCArchiveMode.Loading && !stream.CanRead)
                throw new ArgumentException("The stream must be readable.", nameof(stream));
            if (mode == WFCArchiveMode.Storing && !stream.CanWrite)
                throw new ArgumentException("The stream must be writable.", nameof(stream));

            Mode = mode;
            if (mode == WFCArchiveMode.Loading)
                reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            else
                writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        }

        /// <summary>Gets the archive mode.</summary>
        public WFCArchiveMode Mode { get; }
        /// <summary>Gets whether values are being loaded.</summary>
        public bool IsLoading => Mode == WFCArchiveMode.Loading;
        /// <summary>Gets whether values are being stored.</summary>
        public bool IsStoring => Mode == WFCArchiveMode.Storing;

        /// <summary>Reads or writes a Boolean value.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref bool value)
        {
            if (IsLoading) value = reader!.ReadBoolean();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a byte value.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref byte value)
        {
            if (IsLoading) value = reader!.ReadByte();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a 32-bit integer.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref int value)
        {
            if (IsLoading) value = reader!.ReadInt32();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a 64-bit integer.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref long value)
        {
            if (IsLoading) value = reader!.ReadInt64();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a double-precision value.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref double value)
        {
            if (IsLoading) value = reader!.ReadDouble();
            else writer!.Write(value);
        }

        /// <summary>Reads or writes a non-null UTF-8 string.</summary>
        /// <param name="value">The value to write, or the destination for a loaded value.</param>
        public void Serialize(ref string value)
        {
            if (IsLoading) value = reader!.ReadString();
            else
            {
                ArgumentNullException.ThrowIfNull(value);
                writer!.Write(value);
            }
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
    }
}
