using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Udyat.Core.Commands;

namespace Udyat.Providers.Commands;

/// <summary>Ejecuta comandos de verdad, sin abrir ventanas y con un tiempo máximo.</summary>
/// <param name="folder">Carpeta desde la que se ejecutan. Tiene que existir.</param>
public sealed class ProcessCommandRunner(string folder) : ICommandRunner
{
    public async Task<CommandResult> RunAsync(
        string command,
        IReadOnlyList<string> arguments,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        if (CommandLocator.Find(command) is not { } file)
        {
            return new CommandResult(CommandStatus.NotFound);
        }

        var info = new ProcessStartInfo(file, arguments)
        {
            WorkingDirectory = folder,
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        Process process;
        try
        {
            process = Process.Start(info) ?? throw new InvalidOperationException();
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            // El archivo está, pero Windows no ha podido abrirlo (dañado, sin permiso…)
            return new CommandResult(CommandStatus.Finished, ExitCode: -1, Error: exception.Message);
        }

        using (process)
        using (var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            limit.CancelAfter(timeout);
            process.StandardInput.Close(); // Nadie va a escribirle: que no se quede esperando

            // Las dos salidas se leen a la vez que el proceso: si se llenan sin que nadie lea, se queda parado
            var output = process.StandardOutput.ReadToEndAsync(limit.Token);
            var error = process.StandardError.ReadToEndAsync(limit.Token);
            try
            {
                await Task.WhenAll(output, error, process.WaitForExitAsync(limit.Token));
                return new CommandResult(CommandStatus.Finished, process.ExitCode, await output, await error);
            }
            catch (OperationCanceledException)
            {
                Close(process);
                cancellationToken.ThrowIfCancellationRequested(); // Lo ha pedido Udyat, no es que tarde
                return new CommandResult(CommandStatus.TimedOut);
            }
        }
    }

    // Con sus hijos: un .cmd de npm arranca otro proceso, que si no se quedaría abierto
    private static void Close(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            // Ya se había cerrado
        }
    }
}
