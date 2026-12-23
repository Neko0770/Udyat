using System.Globalization;

namespace Udyat.Core.Local;

/// <summary>Un agente local que el usuario ha añadido a mano.</summary>
/// <param name="Name">Nombre que se enseña.</param>
/// <param name="Target">Cómo saber si está en marcha: el nombre de su proceso («ollama») o su puerto («11434»).</param>
public sealed record LocalAgent(string Name, string Target)
{
    /// <summary>El puerto, si es lo que se ha puesto.</summary>
    public int? Port =>
        int.TryParse(Target, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port is > 0 and <= 65535
            ? port
            : null;

    /// <summary>El nombre del proceso como lo da Windows, que es sin «.exe».</summary>
    public string ProcessName =>
        Target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? Target[..^4] : Target;
}
