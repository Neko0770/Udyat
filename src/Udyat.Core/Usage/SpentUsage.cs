namespace Udyat.Core.Usage;

/// <summary>Lo que se ha gastado en un periodo, en tokens. No dice cuánto queda.</summary>
/// <param name="Period">Cuánto tiempo abarca (los últimos 7 días…).</param>
/// <param name="Tokens">Tokens de entrada, de salida y de razonamiento. Los leídos de caché no cuentan.</param>
/// <param name="Sessions">Sesiones de ese periodo.</param>
public sealed record SpentUsage(TimeSpan Period, long Tokens, int Sessions);
