using System.Data;
using Microsoft.Data.SqlClient;
using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public sealed class InventoryRepository : IInventoryRepository
{
    private readonly DbConnectionFactory _factory;

    public InventoryRepository(DbConnectionFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public async Task<int> CreateAsync(InventoryItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        const string sql = @"
INSERT INTO dbo.InventoryItems (Name, Description, Unit)
VALUES (@Name, @Description, @Unit);
SELECT CAST(SCOPE_IDENTITY() AS INT);";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 100) { Value = item.Name });
            command.Parameters.Add(new SqlParameter("@Description", SqlDbType.NVarChar, 500) { Value = (object?)item.Description ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Unit", SqlDbType.NVarChar, 50) { Value = item.Unit });
            object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return scalar is null or DBNull ? 0 : Convert.ToInt32(scalar);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<InventoryItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT Id, Name, Description, Unit FROM dbo.InventoryItems WHERE Id = @Id;";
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

    public async Task<IReadOnlyList<InventoryItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT Id, Name, Description, Unit FROM dbo.InventoryItems ORDER BY Id;";
        var result = new List<InventoryItem>();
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

    public async Task UpdateAsync(InventoryItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        const string sql = @"
UPDATE dbo.InventoryItems
SET Name = @Name, Description = @Description, Unit = @Unit
WHERE Id = @Id;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = item.Id });
            command.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 100) { Value = item.Name });
            command.Parameters.Add(new SqlParameter("@Description", SqlDbType.NVarChar, 500) { Value = (object?)item.Description ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@Unit", SqlDbType.NVarChar, 50) { Value = item.Unit });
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
        const string sql = @"DELETE FROM dbo.InventoryItems WHERE Id = @Id;";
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

    public async Task<IReadOnlyList<RoomInventoryItem>> GetRoomInventoryAsync(int roomId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT i.Id AS InventoryItemId, i.Name, i.Description, i.Unit, ri.Quantity
FROM dbo.RoomInventories ri
INNER JOIN dbo.InventoryItems i ON i.Id = ri.InventoryItemId
WHERE ri.RoomId = @RoomId
ORDER BY i.Name;";
        var result = new List<RoomInventoryItem>();
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@RoomId", SqlDbType.Int) { Value = roomId });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(new RoomInventoryItem
                {
                    InventoryItemId = reader.GetInt32(reader.GetOrdinal("InventoryItemId")),
                    Name = reader.GetString(reader.GetOrdinal("Name")),
                    Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description")),
                    Unit = reader.GetString(reader.GetOrdinal("Unit")),
                    Quantity = reader.GetInt32(reader.GetOrdinal("Quantity"))
                });
            }
            return result;
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task SetRoomInventoryAsync(int roomId, int itemId, int quantity, CancellationToken cancellationToken = default)
    {
        const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.RoomInventories WHERE RoomId = @RoomId AND InventoryItemId = @InventoryItemId)
BEGIN
    UPDATE dbo.RoomInventories SET Quantity = @Quantity WHERE RoomId = @RoomId AND InventoryItemId = @InventoryItemId;
END
ELSE
BEGIN
    INSERT INTO dbo.RoomInventories (RoomId, InventoryItemId, Quantity) VALUES (@RoomId, @InventoryItemId, @Quantity);
END";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@RoomId", SqlDbType.Int) { Value = roomId });
            command.Parameters.Add(new SqlParameter("@InventoryItemId", SqlDbType.Int) { Value = itemId });
            command.Parameters.Add(new SqlParameter("@Quantity", SqlDbType.Int) { Value = quantity });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task RemoveRoomInventoryAsync(int roomId, int itemId, CancellationToken cancellationToken = default)
    {
        const string sql = @"DELETE FROM dbo.RoomInventories WHERE RoomId = @RoomId AND InventoryItemId = @InventoryItemId;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@RoomId", SqlDbType.Int) { Value = roomId });
            command.Parameters.Add(new SqlParameter("@InventoryItemId", SqlDbType.Int) { Value = itemId });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    private static InventoryItem Map(SqlDataReader reader)
    {
        return new InventoryItem
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description")),
            Unit = reader.GetString(reader.GetOrdinal("Unit"))
        };
    }
}
