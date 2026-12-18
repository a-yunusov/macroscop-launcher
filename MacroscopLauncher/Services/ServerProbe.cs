using System.Net.Sockets;

namespace MacroscopLauncher;

internal static class ServerProbe
{
    public static async Task<bool> IsPortOpenAsync(string host, int port, int timeoutMs, CancellationToken ct)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        using var tcp = new TcpClient();
        try
        {
            await tcp.ConnectAsync(host, port, linked.Token);
            return tcp.Connected;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch { return false; }
    }
}