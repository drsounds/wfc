using System.Text;

namespace WFC
{
    public enum WFCArchiveMode
    {
        Loading,
        Storing
    }

    public sealed class WFCArchive : IDisposable
    {
        private readonly BinaryReader? reader;
        private readonly BinaryWriter? writer;
        private bool disposed;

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

        public WFCArchiveMode Mode { get; }
        public bool IsLoading => Mode == WFCArchiveMode.Loading;
        public bool IsStoring => Mode == WFCArchiveMode.Storing;

        public void Serialize(ref bool value)
        {
            if (IsLoading) value = reader!.ReadBoolean();
            else writer!.Write(value);
        }

        public void Serialize(ref byte value)
        {
            if (IsLoading) value = reader!.ReadByte();
            else writer!.Write(value);
        }

        public void Serialize(ref int value)
        {
            if (IsLoading) value = reader!.ReadInt32();
            else writer!.Write(value);
        }

        public void Serialize(ref long value)
        {
            if (IsLoading) value = reader!.ReadInt64();
            else writer!.Write(value);
        }

        public void Serialize(ref double value)
        {
            if (IsLoading) value = reader!.ReadDouble();
            else writer!.Write(value);
        }

        public void Serialize(ref string value)
        {
            if (IsLoading) value = reader!.ReadString();
            else
            {
                ArgumentNullException.ThrowIfNull(value);
                writer!.Write(value);
            }
        }

        public void Flush() => writer?.Flush();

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
