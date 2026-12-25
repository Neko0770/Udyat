using Microsoft.Data.Sqlite;

namespace Udyat.Data;

/// <summary>La base de datos local de Udyat, un solo archivo SQLite.</summary>
/// <param name="file">Ruta del archivo. Si no existe, se crea.</param>
public sealed class UdyatDatabase(string file)
{
    // Si algún día cambian las tablas, se sube este número y se añade cómo pasar del anterior
    private const int Version = 1;

    // Códigos de error de SQLite
    private const int Corrupt = 11;
    private const int NotADatabase = 26;

    private const string Tables = """
        CREATE TABLE IF NOT EXISTS pools (
            id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            tools TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS samples (
            pool_id TEXT NOT NULL,
            length_seconds INTEGER NOT NULL,
            read_at INTEGER NOT NULL,
            used_percent REAL NOT NULL,
            resets_at INTEGER,
            PRIMARY KEY (pool_id, length_seconds, read_at)
        ) WITHOUT ROWID;
        CREATE TABLE IF NOT EXISTS settings (
            key TEXT PRIMARY KEY,
            value TEXT NOT NULL
        );
        """;

    private readonly object _lock = new();
    private bool _isReady;

    /// <summary>Abre una conexión, y la primera vez crea las tablas.</summary>
    public SqliteConnection Open()
    {
        lock (_lock) // Al arrancar, varias partes de Udyat la abren a la vez
        {
            if (!_isReady)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                try
                {
                    CreateTables();
                }
                catch (SqliteException exception) when (exception.SqliteErrorCode is Corrupt or NotADatabase)
                {
                    // Está estropeada: se aparta y se empieza otra, que perder el historial es mejor que no arrancar
                    File.Move(file, file + ".bak", overwrite: true);
                    File.Delete(file + "-wal"); // Los cambios pendientes de la vieja no pueden acabar en la nueva
                    File.Delete(file + "-shm");
                    CreateTables();
                }

                _isReady = true;
            }
        }

        return Connect();
    }

    private void CreateTables()
    {
        using var connection = Connect();
        using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA journal_mode = WAL; {Tables} PRAGMA user_version = {Version};";
        command.ExecuteNonQuery();
    }

    // Sin «pooling» el archivo queda libre al cerrar cada conexión, y con SQLite abrir otra no cuesta casi nada
    private SqliteConnection Connect()
    {
        var connection = new SqliteConnection($"Data Source={file};Pooling=False");
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
