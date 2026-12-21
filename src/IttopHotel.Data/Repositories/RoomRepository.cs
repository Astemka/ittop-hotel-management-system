using System.Data;
using Microsoft.Data.SqlClient;
using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public sealed class RoomRepository : IRoomRepository
{
    private readonly DbConnectionFactory _factory;

    public RoomRepository(DbConnectionFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public async Task<int> CreateAsync(Room room, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(room);
        const string sql = @"
INSERT INTO dbo.Rooms (Number, RoomTypeId, Floor, Description, ImageUrl, IsActive)
VALUES (@Number, @RoomTypeId, @Floor, @Description, @ImageUrl, @IsActive);
SELECT CAST(SCOPE_IDENTITY() AS INT);";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Number", SqlDbType.NVarChar, 10) { Value = room.Number });
            command.Parameters.Add(new SqlParameter("@RoomTypeId", SqlDbType.Int) { Value = room.RoomTypeId });
            command.Parameters.Add(new SqlParameter("@Floor", SqlDbType.Int) { Value = room.Floor });
            command.Parameters.Add(new SqlParameter("@Description", SqlDbType.NVarChar, 1000) { Value = (object?)room.Description ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@ImageUrl", SqlDbType.NVarChar, 500) { Value = (object?)room.ImageUrl ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@IsActive", SqlDbType.Bit) { Value = room.IsActive });
            object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return scalar is null or DBNull ? 0 : Convert.ToInt32(scalar);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<Room?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT Id, Number, RoomTypeId, Floor, Description, ImageUrl, IsActive FROM dbo.Rooms WHERE Id = @Id;";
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

            return MapRoom(reader);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<IReadOnlyList<Room>> GetAllAsync(bool onlyActive = false, CancellationToken cancellationToken = default)
    {
        string sql = onlyActive
            ? "SELECT Id, Number, RoomTypeId, Floor, Description, ImageUrl, IsActive FROM dbo.Rooms WHERE IsActive = 1 ORDER BY Number;"
            : "SELECT Id, Number, RoomTypeId, Floor, Description, ImageUrl, IsActive FROM dbo.Rooms ORDER BY Number;";
        var result = new List<Room>();
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(MapRoom(reader));
            }

            return result;
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task UpdateAsync(Room room, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(room);
        const string sql = @"
UPDATE dbo.Rooms
SET Number = @Number,
    RoomTypeId = @RoomTypeId,
    Floor = @Floor,
    Description = @Description,
    ImageUrl = @ImageUrl,
    IsActive = @IsActive
WHERE Id = @Id;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = room.Id });
            command.Parameters.Add(new SqlParameter("@Number", SqlDbType.NVarChar, 10) { Value = room.Number });
            command.Parameters.Add(new SqlParameter("@RoomTypeId", SqlDbType.Int) { Value = room.RoomTypeId });
            command.Parameters.Add(new SqlParameter("@Floor", SqlDbType.Int) { Value = room.Floor });
            command.Parameters.Add(new SqlParameter("@Description", SqlDbType.NVarChar, 1000) { Value = (object?)room.Description ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@ImageUrl", SqlDbType.NVarChar, 500) { Value = (object?)room.ImageUrl ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@IsActive", SqlDbType.Bit) { Value = room.IsActive });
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
        const string sql = @"DELETE FROM dbo.Rooms WHERE Id = @Id;";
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

    public async Task<IReadOnlyList<Service>> GetServicesAsync(int roomId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT s.Id, s.Name, s.Description, s.Price, s.IsActive
FROM dbo.Services s
INNER JOIN dbo.RoomServices rs ON rs.ServiceId = s.Id
WHERE rs.RoomId = @RoomId
ORDER BY s.Name;";
        var result = new List<Service>();
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@RoomId", SqlDbType.Int) { Value = roomId });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(new Service
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    Name = reader.GetString(reader.GetOrdinal("Name")),
                    Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description")),
                    Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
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

    public async Task AttachServiceAsync(int roomId, int serviceId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
IF NOT EXISTS (SELECT 1 FROM dbo.RoomServices WHERE RoomId = @RoomId AND ServiceId = @ServiceId)
BEGIN
    INSERT INTO dbo.RoomServices (RoomId, ServiceId) VALUES (@RoomId, @ServiceId);
END";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@RoomId", SqlDbType.Int) { Value = roomId });
            command.Parameters.Add(new SqlParameter("@ServiceId", SqlDbType.Int) { Value = serviceId });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task DetachServiceAsync(int roomId, int serviceId, CancellationToken cancellationToken = default)
    {
        const string sql = @"DELETE FROM dbo.RoomServices WHERE RoomId = @RoomId AND ServiceId = @ServiceId;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@RoomId", SqlDbType.Int) { Value = roomId });
            command.Parameters.Add(new SqlParameter("@ServiceId", SqlDbType.Int) { Value = serviceId });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<IReadOnlyList<RoomInventoryItem>> GetInventoryAsync(int roomId, CancellationToken cancellationToken = default)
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

    private static Room MapRoom(SqlDataReader reader)
    {
        return new Room
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Number = reader.GetString(reader.GetOrdinal("Number")),
            RoomTypeId = reader.GetInt32(reader.GetOrdinal("RoomTypeId")),
            Floor = reader.GetInt32(reader.GetOrdinal("Floor")),
            Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? null : reader.GetString(reader.GetOrdinal("Description")),
            ImageUrl = reader.IsDBNull(reader.GetOrdinal("ImageUrl")) ? null : reader.GetString(reader.GetOrdinal("ImageUrl")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
        };
    }
}
