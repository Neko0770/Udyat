using System.Globalization;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Udyat.App.Localization;
using Udyat.App.Services;
using Udyat.App.ViewModels;
using Udyat.App.Views;
using Udyat.Core.Alerts;
using Udyat.Core.Detection;
using Udyat.Core.Local;
using Udyat.Core.Sessions;
using Udyat.Core.Updates;
using Udyat.Core.Usage;
using Udyat.Data;
using Udyat.Providers;
using Udyat.Providers.Antigravity;
using Udyat.Providers.Claude;
using Udyat.Providers.Commands;
using Udyat.Providers.Local;
using Udyat.Providers.OpenCode;
using Udyat.Providers.Updates;
using Udyat.Providers.Wsl;

namespace Udyat.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var viewModel = CreateMainViewModel();
            var window = new MainWindow { DataContext = viewModel };
            var closing = new CancellationTokenSource();
            window.Opened += (_, _) => _ = viewModel.KeepRefreshingAsync(closing.Token);
            desktop.Exit += (_, _) => closing.Cancel();
            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }

    // Aquí se unen las piezas: es el único sitio que sabe qué clase concreta hay detrás de cada interfaz
    private static MainViewModel CreateMainViewModel()
    {
        var time = TimeProvider.System;
        var localizer = new Localizer(CultureInfo.CurrentUICulture);
        var hosts = new WslHostFinder(new ProcessCommandRunner(Directory.CreateDirectory(UdyatFolders.Queries).FullName));

        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Udyat"); // GitHub no contesta si no se le dice quién pregunta

        IUsageSource[] usage = [new ClaudeUsageSource(time), new AntigravityUsageSource(time), new OpenCodeUsageSource(time)];
        ISessionSource[] sessions =
        [
            new ClaudeSessionSource(ClaudeTranscripts.Local),
            new AntigravitySessionSource(AntigravityStatusFolder.ForCurrentUser, time),
            new OpenCodeSessionSource(time),
        ];

        var database = new UdyatDatabase(UdyatFolders.Database);
        var history = new SqliteUsageHistory(database, time);
        var alerts = new AlertsViewModel(new AlertWatcher(), new WindowsNotifier(), new SqliteSettings(database), localizer);

        return new MainViewModel(
            new UsageReader(hosts, usage),
            new ToolDetector(hosts, KnownTools.All),
            new UpdateReader(OnlineVersionSource.ForKnownTools(http), time),
            history,
            new SessionsViewModel(
                new SessionReader(hosts, sessions, time),
                new AntigravityLinkViewModel(AntigravityConnection.ForCurrentUser(), localizer),
                alerts,
                localizer),
            new StatisticsViewModel(history, time, localizer),
            new LocalAgentsViewModel(new LocalAgentMonitor(JsonLocalAgentStore.ForCurrentUser(), new LocalMachine()), localizer),
            alerts,
            time,
            localizer);
    }
}
