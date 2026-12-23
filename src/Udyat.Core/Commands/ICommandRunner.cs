namespace Udyat.Core.Commands;

/// <summary>
/// Ejecuta comandos de otras herramientas. Core solo define el contrato: quien lanza procesos de verdad
/// es Udyat.Providers, y en los tests se usa uno falso.
/// </summary>
public interface ICommandRunner
{
    /// <param name="command">Nombre del comando, sin ruta ni extensión (por ejemplo, «claude»).</param>
    /// <param name="arguments">Argumentos, uno por elemento.</param>
    /// <param name="timeout">Tiempo máximo. Al pasarse, el comando se cierra.</param>
    /// <param name="cancellationToken">Para dejar de esperar, por ejemplo al cerrar Udyat.</param>
    Task<CommandResult> RunAsync(
        string command,
        IReadOnlyList<string> arguments,
        TimeSpan timeout,
        CancellationToken cancellationToken = default);
}
