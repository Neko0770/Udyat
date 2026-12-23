using System.Diagnostics;
using System.Net.NetworkInformation;
using Udyat.Core.Local;

namespace Udyat.Providers.Local;

/// <summary>Mira los procesos y los puertos de este PC.</summary>
public sealed class LocalMachine : ILocalMachine
{
    public bool IsProcessRunning(string name)
    {
        var processes = Process.GetProcessesByName(name);
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return processes.Length > 0;
    }

    public bool IsPortInUse(int port) =>
        IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(listener => listener.Port == port);
}
