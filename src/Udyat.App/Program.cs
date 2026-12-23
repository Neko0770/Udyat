using Avalonia;

namespace Udyat.App;

internal sealed class Program
{
    // Antes de que arranque Avalonia no se puede usar nada suyo: aquí solo se lanza la app
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    // También lo usa la vista previa de Rider: no cambiar el nombre
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
