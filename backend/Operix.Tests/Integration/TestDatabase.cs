using Npgsql;

namespace Operix.Tests.Integration;

/// <summary>
/// The integration tests run against a real PostgreSQL in a throwaway database.
/// Set OPERIX_TEST_CONNECTION (for example Host=127.0.0.1;Port=5432;Database=operix_test;Username=...;Password=...).
/// Without it the integration tests are skipped.
/// </summary>
public static class TestDatabase
{
    public const string ConnectionVariable = "OPERIX_TEST_CONNECTION";
    private const string RequiredSuffix = "_test";

    public static string? ConnectionString => Environment.GetEnvironmentVariable(ConnectionVariable);

    /// <summary>Drops the test database so every run starts from the migrations.</summary>
    public static async Task RecreateAsync(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var database = builder.Database;

        // The database is dropped, so refuse anything that is not clearly a test database.
        if (string.IsNullOrEmpty(database) || !database.EndsWith(RequiredSuffix, StringComparison.Ordinal))
            throw new InvalidOperationException($"{ConnectionVariable} must point to a database whose name ends with '{RequiredSuffix}'.");

        builder.Database = "postgres";
        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        // Identifiers cannot be parameters; the name was checked above and is quoted here.
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{database.Replace("\"", "\"\"")}\" WITH (FORCE)", connection);
        await drop.ExecuteNonQueryAsync();
    }
}
