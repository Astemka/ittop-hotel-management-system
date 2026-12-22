using Microsoft.Data.SqlClient;

namespace IttopHotel.Data;

public sealed class DbConnectionFactory
{
    public const string DefaultConnectionString =
        "Server=localhost,1433;Database=IttopHotel;User Id=sa;Password=YourStrong@Password123;TrustServerCertificate=True;";

    private readonly string _connectionString;

    public DbConnectionFactory()
        : this(DefaultConnectionString)
    {
    }

    public DbConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string is required.", nameof(connectionString));
        }

        _connectionString = connectionString;
    }

    public string ConnectionString => _connectionString;

    public SqlConnection Create()
    {
        return new SqlConnection(_connectionString);
    }

    public SqlConnection CreateOpen()
    {
        var connection = new SqlConnection(_connectionString);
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

    public async Task<SqlConnection> CreateOpenAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
