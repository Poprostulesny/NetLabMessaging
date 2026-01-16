namespace NetLab.Core.Testing;

public static class RandomUtil
{
    public static int GetFreeTcpPort()
    {
        // Common trick: bind to port 0 and ask OS for the assigned port.
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
