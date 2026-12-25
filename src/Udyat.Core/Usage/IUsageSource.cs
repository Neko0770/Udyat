using Udyat.Core.Commands;

namespace Udyat.Core.Usage;

/// <summary>Sabe leer el uso de una IA. Hay uno por IA, en Udyat.Providers.</summary>
public interface IUsageSource
{
    /// <summary>La IA que lee.</summary>
    AiTool Tool { get; }

    /// <summary>
    /// Lee sus bolsas. Nulo si la IA no está instalada ahí. Si está, pero falla o contesta algo que no se
    /// entiende, devuelve una bolsa desconocida: una IA con problemas no puede dejar sin datos a las demás.
    /// </summary>
    /// <param name="runner">Con qué preguntarle: depende de si está en Windows o en WSL.</param>
    /// <param name="cancellationToken">Para dejar de esperar, por ejemplo al cerrar Udyat.</param>
    Task<IReadOnlyList<LimitPool>?> ReadAsync(ICommandRunner runner, CancellationToken cancellationToken = default);
}
