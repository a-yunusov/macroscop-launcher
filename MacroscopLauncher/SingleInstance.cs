using System.IO.Pipes;
using Avalonia.Threading;

namespace MacroscopLauncher;

internal static class SingleInstance
{
    private const string MutexName = "MacroscopLauncher.SingleInstance";
    private const string PipeName = "MacroscopLauncher.Ipc";
    private static Mutex? _mutex;

    public static bool TryAcquire()
    {
        try
        {
            _mutex = new Mutex(true, MutexName, out var isNew);
            if (isNew) return true;
            _mutex.Dispose(); _mutex = null;
            return false;
        }
        catch (AbandonedMutexException) { return true; }
        catch { return true; }
    }

    public static void Release()
    {
        try { _mutex?.ReleaseMutex(); } catch { }
        try { _mutex?.Dispose(); } catch { }
        _mutex = null;
    }

    public static void Signal(string message)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(700);
            using var w = new StreamWriter(client);
            w.Write(message);
        }
        catch { }
    }

    public static void Listen(Action<string> onMessage)
    {
        _ = Task.Run(async () =>
        {
            while (true)
            {
                try
                {
                    using var server = new NamedPipeServerStream(
                        PipeName, PipeDirection.In, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    await server.WaitForConnectionAsync();
                    using var r = new StreamReader(server);
                    var msg = await r.ReadToEndAsync();
                    Dispatcher.UIThread.Post(() => onMessage(msg));
                }
                catch { await Task.Delay(400); }
            }
        });
    }
}