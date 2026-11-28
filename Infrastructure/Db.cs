// 数据库访问（对应 Go 版 Infrastructure/db，Dapper + MySqlConnector）。
namespace RuoYi.Infrastructure;

using Dapper;
using MySqlConnector;
using RuoYi.Config;

public static class Db
{
    private static string _connectionString = "";

    public static void Init()
    {
        var m = AppConfig.Current.Database.Master;
        var builder = new MySqlConnectionStringBuilder
        {
            Server = m.Host,
            Port = (uint)m.Port,
            Database = m.Database,
            UserID = m.Username,
            Password = m.Password,
            CharacterSet = "utf8mb4",
            ConnectionTimeout = 10,
            AllowUserVariables = true,
            Pooling = true,
            MaximumPoolSize = (uint)Math.Max(m.MaxOpenConns, 1),
            MinimumPoolSize = (uint)Math.Clamp(m.MaxIdleConns, 0, Math.Max(m.MaxOpenConns, 1)),
        };
        _connectionString = builder.ConnectionString;

        // 列名 user_id -> 属性 UserId 自动映射
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    public static MySqlConnection Open()
    {
        var conn = new MySqlConnection(_connectionString);
        conn.Open();
        return conn;
    }

    public static async Task<List<T>> QueryAsync<T>(string sql, object? param = null, CancellationToken ct = default)
    {
        await using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        var rows = await conn.QueryAsync<T>(new CommandDefinition(sql, param, cancellationToken: ct));
        return rows.ToList();
    }

    public static async Task<T?> FirstAsync<T>(string sql, object? param = null, CancellationToken ct = default)
    {
        await using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        return await conn.QueryFirstOrDefaultAsync<T>(new CommandDefinition(sql, param, cancellationToken: ct));
    }

    public static async Task<int> ExecuteAsync(string sql, object? param = null, CancellationToken ct = default)
    {
        await using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        return await conn.ExecuteAsync(new CommandDefinition(sql, param, cancellationToken: ct));
    }

    public static async Task<long> ScalarLongAsync(string sql, object? param = null, CancellationToken ct = default)
    {
        await using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        var v = await conn.ExecuteScalarAsync<object?>(new CommandDefinition(sql, param, cancellationToken: ct));
        return v is null or DBNull ? 0 : Convert.ToInt64(v);
    }

    public static async Task<int> ScalarIntAsync(string sql, object? param = null, CancellationToken ct = default)
    {
        var v = await ScalarLongAsync(sql, param, ct);
        return (int)v;
    }

    public static async Task<string?> ScalarStringAsync(string sql, object? param = null, CancellationToken ct = default)
    {
        await using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        var v = await conn.ExecuteScalarAsync<object?>(new CommandDefinition(sql, param, cancellationToken: ct));
        return v is null or DBNull ? null : Convert.ToString(v);
    }
}
