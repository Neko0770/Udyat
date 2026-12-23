using Udyat.Core.Commands;
using Udyat.Core.Usage;

namespace Udyat.Core.Sessions;

/// <summary>Sabe leer las sesiones de una IA. Hay uno por IA, en Udyat.Providers.</summary>
public interface ISessionSource
{
    /// <summary>La IA que lee.</summary>
    AiTool Tool { get; }

    /// <summary>
    /// Sus sesiones en ese sitio. Vacío si no tiene o si la IA no está ahí; nulo si está, pero no se
    /// han podido leer.
    /// </summary>
    Task<IReadOnlyList<AgentSession>?> ReadAsync(CommandHost host, CancellationToken cancellationToken = default);
}
