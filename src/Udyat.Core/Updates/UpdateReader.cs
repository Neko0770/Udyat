using System.Collections.Concurrent;
using Udyat.Core.Detection;
using Udyat.Core.Usage;

namespace Udyat.Core.Updates;

/// <param name="Tool">La IA instalada, con su versión.</param>
/// <param name="Latest">La versión nueva.</param>
public sealed record PendingUpdate(DetectedTool Tool, string Latest);

/// <summary>Compara lo instalado con la última versión publicada. Solo avisa: Udyat no actualiza nada.</summary>
public sealed class UpdateReader(IReadOnlyList<ILatestVersionSource> sources, TimeProvider time)
{
    // Cada cuánto se vuelve a preguntar en internet por la última versión de una IA
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    private readonly ConcurrentDictionary<AiTool, (string Version, DateTimeOffset ReadAt)> _latest = new();

    /// <summary>Las IAs de la lista que tienen una versión más nueva.</summary>
    public async Task<IReadOnlyList<PendingUpdate>> ReadAsync(
        IReadOnlyList<DetectedTool> tools,
        CancellationToken cancellationToken = default)
    {
        // Solo se pregunta por las que hay
        var installed = tools.Where(tool => tool.Version is not null).ToList();
        await Task.WhenAll(sources
            .Where(source => installed.Any(tool => tool.Tool == source.Tool))
            .Select(source => RefreshAsync(source, cancellationToken)));

        return installed
            .Where(tool => _latest.TryGetValue(tool.Tool, out var latest) && IsNewer(latest.Version, tool.Version!))
            .Select(tool => new PendingUpdate(tool, _latest[tool.Tool].Version))
            .ToList();
    }

    private async Task RefreshAsync(ILatestVersionSource source, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        if (_latest.TryGetValue(source.Tool, out var last) && now - last.ReadAt < Interval)
        {
            return;
        }

        if (await source.ReadAsync(cancellationToken) is { } version)
        {
            _latest[source.Tool] = (version, now);
        }
    }

    /// <summary>Si una versión es más nueva que otra. «2.10.0» es más nueva que «2.9.0», y «2.0.0» que «2.0.0-beta».</summary>
    public static bool IsNewer(string latest, string installed)
    {
        var (latestNumber, latestIsBeta) = Parse(latest);
        var (installedNumber, installedIsBeta) = Parse(installed);

        return latestNumber > installedNumber
            || (latestNumber == installedNumber && installedIsBeta && !latestIsBeta);
    }

    private static (Version? Number, bool IsBeta) Parse(string text)
    {
        var parts = text.Split('-', 2);
        return (Version.TryParse(parts[0], out var number) ? number : null, parts.Length > 1);
    }
}
