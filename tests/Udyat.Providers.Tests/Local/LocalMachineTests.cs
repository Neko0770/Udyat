using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Udyat.Providers.Local;

namespace Udyat.Providers.Tests.Local;

public class LocalMachineTests
{
    private readonly LocalMachine _machine = new();

    [Fact]
    public void Sees_the_running_processes()
    {
        using var current = Process.GetCurrentProcess();

        Assert.True(_machine.IsProcessRunning(current.ProcessName));
        Assert.False(_machine.IsProcessRunning("udyat-no-such-process"));
    }

    [Fact]
    public void Sees_the_ports_in_use()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0); // 0: uno que esté libre
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        Assert.True(_machine.IsPortInUse(port));

        listener.Stop();

        Assert.False(_machine.IsPortInUse(port));
    }
}
