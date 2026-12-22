using System.Data;
using Microsoft.Data.SqlClient;
using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public sealed class SeasonalPriceRepository : ISeasonalPriceRepository
{
    private readonly DbConnectionFactory _factory;

    public SeasonalPriceRepository(DbConnectionFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public async Task<int> CreateAsync(SeasonalPrice seasonalPrice, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(seasonalPrice);
        const string sql = @"
INSERT INTO dbo.SeasonalPrices (RoomTypeId, StartDate, EndDate, Multiplier)
VALUES (@RoomTypeId, @StartDate, @EndDate, @Multiplier);
SELECT CAST(SCOPE_IDENTITY() AS INT);";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@RoomTypeId", SqlDbType.Int) { Value = (object?)seasonalPrice.RoomTypeId ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@StartDate", SqlDbType.Date) { Value = seasonalPrice.StartDate.ToDateTime(TimeOnly.MinValue) });
            command.Parameters.Add(new SqlParameter("@EndDate", SqlDbType.Date) { Value = seasonalPrice.EndDate.ToDateTime(TimeOnly.MinValue) });
            command.Parameters.Add(new SqlParameter("@Multiplier", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = seasonalPrice.Multiplier });
            object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return scalar is null or DBNull ? 0 : Convert.ToInt32(scalar);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<SeasonalPrice?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT Id, RoomTypeId, StartDate, EndDate, Multiplier FROM dbo.SeasonalPrices WHERE Id = @Id;";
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

    public async Task<IReadOnlyList<SeasonalPrice>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT Id, RoomTypeId, StartDate, EndDate, Multiplier FROM dbo.SeasonalPrices ORDER BY Id;";
        var result = new List<SeasonalPrice>();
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

    public async Task<decimal> GetEffectiveMultiplierAsync(int roomTypeId, DateOnly date, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT TOP 1 Multiplier
FROM dbo.SeasonalPrices
WHERE @Date >= StartDate AND @Date <= EndDate
  AND (RoomTypeId = @RoomTypeId OR RoomTypeId IS NULL)
ORDER BY CASE WHEN RoomTypeId = @RoomTypeId THEN 0 ELSE 1 END, Id DESC;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@RoomTypeId", SqlDbType.Int) { Value = roomTypeId });
            command.Parameters.Add(new SqlParameter("@Date", SqlDbType.Date) { Value = date.ToDateTime(TimeOnly.MinValue) });
            object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (scalar is null || scalar is DBNull)
            {
                return 1.00m;
            }

            return Convert.ToDecimal(scalar);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task UpdateAsync(SeasonalPrice seasonalPrice, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(seasonalPrice);
        const string sql = @"
UPDATE dbo.SeasonalPrices
SET RoomTypeId = @RoomTypeId,
    StartDate = @StartDate,
    EndDate = @EndDate,
    Multiplier = @Multiplier
WHERE Id = @Id;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = seasonalPrice.Id });
            command.Parameters.Add(new SqlParameter("@RoomTypeId", SqlDbType.Int) { Value = (object?)seasonalPrice.RoomTypeId ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@StartDate", SqlDbType.Date) { Value = seasonalPrice.StartDate.ToDateTime(TimeOnly.MinValue) });
            command.Parameters.Add(new SqlParameter("@EndDate", SqlDbType.Date) { Value = seasonalPrice.EndDate.ToDateTime(TimeOnly.MinValue) });
            command.Parameters.Add(new SqlParameter("@Multiplier", SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = seasonalPrice.Multiplier });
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
        const string sql = @"DELETE FROM dbo.SeasonalPrices WHERE Id = @Id;";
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

    private static SeasonalPrice Map(SqlDataReader reader)
    {
        int roomTypeOrdinal = reader.GetOrdinal("RoomTypeId");
        return new SeasonalPrice
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            RoomTypeId = reader.IsDBNull(roomTypeOrdinal) ? null : reader.GetInt32(roomTypeOrdinal),
            StartDate = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("StartDate"))),
            EndDate = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("EndDate"))),
            Multiplier = reader.GetDecimal(reader.GetOrdinal("Multiplier"))
        };
    }
}
