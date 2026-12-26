using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace Sesle
{
    // Lets other programs on this computer (tMasa) talk to Sesle over a Windows named pipe: \\.\pipe\sesle-<session>.
    // Not reachable from the network; default Windows permissions keep other users from writing requests.
    // One JSON line in, one JSON line out per connection. The language lives in LocalCommands.cs.
    internal static class LocalPipe
    {
        private const int MaxRequestBytes = 4096;
        private const int MaxConnections = 8;
        private const int TimeoutMs = 2000;

        private const uint PIPE_ACCESS_DUPLEX = 0x00000003;
        private const uint FILE_FLAG_OVERLAPPED = 0x40000000;
        private const uint FILE_FLAG_FIRST_PIPE_INSTANCE = 0x00080000;
        private const uint PIPE_REJECT_REMOTE_CLIENTS = 0x00000008;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafePipeHandle CreateNamedPipe(
            string name, uint openMode, uint pipeMode, uint maxInstances,
            uint outBufferSize, uint inBufferSize, uint defaultTimeout, IntPtr securityAttributes);

        // answer: replies to one request; receives null when the request is incomplete or too long.
        public static void Start(Func<byte[], string> answer)
        {
            int session;
            using (Process self = Process.GetCurrentProcess()) session = self.SessionId;
            string name = "\\\\.\\pipe\\sesle-" + session;
            RunInBackground(delegate { Listen(name, answer); });
        }

        private static void RunInBackground(Action work)
        {
            Thread t = new Thread(delegate()
            {
                // An exception on a background thread would take the whole app down.
                try { work(); }
                catch (Exception ex) { Debug.WriteLine("LocalPipe: " + ex.Message); }
            });
            t.IsBackground = true;
            t.Name = "LocalPipe";
            t.Start();
        }

        private static NamedPipeServerStream Open(string name, bool first)
        {
            SafePipeHandle handle = CreateNamedPipe(
                name,
                PIPE_ACCESS_DUPLEX | FILE_FLAG_OVERLAPPED | (first ? FILE_FLAG_FIRST_PIPE_INSTANCE : 0),
                PIPE_REJECT_REMOTE_CLIENTS,
                MaxConnections, 65536, 65536, 0, IntPtr.Zero);
            if (handle.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
            return new NamedPipeServerStream(PipeDirection.InOut, true, false, handle);
        }

        private static void Listen(string name, Func<byte[], string> answer)
        {
            // If another program already owns the name this throws and the pipe stays off; the app itself is unaffected.
            NamedPipeServerStream server = Open(name, true);
            while (true)
            {
                bool connected = false;
                try
                {
                    server.WaitForConnection();
                    connected = true;
                }
                catch (Exception) { Thread.Sleep(100); }

                // Open the next end before letting this one go, so the name is never free.
                NamedPipeServerStream next = null;
                while (next == null)
                {
                    try { next = Open(name, false); }
                    catch (Win32Exception) { Thread.Sleep(100); }
                }
                NamedPipeServerStream current = server;
                server = next;
                if (connected) RunInBackground(delegate { Serve(current, answer); });
                else current.Dispose();
            }
        }

        private static void Serve(NamedPipeServerStream pipe, Func<byte[], string> answer)
        {
            using (pipe)
            {
                byte[] buffer = new byte[MaxRequestBytes];
                int length = 0;
                int end = -1;
                Task<int> read = null;
                Stopwatch watch = Stopwatch.StartNew();
                while (end < 0 && length < buffer.Length)
                {
                    read = pipe.ReadAsync(buffer, length, buffer.Length - length);
                    if (!read.Wait(Remaining(watch))) break;
                    int count = read.Result;
                    read = null;
                    if (count == 0) break;
                    end = Array.IndexOf(buffer, (byte)'\n', length, count);
                    length += count;
                }

                byte[] request = null;
                if (end >= 0)
                {
                    request = new byte[end];
                    Array.Copy(buffer, request, end);
                }
                byte[] reply = System.Text.Encoding.UTF8.GetBytes(answer(request) + "\n");

                watch.Restart();
                if (!pipe.WriteAsync(reply, 0, reply.Length).Wait(TimeoutMs)) return;
                // Wait for the other side to read and close; closing early can drop the reply. Extra bytes are ignored.
                while (true)
                {
                    if (read == null) read = pipe.ReadAsync(buffer, 0, buffer.Length);
                    if (!read.Wait(Remaining(watch)) || read.Result == 0) return;
                    read = null;
                }
            }
        }

        private static int Remaining(Stopwatch watch)
        {
            return (int)Math.Max(0, TimeoutMs - watch.ElapsedMilliseconds);
        }
    }
}
