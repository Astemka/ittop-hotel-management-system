using System.Data;
using Microsoft.Data.SqlClient;
using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public sealed class ServiceRepository : IServiceRepository
{
    private readonly DbConnectionFactory _factory;

    public ServiceRepository(DbConnectionFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public async Task<int> CreateAsync(Service service, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(service);
        const string sql = @"
INSERT INTO dbo.Services (Name, Description, Price, IsActive)
VALUES (@Name, @Description, @Price, @IsActive);
SELECT CAST(SCOPE_IDENTITY() AS INT);";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 100) { Value = service.Name });
            command.Parameters.Add(new SqlParameter("@Description", SqlDbType.NVarChar, 500) { Value = (object?)service.Description ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Price", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = service.Price });
            command.Parameters.Add(new SqlParameter("@IsActive", SqlDbType.Bit) { Value = service.IsActive });
            object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return scalar is null or DBNull ? 0 : Convert.ToInt32(scalar);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<Service?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT Id, Name, Description, Price, IsActive FROM dbo.Services WHERE Id = @Id;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }
            return Map(reader);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<IReadOnlyList<Service>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT Id, Name, Description, Price, IsActive FROM dbo.Services ORDER BY Id;";
        var result = new List<Service>();
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(Map(reader));
            }
            return result;
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task UpdateAsync(Service service, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(service);
        const string sql = @"
UPDATE dbo.Services
SET Name = @Name, Description = @Description, Price = @Price, IsActive = @IsActive
WHERE Id = @Id;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = service.Id });
            command.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 100) { Value = service.Name });
            command.Parameters.Add(new SqlParameter("@Description", SqlDbType.NVarChar, 500) { Value = (object?)service.Description ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Price", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = service.Price });
            command.Parameters.Add(new SqlParameter("@IsActive", SqlDbType.Bit) { Value = service.IsActive });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"DELETE FROM dbo.Services WHERE Id = @Id;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    private static Service Map(SqlDataReader reader)
    {
        return new Service
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description")),
            Price = reader.GetDecimal(reader.GetOrdinal("Price")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
        };
    }
}
