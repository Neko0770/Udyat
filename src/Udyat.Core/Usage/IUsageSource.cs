namespace Udyat.Core.Usage;

/// <summary>Sabe leer el uso de una IA. Hay uno por IA, en Udyat.Providers.</summary>
public interface IUsageSource
{
    /// <summary>La IA que lee.</summary>
    AiTool Tool { get; }

    /// <summary>
    /// Lee sus bolsas. Si la IA falla o contesta algo que no se entiende, devuelve una bolsa desconocida:
    /// una IA con problemas no puede dejar sin datos a las demás.
    /// </summary>
    Task<IReadOnlyList<LimitPool>> ReadAsync(CancellationToken cancellationToken = default);
}
