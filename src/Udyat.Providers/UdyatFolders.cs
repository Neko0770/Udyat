namespace Udyat.Providers;

/// <summary>Carpetas donde Udyat guarda lo suyo, fuera de las de las IAs.</summary>
public static class UdyatFolders
{
    /// <summary>Nombre de <see cref="Queries"/>, para reconocerla también vista desde WSL.</summary>
    public const string QueriesName = "udyat-queries";

    private static readonly string Local =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Udyat");

    /// <summary>
    /// Carpeta vacía desde la que se pregunta a las IAs. Así no cargan la configuración de ningún proyecto y
    /// se distinguen las consultas de Udyat de las sesiones del usuario.
    /// </summary>
    public static string Queries { get; } = Path.Combine(Local, QueriesName);

    /// <summary>El historial de los límites y los ajustes.</summary>
    public static string Database { get; } = Path.Combine(Local, "udyat.db");

    /// <summary>Lo último que ha contado Antigravity de cada conversación. Solo existe si está conectado.</summary>
    public static string AntigravityStatus { get; } = Path.Combine(Local, "antigravity");
}
