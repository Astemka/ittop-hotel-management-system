using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace IttopHotel.Data.Tests;

internal static class TestDb
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public static string GetConnectionString()
    {
        IConfigurationRoot config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.Test.json", optional: false)
            .Build();

        string? cs = config.GetConnectionString("IttopHotelTests");
        if (string.IsNullOrWhiteSpace(cs))
        {
            throw new InvalidOperationException("Test connection string 'IttopHotelTests' is missing.");
        }

        return cs;
    }

    public static async Task ResetAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        await Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString);
            string dbName = builder.InitialCatalog;
            if (string.IsNullOrWhiteSpace(dbName))
            {
                throw new InvalidOperationException("Test database name is missing.");
            }

            var masterBuilder = new SqlConnectionStringBuilder(connectionString)
            {
                InitialCatalog = "master"
            };

            string sql = @"
DECLARE @db sysname = @DbName;
IF DB_ID(@db) IS NOT NULL
BEGIN
    DECLARE @kill nvarchar(max) = N'';
    SELECT @kill = @kill + N'ALTER DATABASE ' + QUOTENAME(@db) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(@db) + N';';
    EXEC sp_executesql @kill;
END";

            await using var connection = new SqlConnection(masterBuilder.ConnectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using (var cmd = new SqlCommand(sql, connection))
            {
                cmd.CommandTimeout = 120;
                cmd.Parameters.Add(new SqlParameter("@DbName", System.Data.SqlDbType.NVarChar, 128) { Value = dbName });
                await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            // Clear pools so subsequent connections don't attach to a dropped DB.
            SqlConnection.ClearAllPools();
        }
        finally
        {
            Gate.Release();
        }
    }
}
