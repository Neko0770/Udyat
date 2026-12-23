using Udyat.Core.Commands;

namespace Udyat.Providers.Wsl;

/// <summary>Ejecuta comandos dentro de una distribución de WSL.</summary>
public sealed class WslCommandRunner(ICommandRunner windows, string distribution) : ICommandRunner
{
    // Se escribe justo antes del comando. Si no sale, el comando no está; y lo que haya antes es lo que
    // imprima la configuración de bash del usuario, que no interesa.
    private const string Marker = "udyat-output";

    public async Task<CommandResult> RunAsync(
        string command,
        IReadOnlyList<string> arguments,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var line = string.Join(' ', arguments.Select(Quote).Prepend(command));

        // WSL también ve los programas de Windows (en /mnt/c/…): esos ya se han contado
        var script = $"case $(command -v {command}) in ''|/mnt/*) ;; *) echo {Marker}; {line};; esac";

        // «-li» carga los archivos de inicio de bash: muchas IAs se añaden al PATH solo ahí
        var result = await windows.RunAsync(
            "wsl",
            ["--distribution", distribution, "--exec", "bash", "-lic", script],
            timeout,
            cancellationToken);

        if (result.Status != CommandStatus.Finished)
        {
            return result;
        }

        var start = result.Output.IndexOf(Marker + "\n", StringComparison.Ordinal);
        return start < 0
            ? new CommandResult(CommandStatus.NotFound)
            : result with { Output = result.Output[(start + Marker.Length + 1)..] };
    }

    // Entre comillas simples bash no interpreta nada
    private static string Quote(string argument) => $"'{argument.Replace("'", @"'\''")}'";
}
