namespace Udyat.Core.Usage;

/// <summary>
/// Una bolsa: un límite real y todas las IAs que gastan de él.
/// ChatGPT y Codex comparten límite, así que son una sola bolsa con dos IAs.
/// </summary>
/// <param name="Id">Identificador fijo de la bolsa.</param>
/// <param name="Name">Nombre que se enseña.</param>
/// <param name="Tools">IAs que gastan de esta bolsa.</param>
/// <param name="Windows">Ventanas del límite. Vacío si la IA no dice cuánto queda.</param>
/// <param name="ReadAt">Cuándo se leyó el dato.</param>
/// <param name="IsEstimated">Verdadero si lo ha calculado Udyat y no lo da la IA.</param>
/// <param name="Spent">Lo gastado, si se sabe. Sirve sobre todo cuando no se conoce el límite.</param>
public sealed record LimitPool(
    string Id,
    string Name,
    IReadOnlyList<AiTool> Tools,
    IReadOnlyList<UsageWindow> Windows,
    DateTimeOffset ReadAt,
    bool IsEstimated = false,
    SpentUsage? Spent = null)
{
    /// <summary>El nombre de la bolsa, solo si dice algo más que el de la IA.</summary>
    public string? OwnName => Tools.Any(tool => tool.Name == Name) ? null : Name;

    /// <summary>El nombre completo: «Claude» o «Antigravity · Gemini Models».</summary>
    public string FullName => string.Join(" · ", Tools.Select(tool => tool.Name).Append(OwnName).OfType<string>());

    /// <summary>La bolsa de una IA de la que no se ha podido saber cuánto queda.</summary>
    public static LimitPool Unknown(AiTool tool, DateTimeOffset readAt, SpentUsage? spent = null) =>
        new(tool.Id, tool.Name, [tool], [], readAt, Spent: spent);

    /// <summary>
    /// La ventana que antes te va a parar: de las que siguen en marcha, la que menos tiene.
    /// Nulo si no hay ninguna.
    /// </summary>
    public UsageWindow? TightestAt(DateTimeOffset now) =>
        Windows.Where(window => !window.HasReset(now)).MinBy(window => window.RemainingPercent);

    /// <summary>Cuánto se puede fiar el usuario de esta bolsa en este momento.</summary>
    /// <param name="now">Hora actual.</param>
    /// <param name="maxAge">A partir de cuánto tiempo un dato se considera antiguo.</param>
    public DataQuality QualityAt(DateTimeOffset now, TimeSpan maxAge)
    {
        if (Windows.Count == 0)
        {
            return DataQuality.Unknown;
        }

        if (now - ReadAt > maxAge || Windows.Any(window => window.HasReset(now)))
        {
            return DataQuality.Old;
        }

        return IsEstimated ? DataQuality.Estimated : DataQuality.Official;
    }
}
