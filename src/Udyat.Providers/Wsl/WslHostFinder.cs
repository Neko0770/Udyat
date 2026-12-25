using Udyat.Core.Commands;

namespace Udyat.Providers.Wsl;

/// <summary>Windows y las distribuciones de WSL que estén en marcha.</summary>
public sealed class WslHostFinder(ICommandRunner windows) : IHostFinder
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    // Solo las que ya están en marcha: preguntar en una parada la arrancaría, y ocuparía memoria sin que
    // el usuario la esté usando
    private static readonly string[] Arguments = ["--list", "--running", "--quiet"];

    public CommandHost Windows { get; } = new(null, windows);

    public async Task<IReadOnlyList<CommandHost>> FindDistributionsAsync(CancellationToken cancellationToken = default)
    {
        var result = await Windows.Runner.RunAsync("wsl", Arguments, Timeout, cancellationToken);
        var names = result.Succeeded ? Parse(result.Output) : []; // Sin WSL o sin ninguna en marcha, falla

        return names.Select(name => new CommandHost(name, new WslCommandRunner(Windows.Runner, name))).ToList();
    }

    // wsl.exe escribe en UTF-16: leído como UTF-8, cada letra trae detrás un carácter nulo.
    // Las de Docker son internas suyas: ahí nunca hay IAs.
    private static IEnumerable<string> Parse(string output) =>
        output.Replace("\0", "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(name => !name.StartsWith("docker-desktop", StringComparison.OrdinalIgnoreCase));
}
