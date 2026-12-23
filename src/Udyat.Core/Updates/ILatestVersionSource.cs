using Udyat.Core.Usage;

namespace Udyat.Core.Updates;

/// <summary>Sabe cuál es la última versión publicada de una IA.</summary>
public interface ILatestVersionSource
{
    /// <summary>La IA a la que se refiere.</summary>
    AiTool Tool { get; }

    /// <summary>La última versión, o nulo si no se ha podido saber (por ejemplo, sin internet).</summary>
    Task<string?> ReadAsync(CancellationToken cancellationToken = default);
}
