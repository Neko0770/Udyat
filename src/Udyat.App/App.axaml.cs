using System.Globalization;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Udyat.App.Localization;
using Udyat.App.ViewModels;
using Udyat.App.Views;
using Udyat.Core.Detection;
using Udyat.Core.Usage;
using Udyat.Providers;
using Udyat.Providers.Antigravity;
using Udyat.Providers.Claude;
using Udyat.Providers.Commands;
using Udyat.Providers.OpenCode;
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
        var hosts = new WslHostFinder(new ProcessCommandRunner());
        IUsageSource[] sources =
        [
            new ClaudeUsageSource(time),
            new AntigravityUsageSource(time),
            new OpenCodeUsageSource(time),
        ];

        return new MainViewModel(
            new UsageReader(new ToolDetector(hosts), KnownTools.All, sources),
            time,
            new Localizer(CultureInfo.CurrentUICulture));
    }
}
