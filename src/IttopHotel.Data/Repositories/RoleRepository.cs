using System.Data;
using Microsoft.Data.SqlClient;
using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public sealed class RoleRepository : IRoleRepository
{
    private readonly DbConnectionFactory _factory;

    public RoleRepository(DbConnectionFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public async Task EnsureRoleAsync(string name, CancellationToken cancellationToken = default)
    {
        const string sql = @"
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = @Name)
BEGIN
    INSERT INTO dbo.Roles (Name) VALUES (@Name);
END";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 100) { Value = name });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT Id, Name, Description FROM dbo.Roles WHERE Name = @Name;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 100) { Value = name });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            return MapRole(reader);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT Id, Name, Description FROM dbo.Roles ORDER BY Id;";
        var result = new List<Role>();
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(MapRole(reader));
            }

            return result;
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    private static Role MapRole(SqlDataReader reader)
    {
        return new Role
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description"))
        };
    }
}
