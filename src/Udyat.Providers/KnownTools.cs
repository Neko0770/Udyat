using Udyat.Core.Detection;
using Udyat.Core.Usage;

namespace Udyat.Providers;

/// <summary>Las IAs que Udyat sabe leer.</summary>
public static class KnownTools
{
    public static AiTool Claude { get; } = new("claude", "Claude");

    public static AiTool Antigravity { get; } = new("antigravity", "Antigravity");

    public static AiTool OpenCode { get; } = new("opencode", "OpenCode");

    /// <summary>Con el comando de cada una, en el orden en que se enseñan.</summary>
    public static IReadOnlyList<ToolDefinition> All { get; } =
    [
        new(Claude, "claude"),
        new(Antigravity, "agy"),
        new(OpenCode, "opencode"),
    ];
}
