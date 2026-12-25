namespace Udyat.Core.Commands;

/// <summary>Un sitio donde puede haber IAs instaladas: Windows o una distribución de WSL.</summary>
/// <param name="Distribution">Nombre de la distribución, o nulo si es Windows.</param>
/// <param name="Runner">Con qué se ejecutan los comandos en ese sitio.</param>
public sealed record CommandHost(string? Distribution, ICommandRunner Runner);

/// <summary>
/// Los sitios donde se puede preguntar ahora mismo. Windows va aparte porque está siempre: así no hay que
/// esperar a saber qué hay en WSL para empezar.
/// </summary>
public interface IHostFinder
{
    CommandHost Windows { get; }

    /// <summary>Las distribuciones de WSL que estén en marcha.</summary>
    Task<IReadOnlyList<CommandHost>> FindDistributionsAsync(CancellationToken cancellationToken = default);
}
