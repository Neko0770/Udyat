using System.Text.Json;
using Udyat.Core.Commands;
using Udyat.Core.Usage;

namespace Udyat.Providers.Antigravity;

/// <summary>
/// Lee los límites de Antigravity con su comando oficial, «agy usage --json» (desde la versión 1.5.22).
/// Cada grupo de modelos tiene su propio límite, así que cada grupo es una bolsa.
/// </summary>
public sealed class AntigravityUsageSource(TimeProvider time) : IUsageSource
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public AiTool Tool => KnownTools.Antigravity;

    public async Task<IReadOnlyList<LimitPool>?> ReadAsync(
        ICommandRunner runner,
        CancellationToken cancellationToken = default)
    {
        var result = await runner.RunAsync("agy", ["usage", "--json"], Timeout, cancellationToken);
        if (result.Status == CommandStatus.NotFound)
        {
            return null;
        }

        var now = time.GetUtcNow();
        var pools = result.Succeeded ? Parse(result.Output, now) : [];

        return pools.Count > 0 ? pools : [LimitPool.Unknown(Tool, now)];
    }

    private List<LimitPool> Parse(string output, DateTimeOffset now)
    {
        Answer? answer;
        try
        {
            answer = JsonSerializer.Deserialize<Answer>(output, Json);
        }
        catch (JsonException)
        {
            return [];
        }

        return (answer?.Command?.Data?.Groups ?? [])
            .Where(group => group.Name is not null)
            .Select(group => new LimitPool(
                $"{Tool.Id}/{group.Name}",
                group.Name!,
                [Tool],
                (group.Buckets ?? []).Select(ToWindow).OfType<UsageWindow>().ToList(),
                now))
            .ToList();
    }

    // Nulo si falta el dato o la ventana es de un tipo que Udyat no conoce: mejor no enseñarla que inventarla
    private static UsageWindow? ToWindow(Bucket bucket)
    {
        TimeSpan? length = bucket.Window switch
        {
            "5h" => TimeSpan.FromHours(5),
            "weekly" => TimeSpan.FromDays(7),
            _ => null,
        };

        if (length is not { } known || bucket.RemainingFraction is not { } remaining)
        {
            return null;
        }

        // Con el límite entero, la ventana aún no ha empezado: Antigravity no da hora o da «ahora + 5 horas»,
        // que cambia en cada consulta. Ninguna de las dos es un reinicio de verdad
        var resetsAt = remaining < 1 ? bucket.ResetTime : null;

        // Antigravity dice lo que queda, de 0 a 1; Udyat guarda lo gastado, de 0 a 100
        return new UsageWindow(known, Math.Round((1 - remaining) * 100, 2), resetsAt);
    }

    // Solo la parte de la respuesta que se usa. Todo puede faltar: el formato no está documentado
    private sealed record Answer(CommandInfo? Command);

    private sealed record CommandInfo(UsageData? Data);

    private sealed record UsageData(List<Group>? Groups);

    private sealed record Group(string? Name, List<Bucket>? Buckets);

    private sealed record Bucket(string? Window, double? RemainingFraction, DateTimeOffset? ResetTime);
}
