using Udyat.Core;

namespace Udyat.Data;

/// <summary>Guarda los ajustes en SQLite, cada uno en una fila.</summary>
public sealed class SqliteSettings(UdyatDatabase database) : ISettings
{
    public bool AlertsEnabled
    {
        get => Read("alerts") != "off";
        set => Write("alerts", value ? "on" : "off");
    }

    private string? Read(string key)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM settings WHERE key = $key";
        command.Parameters.AddWithValue("$key", key);

        return command.ExecuteScalar() as string;
    }

    private void Write(string key, string value)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO settings VALUES ($key, $value) ON CONFLICT (key) DO UPDATE SET value = excluded.value";
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    }
}
