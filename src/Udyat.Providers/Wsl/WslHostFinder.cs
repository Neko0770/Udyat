using Udyat.Core.Commands;

namespace Udyat.Providers.Wsl;

/// <summary>Windows y las distribuciones de WSL que estén en marcha.</summary>
public sealed class WslHostFinder(ICommandRunner windows) : IHostFinder
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    // Solo las que ya están en marcha: preguntar en una parada la arrancaría, y ocuparía memoria sin que
    // el usuario la esté usando
    private static readonly string[] Arguments = ["--list", "--running", "--quiet"];

    public async Task<IReadOnlyList<CommandHost>> FindAsync(CancellationToken cancellationToken = default)
    {
        var result = await windows.RunAsync("wsl", Arguments, Timeout, cancellationToken);
        var distributions = result.Succeeded ? Parse(result.Output) : []; // Sin WSL o sin ninguna en marcha, falla

        return
        [
            new CommandHost(null, windows),
            .. distributions.Select(name => new CommandHost(name, new WslCommandRunner(windows, name))),
        ];
    }

    // wsl.exe escribe en UTF-16: leído como UTF-8, cada letra trae detrás un carácter nulo.
    // Las de Docker son internas suyas: ahí nunca hay IAs.
    private static IEnumerable<string> Parse(string output) =>
        output.Replace("\0", "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(name => !name.StartsWith("docker-desktop", StringComparison.OrdinalIgnoreCase));
}
