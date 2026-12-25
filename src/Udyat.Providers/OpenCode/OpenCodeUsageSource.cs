using System.Text.Json;
using Udyat.Core.Commands;
using Udyat.Core.Usage;

namespace Udyat.Providers.OpenCode;

/// <summary>
/// Lee lo gastado en OpenCode 2 con «opencode stats --json». OpenCode no dice cuánto queda de sus modelos
/// gratuitos, así que su límite es siempre desconocido.
/// </summary>
public sealed class OpenCodeUsageSource(TimeProvider time) : IUsageSource
{
    private const int Days = 7;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // Con «--standalone» no deja en marcha el servicio en segundo plano de OpenCode
    private static readonly string[] Arguments = ["stats", "--days", $"{Days}", "--json", "--standalone"];

    public AiTool Tool => KnownTools.OpenCode;

    public async Task<IReadOnlyList<LimitPool>?> ReadAsync(
        ICommandRunner runner,
        CancellationToken cancellationToken = default)
    {
        var result = await runner.RunAsync("opencode", Arguments, Timeout, cancellationToken);

        return result.Status == CommandStatus.NotFound
            ? null
            : [LimitPool.Unknown(Tool, time.GetUtcNow(), result.Succeeded ? Parse(result.Output) : null)];
    }

    private static SpentUsage? Parse(string output)
    {
        try
        {
            return JsonSerializer.Deserialize<Stats>(output, Json) is { Sessions: { } sessions, Tokens: { } tokens }
                ? new SpentUsage(TimeSpan.FromDays(Days), tokens.Input + tokens.Output + tokens.Reasoning, sessions)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record Stats(int? Sessions, TokenCount? Tokens);

    private sealed record TokenCount(long Input, long Output, long Reasoning);
}
