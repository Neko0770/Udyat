namespace Udyat.Core.Usage;

/// <summary>
/// Una ventana de un límite: cuánto se ha gastado y cuándo vuelve a empezar.
/// Por ejemplo, la de 5 horas y la semanal de Claude son dos ventanas.
/// </summary>
/// <param name="Length">Lo que dura la ventana (5 horas, 7 días…).</param>
/// <param name="UsedPercent">Porcentaje gastado, tal como lo da la IA. Puede pasar de 100.</param>
/// <param name="ResetsAt">
/// Momento en que el límite se reinicia. Nulo si la IA no lo dice: Antigravity, por ejemplo,
/// no pone hora hasta que se empieza a gastar.
/// </param>
public sealed record UsageWindow(TimeSpan Length, double UsedPercent, DateTimeOffset? ResetsAt)
{
    /// <summary>Porcentaje que queda, siempre entre 0 y 100.</summary>
    public double RemainingPercent => Math.Clamp(100 - UsedPercent, 0, 100);

    /// <summary>
    /// Indica si el límite ya se ha reiniciado. Entonces <see cref="UsedPercent"/> es un dato antiguo.
    /// La hora llega desde fuera para poder probarlo sin depender del reloj.
    /// </summary>
    public bool HasReset(DateTimeOffset now) => ResetsAt is { } reset && now >= reset;
}
