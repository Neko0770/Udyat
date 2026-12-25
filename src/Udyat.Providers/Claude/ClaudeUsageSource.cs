using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Udyat.Core.Commands;
using Udyat.Core.Usage;

namespace Udyat.Providers.Claude;

/// <summary>
/// Lee los límites de Claude pidiéndole «/usage» a Claude Code sin abrirlo. No hace ninguna pregunta al
/// modelo, así que no gasta. La respuesta es el texto que vería una persona: se busca en él lo que hace falta.
/// </summary>
public sealed partial class ClaudeUsageSource(TimeProvider time) : IUsageSource
{
    private const string AllModels = "all models";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // «--safe-mode» no carga los hooks ni los conectores del usuario, y «--no-session-persistence» evita que
    // cada consulta aparezca como una sesión más en su historial
    private static readonly string[] Arguments =
        ["-p", "/usage", "--output-format", "json", "--safe-mode", "--no-session-persistence"];

    public AiTool Tool => KnownTools.Claude;

    public async Task<IReadOnlyList<LimitPool>?> ReadAsync(
        ICommandRunner runner,
        CancellationToken cancellationToken = default)
    {
        var result = await runner.RunAsync("claude", Arguments, Timeout, cancellationToken);
        if (result.Status == CommandStatus.NotFound)
        {
            return null;
        }

        var now = time.GetUtcNow();
        var pools = result.Succeeded ? Parse(ReadText(result.Output), now) : [];

        return pools.Count > 0 ? pools : [LimitPool.Unknown(Tool, now)];
    }

    private static string ReadText(string output)
    {
        try
        {
            return JsonSerializer.Deserialize<Answer>(output, Json)?.Result ?? "";
        }
        catch (JsonException)
        {
            return "";
        }
    }

    // Los límites de todos los modelos son una bolsa. Si hay uno solo para un modelo, es otra bolsa aparte
    private List<LimitPool> Parse(string text, DateTimeOffset now) =>
        LimitPattern().Matches(text)
            .GroupBy(match => match.Groups["scope"] is { Success: true, Value: not AllModels } scope ? scope.Value : null)
            .Select(group => new LimitPool(
                group.Key is null ? Tool.Id : $"{Tool.Id}/{group.Key}",
                group.Key ?? Tool.Name,
                [Tool],
                group.Select(match => ToWindow(match, now)).ToList(),
                now))
            .ToList();

    private static UsageWindow ToWindow(Match match, DateTimeOffset now) => new(
        match.Groups["kind"].Value == "session" ? TimeSpan.FromHours(5) : TimeSpan.FromDays(7),
        double.Parse(match.Groups["used"].Value, CultureInfo.InvariantCulture),
        ParseReset(match.Groups["reset"].Value, match.Groups["zone"].Value, now));

    // «Dec 26, 3pm» y «Europe/Madrid». Viene sin año: es el primero en el que esa fecha no ha pasado ya.
    // Se deja un día de margen por si el límite se acaba de reiniciar (también en Nochevieja).
    private static DateTimeOffset? ParseReset(string date, string zoneId, DateTimeOffset now)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone))
        {
            return null;
        }

        foreach (var year in new[] { now.Year - 1, now.Year, now.Year + 1 })
        {
            if (DateTime.TryParseExact(
                    $"{date} {year}",
                    ["MMM d, htt yyyy", "MMM d, h:mmtt yyyy"],
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var local))
            {
                var reset = new DateTimeOffset(local, zone.GetUtcOffset(local));
                if (reset >= now.AddDays(-1))
                {
                    return reset;
                }
            }
        }

        return null;
    }

    // Current week (all models): 93% used · day 5 of 7 · resets Dec 26, 3pm (Europe/Madrid)
    [GeneratedRegex(
        @"^Current (?<kind>session|week)(?: \((?<scope>[^)\n]+)\))?: (?<used>\d+(?:\.\d+)?)% used(?:[^\n]*?resets (?<reset>[^(\n]+?) \((?<zone>[^)\n]+)\))?",
        RegexOptions.Multiline)]
    private static partial Regex LimitPattern();

    private sealed record Answer(string? Result);
}
