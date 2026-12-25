using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Udyat.App.Localization;
using Udyat.Core.Detection;
using Udyat.Core.History;
using Udyat.Core.Updates;
using Udyat.Core.Usage;
using Udyat.Providers;

namespace Udyat.App.ViewModels;

/// <summary>La ventana principal: los límites, los avisos y cada cuánto se vuelve a leer todo.</summary>
public sealed partial class MainViewModel(
    UsageReader usage,
    ToolDetector detector,
    UpdateReader updates,
    IUsageHistory history,
    SessionsViewModel sessions,
    StatisticsViewModel statistics,
    LocalAgentsViewModel localAgents,
    AlertsViewModel alerts,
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

    public StatisticsViewModel Statistics => statistics;

    public LocalAgentsViewModel LocalAgents => localAgents;

    public AlertsViewModel Alerts => alerts;

    public ObservableCollection<PoolCardViewModel> Pools { get; } = [];

    /// <summary>Avisos: ninguna IA encontrada, alguna que no responde o versiones nuevas.</summary>
    public ObservableCollection<string> Notices { get; } = [];

    /// <summary>La respuesta a «¿Con cuál sigo?», o nulo si no se sabe nada de ninguna IA.</summary>
    [ObservableProperty]
    public partial string? AdviceText { get; private set; }

    /// <summary>Lee ahora y después cada cierto tiempo, hasta que se cancele.</summary>
    public async Task KeepRefreshingAsync(CancellationToken cancellationToken)
    {
        await ShowLastReadingAsync();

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

    // Mientras lee, RefreshCommand.IsRunning enseña «Preguntando…» en lugar del botón
    [RelayCommand]
    private async Task RefreshAsync()
    {
        await Task.WhenAll(RefreshLimitsAsync(), RefreshSessionsAsync());

        // Al final, para no quitarles sitio: lanza un comando más por cada IA y pregunta en internet
        await RefreshToolsAsync();
    }

    private Task RefreshSessionsAsync()
    {
        localAgents.Refresh();
        return sessions.RefreshAsync();
    }

    // Lo último que se guardó, para no empezar con la ventana vacía. También es con lo que comparan los avisos
    private async Task ShowLastReadingAsync()
    {
        var pools = await Task.Run(history.LoadLatest);
        usage.Remember(pools);
        ShowLimits(pools);
        Compare(pools);
        await statistics.RefreshAsync(pools);
    }

    private async Task RefreshLimitsAsync()
    {
        IReadOnlyList<LimitPool> latest = [];
        await foreach (var pools in usage.ReadAsync())
        {
            latest = pools;
            ShowLimits(pools);
        }

        Compare(latest);
        await Task.Run(() => history.Add(latest));
        await statistics.RefreshAsync(latest);
    }

    private void ShowLimits(IReadOnlyList<LimitPool> pools)
    {
        var now = time.GetUtcNow();

        Pools.Clear();
        foreach (var pool in pools)
        {
            Pools.Add(new PoolCardViewModel(pool, now, MaxAge, localizer));
        }
    }

    // Lo que compara unas IAs con otras o con la lectura anterior: solo cuando ya han contestado todas
    private void Compare(IReadOnlyList<LimitPool> pools)
    {
        var now = time.GetUtcNow();

        AdviceText = Advice.Choose(pools, now) is { } advice ? Describe(advice) : null;
        alerts.See(pools, now);
    }

    private string Describe(Advice advice) => (advice.Kind, advice.ResetsAt?.LocalDateTime) switch
    {
        (AdviceKind.Use, { } reset) => localizer.Format(localizer.AdviceSpareFormat, advice.Pool.FullName, advice.RemainingPercent, reset),
        (AdviceKind.Wait, { } reset) => localizer.Format(localizer.AdviceWaitFormat, advice.Pool.FullName, reset),
        (AdviceKind.Try, _) => localizer.Format(localizer.AdviceTryFormat, advice.Pool.FullName),
        _ => localizer.Format(localizer.AdviceUseFormat, advice.Pool.FullName, advice.RemainingPercent),
    };

    private async Task RefreshToolsAsync()
    {
        var tools = await Task.Run(() => detector.DetectAsync()); // Fuera del hilo de la interfaz, para no congelarla

        sessions.Antigravity.Refresh(isInstalled: tools.Any(tool =>
            tool.Tool == KnownTools.Antigravity && tool.Host.Distribution is null && tool.State != ToolState.NotInstalled));

        Notices.Clear();
        if (tools.All(tool => tool.State == ToolState.NotInstalled))
        {
            Notices.Add(localizer.NoTools);
        }

        foreach (var tool in tools.Where(tool => tool.State == ToolState.NotResponding))
        {
            Notices.Add(localizer.Format(localizer.NotRespondingFormat, tool.Tool.NameIn(tool.Host.Distribution)));
        }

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
