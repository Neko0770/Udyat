namespace Udyat.Core.Commands;

/// <summary>Un sitio donde puede haber IAs instaladas: Windows o una distribución de WSL.</summary>
/// <param name="Distribution">Nombre de la distribución, o nulo si es Windows.</param>
/// <param name="Runner">Con qué se ejecutan los comandos en ese sitio.</param>
public sealed record CommandHost(string? Distribution, ICommandRunner Runner);

/// <summary>Busca los sitios donde se puede preguntar ahora mismo.</summary>
public interface IHostFinder
{
    /// <summary>Windows siempre es el primero.</summary>
    Task<IReadOnlyList<CommandHost>> FindAsync(CancellationToken cancellationToken = default);
}
