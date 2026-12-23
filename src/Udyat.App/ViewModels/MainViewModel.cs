using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Udyat.App.Localization;
using Udyat.Core.Detection;
using Udyat.Core.Usage;

namespace Udyat.App.ViewModels;

/// <summary>La ventana principal: una tarjeta por bolsa y un botón para volver a leer.</summary>
public sealed partial class MainViewModel(UsageReader reader, TimeProvider time, Localizer localizer) : ObservableObject
{
    // A partir de aquí un dato se enseña como antiguo
    private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(30);

    // No más a menudo: las IAs también limitan cuántas veces se les puede preguntar por el uso
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(5);

    public Localizer Loc => localizer;

    public ObservableCollection<PoolCardViewModel> Pools { get; } = [];

    /// <summary>Avisos: ninguna IA encontrada o alguna que no responde.</summary>
    public ObservableCollection<string> Notices { get; } = [];

    /// <summary>Lee ahora y después cada cinco minutos, hasta que se cancele.</summary>
    public async Task KeepRefreshingAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(RefreshInterval, time);
        try
        {
            do
            {
                if (!RefreshCommand.IsRunning) // Si se acaba de pulsar el botón, esta vez no hace falta
                {
                    await RefreshCommand.ExecuteAsync(null);
                }
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException)
        {
            // Udyat se está cerrando
        }
    }

    // Mientras lee, el botón se desactiva solo y RefreshCommand.IsRunning enseña «Preguntando…»
    [RelayCommand]
    private async Task RefreshAsync()
    {
        var snapshot = await Task.Run(() => reader.ReadAsync()); // Fuera del hilo de la interfaz, para no congelarla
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
            Notices.Add(localizer.Format(localizer.NotRespondingFormat, tool.Tool.Name));
        }
    }
}
