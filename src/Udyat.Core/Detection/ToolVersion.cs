using System.Text.RegularExpressions;

namespace Udyat.Core.Detection;

/// <summary>Números de versión, que cada herramienta escribe a su manera: «2.1.3 (Claude Code)», «v1.5.22»…</summary>
public static partial class ToolVersion
{
    /// <summary>El número de versión que hay en un texto, o nulo si no hay ninguno.</summary>
    public static string? Find(string text)
    {
        var match = Pattern().Match(text);
        return match.Success ? match.Value : null;
    }

    [GeneratedRegex(@"\d+\.\d+(\.\d+)?(-[0-9A-Za-z.]+)?")]
    private static partial Regex Pattern();
}
