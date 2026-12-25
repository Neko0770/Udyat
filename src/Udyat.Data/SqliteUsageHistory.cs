using System.Text.Json;
using Microsoft.Data.Sqlite;
using Udyat.Core.History;
using Udyat.Core.Usage;

namespace Udyat.Data;

/// <summary>Guarda en SQLite las lecturas de los límites.</summary>
public sealed class SqliteUsageHistory(UdyatDatabase database, TimeProvider time) : IUsageHistory
{
    // Medio año da para todas las estadísticas, y así el archivo no crece sin fin
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(180);

    public void Add(IReadOnlyList<LimitPool> pools)
    {
        try
        {
            Save(pools);
        }
        catch (SqliteException)
        {
            // Sin sitio en el disco o archivo ocupado: se pierde esta lectura, y dentro de cinco minutos habrá otra
        }
    }

    public IReadOnlyList<LimitPool> LoadLatest()
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, tools, length_seconds, read_at, used_percent, resets_at
            FROM pools JOIN samples ON pool_id = id
            WHERE read_at = (SELECT MAX(read_at) FROM samples WHERE pool_id = id)
            ORDER BY pools.rowid, length_seconds
            """;

        // Una fila por ventana: se juntan las de la misma bolsa
        var pools = new List<LimitPool>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var window = new UsageWindow(TimeSpan.FromSeconds(reader.GetInt64(3)), reader.GetDouble(5), ReadTime(reader, 6));
            if (pools.LastOrDefault() is { } last && last.Id == reader.GetString(0))
            {
                pools[^1] = last with { Windows = [.. last.Windows, window] };
            }
            else
            {
                pools.Add(new LimitPool(
                    reader.GetString(0),
                    reader.GetString(1),
                    JsonSerializer.Deserialize<List<AiTool>>(reader.GetString(2)) ?? [],
                    [window],
                    DateTimeOffset.FromUnixTimeSeconds(reader.GetInt64(4))));
            }
        }

        return pools;
    }

    public IReadOnlyList<UsageSample> Load(DateTimeOffset since)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT pool_id, length_seconds, read_at, used_percent, resets_at
            FROM samples WHERE read_at >= $since ORDER BY read_at
            """;
        command.Parameters.AddWithValue("$since", since.ToUnixTimeSeconds());

        var samples = new List<UsageSample>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            samples.Add(new UsageSample(
                reader.GetString(0),
                TimeSpan.FromSeconds(reader.GetInt64(1)),
                DateTimeOffset.FromUnixTimeSeconds(reader.GetInt64(2)),
                reader.GetDouble(3),
                ReadTime(reader, 4)));
        }

        return samples;
    }

    private void Save(IReadOnlyList<LimitPool> pools)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction(); // Todo de una vez: o se guarda la lectura entera o nada

        foreach (var pool in pools.Where(pool => pool.Windows.Count > 0))
        {
            Execute(
                connection,
                transaction,
                """
                INSERT INTO pools (id, name, tools) VALUES ($id, $name, $tools)
                ON CONFLICT (id) DO UPDATE SET name = excluded.name, tools = excluded.tools
                """,
                ("$id", pool.Id),
                ("$name", pool.Name),
                ("$tools", JsonSerializer.Serialize(pool.Tools)));

            foreach (var window in pool.Windows)
            {
                Execute(
                    connection,
                    transaction,
                    "INSERT OR IGNORE INTO samples VALUES ($pool, $length, $read, $used, $resets)",
                    ("$pool", pool.Id),
                    ("$length", (long)window.Length.TotalSeconds),
                    ("$read", pool.ReadAt.ToUnixTimeSeconds()),
                    ("$used", window.UsedPercent),
                    ("$resets", window.ResetsAt?.ToUnixTimeSeconds()));
            }
        }

        Execute(
            connection,
            transaction,
            "DELETE FROM samples WHERE read_at < $oldest",
            ("$oldest", (time.GetUtcNow() - MaxAge).ToUnixTimeSeconds()));

        transaction.Commit();
    }

    private static DateTimeOffset? ReadTime(SqliteDataReader reader, int column) =>
        reader.IsDBNull(column) ? null : DateTimeOffset.FromUnixTimeSeconds(reader.GetInt64(column));

    private static void Execute(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sql,
        params ReadOnlySpan<(string Name, object? Value)> parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        command.ExecuteNonQuery();
    }
}
