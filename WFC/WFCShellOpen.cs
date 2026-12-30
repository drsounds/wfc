using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace DrSounds.WFC
{
    /// <summary>Sends files to an instance of the application that is already running, which MFC does with DDE.</summary>
    internal static class WFCShellOpen
    {
        private const int ConnectTimeout = 500;
#if WINDOWS
        private const int AnyProcess = -1;
#endif

#if WINDOWS
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AllowSetForegroundWindow(int processId);
#endif

        /// <summary>The name depends on the program and the session, so that other programs and desktops are not reached.</summary>
        private static string PipeName
        {
            get
            {
                string path = Environment.ProcessPath ?? Application.ExecutablePath;
                byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(path.ToUpperInvariant()));
                using System.Diagnostics.Process process = System.Diagnostics.Process.GetCurrentProcess();
                // On macOS and Linux, the pipe is a file, and macOS allows only 103 characters with its long temporary folder.
                return OperatingSystem.IsWindows()
                    ? $"DrSounds.WFC.{Convert.ToHexString(hash, 0, 16)}.{process.SessionId}"
                    : $"WFC.{Convert.ToHexString(hash, 0, 8)}.{process.SessionId}";
            }
        }

        /// <summary>Asks another instance to open a file.</summary>
        /// <returns>Whether another instance accepted the file.</returns>
        public static bool Send(string filePath)
        {
            // On macOS and Linux, a connection fails if the other instance is just closing the pipe of an earlier one.
            int attempts = OperatingSystem.IsWindows() ? 1 : 3;
            for (int i = 0; i < attempts; i++)
            {
                if (TrySend(filePath, out bool connected))
                    return true;
                if (!connected)
                    return false;
            }
            return false;
        }

        private static bool TrySend(string filePath, out bool connected)
        {
            connected = false;
            try
            {
                using NamedPipeClientStream pipe = new(".", PipeName, PipeDirection.InOut,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                using CancellationTokenSource timeout = new(ConnectTimeout * 4);
                pipe.Connect(ConnectTimeout);
                connected = true;
#if WINDOWS
                // Windows only lets the process that the user started pass on the right to show a window.
                AllowSetForegroundWindow(AnyProcess);
#endif
                byte[] path = Encoding.UTF8.GetBytes(filePath);
                byte[] message = [.. BitConverter.GetBytes(path.Length), .. path];
                byte[] answer = new byte[1];
                Task.Run(async () =>
                {
                    await pipe.WriteAsync(message, timeout.Token);
                    await pipe.ReadExactlyAsync(answer, timeout.Token);
                }).GetAwaiter().GetResult();
                return answer[0] == 1;
            }
            catch (Exception exception) when (IsPipeFailure(exception))
            {
                return false;
            }
        }

        /// <summary>Receives files from other instances until the token is canceled.</summary>
        /// <param name="open">Opens a file. It is called on another thread, and returns whether it accepts the file.</param>
        /// <param name="stop">Ends the task.</param>
        public static async Task ListenAsync(Func<string, bool> open, CancellationToken stop)
        {
            const int maxPathBytes = 128 * 1024;
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    // Each running instance has a pipe with this name, and Windows chooses one of them.
                    await using NamedPipeServerStream pipe = new(PipeName, PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await pipe.WaitForConnectionAsync(stop);

                    // A client that sends nothing must not block the others.
                    using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
                    timeout.CancelAfter(ConnectTimeout * 4);
                    byte[] length = new byte[sizeof(int)];
                    await pipe.ReadExactlyAsync(length, timeout.Token);
                    int count = BitConverter.ToInt32(length);
                    if (count is <= 0 or > maxPathBytes)
                        continue;
                    byte[] path = new byte[count];
                    await pipe.ReadExactlyAsync(path, timeout.Token);
                    bool accepted = open(Encoding.UTF8.GetString(path));
                    await pipe.WriteAsync(new[] { (byte)(accepted ? 1 : 0) }, timeout.Token);
                    // Closing the pipe discards what the client has not read yet, so wait until the client closes it.
                    _ = await pipe.ReadAsync(length, timeout.Token);
                }
                catch (Exception exception) when (IsPipeFailure(exception))
                {
                    if (stop.IsCancellationRequested)
                        return;
                    // Do not use the processor if the pipe cannot be created.
                    await Task.Delay(100, CancellationToken.None);
                }
            }
        }

        private static bool IsPipeFailure(Exception exception) =>
            exception is IOException or TimeoutException or UnauthorizedAccessException or OperationCanceledException;
    }
}
