using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Udyat.App.Localization;
using Udyat.Core.Detection;
using Udyat.Core.Updates;
using Udyat.Core.Usage;

namespace Udyat.App.ViewModels;

/// <summary>La ventana principal: los límites, los avisos y cada cuánto se vuelve a leer todo.</summary>
public sealed partial class MainViewModel(
    UsageReader usage,
    UpdateReader updates,
    SessionsViewModel sessions,
    LocalAgentsViewModel localAgents,
    TimeProvider time,
    Localizer localizer) : ObservableObject
{
    // A partir de aquí un dato se enseña como antiguo
    private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(30);

    // Lo que hacen las sesiones cambia enseguida, y preguntarlo no sale de este PC
    private static readonly TimeSpan SessionsInterval = TimeSpan.FromMinutes(1);

    // Los límites, cada cinco minutos: las IAs también limitan cuántas veces se les puede preguntar por el uso
    private const int SessionReadsPerLimitRead = 5;

    public Localizer Loc => localizer;

    public SessionsViewModel Sessions => sessions;

    public LocalAgentsViewModel LocalAgents => localAgents;

    public ObservableCollection<PoolCardViewModel> Pools { get; } = [];

    /// <summary>Avisos: ninguna IA encontrada, alguna que no responde o versiones nuevas.</summary>
    public ObservableCollection<string> Notices { get; } = [];

    /// <summary>Lee ahora y después cada cierto tiempo, hasta que se cancele.</summary>
    public async Task KeepRefreshingAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(SessionsInterval, time);
        try
        {
            for (var reads = 0; ; reads++)
            {
                if (!RefreshCommand.IsRunning) // Si se acaba de pulsar el botón, esta vez no hace falta
                {
                    await (reads % SessionReadsPerLimitRead == 0 ? RefreshCommand.ExecuteAsync(null) : RefreshSessionsAsync());
                }

                await timer.WaitForNextTickAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Udyat se está cerrando
        }
    }

    // Mientras lee, el botón se desactiva solo y RefreshCommand.IsRunning enseña «Preguntando…».
    // Primero los límites y después las sesiones: a la vez, la consulta a Claude podría salir como una sesión más.
    [RelayCommand]
    private async Task RefreshAsync()
    {
        var tools = await RefreshLimitsAsync();
        await RefreshSessionsAsync();
        await RefreshUpdatesAsync(tools); // Lo último, porque depende de internet
    }

    private Task RefreshSessionsAsync()
    {
        localAgents.Refresh();
        return sessions.RefreshAsync();
    }

    private async Task<IReadOnlyList<DetectedTool>> RefreshLimitsAsync()
    {
        var snapshot = await Task.Run(() => usage.ReadAsync()); // Fuera del hilo de la interfaz, para no congelarla
        var now = time.GetUtcNow();

        Pools.Clear();
        foreach (var pool in snapshot.Pools)
        {
            Pools.Add(new PoolCardViewModel(pool, now, MaxAge, localizer));
        }

        Notices.Clear();
        if (snapshot.Tools.All(tool => tool.State == ToolState.NotInstalled))
        {
            Notices.Add(localizer.NoTools);
        }

        foreach (var tool in snapshot.Tools.Where(tool => tool.State == ToolState.NotResponding))
        {
            Notices.Add(localizer.Format(localizer.NotRespondingFormat, tool.Tool.NameIn(tool.Host.Distribution)));
        }

        return snapshot.Tools;
    }

    private async Task RefreshUpdatesAsync(IReadOnlyList<DetectedTool> tools)
    {
        foreach (var (tool, latest) in await Task.Run(() => updates.ReadAsync(tools)))
        {
            Notices.Add(localizer.Format(
                localizer.UpdateFormat,
                tool.Tool.NameIn(tool.Host.Distribution),
                latest,
                tool.Version!));
        }
    }
}
