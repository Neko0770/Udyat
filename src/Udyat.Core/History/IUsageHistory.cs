using Udyat.Core.Usage;

namespace Udyat.Core.History;

/// <summary>Lo que decía una ventana de un límite en un momento dado.</summary>
public sealed record UsageSample(
    string PoolId,
    TimeSpan Length,
    DateTimeOffset ReadAt,
    double UsedPercent,
    DateTimeOffset? ResetsAt);

/// <summary>Guarda en este PC las lecturas de los límites. Nada de sesiones ni de conversaciones.</summary>
public interface IUsageHistory
{
    /// <summary>Guarda una lectura. Las que ya estaban no se repiten.</summary>
    void Add(IReadOnlyList<LimitPool> pools);

    /// <summary>La última lectura de cada bolsa.</summary>
    IReadOnlyList<LimitPool> LoadLatest();

    /// <summary>Las lecturas desde un momento, de la más vieja a la más nueva.</summary>
    IReadOnlyList<UsageSample> Load(DateTimeOffset since);
}
