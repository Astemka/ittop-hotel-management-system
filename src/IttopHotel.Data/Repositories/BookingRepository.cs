using System.Data;
using Microsoft.Data.SqlClient;
using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public sealed class BookingRepository : IBookingRepository
{
    private readonly DbConnectionFactory _factory;

    public BookingRepository(DbConnectionFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public async Task<int> CreateAsync(Booking booking, IReadOnlyCollection<BookingServiceItem> services, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(booking);
        ArgumentNullException.ThrowIfNull(services);

        if (booking.CheckOut <= booking.CheckIn)
        {
            throw new ArgumentException("CheckOut must be greater than CheckIn.", nameof(booking));
        }

        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlTransaction transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken).ConfigureAwait(false);

            try
            {
                bool available = await IsRoomAvailableInternalAsync(connection, transaction, booking.RoomId, booking.CheckIn, booking.CheckOut, cancellationToken).ConfigureAwait(false);
                if (!available)
                {
                    throw new InvalidOperationException("Room is not available for the selected dates.");
                }

                decimal basePrice = await GetRoomBasePriceAsync(connection, transaction, booking.RoomId, cancellationToken).ConfigureAwait(false);
                int roomTypeId = await GetRoomTypeIdAsync(connection, transaction, booking.RoomId, cancellationToken).ConfigureAwait(false);

                decimal total = 0m;
                for (DateOnly date = booking.CheckIn; date < booking.CheckOut; date = date.AddDays(1))
                {
                    decimal multiplier = await GetEffectiveMultiplierInternalAsync(connection, transaction, roomTypeId, date, cancellationToken).ConfigureAwait(false);
                    total += basePrice * multiplier;
                }

                var serviceSnapshots = new List<(int ServiceId, int Quantity, decimal UnitPrice)>();
                foreach (BookingServiceItem item in services)
                {
                    if (item.Quantity < 1)
                    {
                        throw new ArgumentException("Service quantity must be >= 1.", nameof(services));
                    }

                    decimal unitPrice = await GetServicePriceAsync(connection, transaction, item.ServiceId, cancellationToken).ConfigureAwait(false);
                    serviceSnapshots.Add((item.ServiceId, item.Quantity, unitPrice));
                    total += unitPrice * item.Quantity;
                }

                const string insertBookingSql = @"
INSERT INTO dbo.Bookings (UserId, RoomId, StatusId, CheckIn, CheckOut, GuestCount, TotalPrice, CreatedAt, UpdatedAt)
VALUES (@UserId, @RoomId, @StatusId, @CheckIn, @CheckOut, @GuestCount, @TotalPrice, @CreatedAt, NULL);
SELECT CAST(SCOPE_IDENTITY() AS INT);";

                int bookingId;
                await using (SqlCommand insertBooking = new SqlCommand(insertBookingSql, connection, transaction))
                {
                    insertBooking.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = booking.UserId });
                    insertBooking.Parameters.Add(new SqlParameter("@RoomId", SqlDbType.Int) { Value = booking.RoomId });
                    insertBooking.Parameters.Add(new SqlParameter("@StatusId", SqlDbType.Int) { Value = booking.StatusId });
                    insertBooking.Parameters.Add(new SqlParameter("@CheckIn", SqlDbType.Date) { Value = booking.CheckIn.ToDateTime(TimeOnly.MinValue) });
                    insertBooking.Parameters.Add(new SqlParameter("@CheckOut", SqlDbType.Date) { Value = booking.CheckOut.ToDateTime(TimeOnly.MinValue) });
                    insertBooking.Parameters.Add(new SqlParameter("@GuestCount", SqlDbType.Int) { Value = booking.GuestCount });
                    insertBooking.Parameters.Add(new SqlParameter("@TotalPrice", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = total });
                    insertBooking.Parameters.Add(new SqlParameter("@CreatedAt", SqlDbType.DateTime2) { Value = booking.CreatedAt == default ? DateTime.UtcNow : booking.CreatedAt });

                    object? scalar = await insertBooking.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                    bookingId = scalar is null or DBNull ? 0 : Convert.ToInt32(scalar);
                }

                const string insertServiceSql = @"
INSERT INTO dbo.BookingServices (BookingId, ServiceId, Quantity, UnitPrice)
VALUES (@BookingId, @ServiceId, @Quantity, @UnitPrice);";

                foreach ((int serviceId, int quantity, decimal unitPrice) in serviceSnapshots)
                {
                    await using SqlCommand insertService = new SqlCommand(insertServiceSql, connection, transaction);
                    insertService.Parameters.Add(new SqlParameter("@BookingId", SqlDbType.Int) { Value = bookingId });
                    insertService.Parameters.Add(new SqlParameter("@ServiceId", SqlDbType.Int) { Value = serviceId });
                    insertService.Parameters.Add(new SqlParameter("@Quantity", SqlDbType.Int) { Value = quantity });
                    insertService.Parameters.Add(new SqlParameter("@UnitPrice", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = unitPrice });
                    await insertService.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return bookingId;
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (SqlException rollbackEx)
                {
                    Console.Error.WriteLine(rollbackEx);
                }

                throw;
            }
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<bool> IsRoomAvailableAsync(int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken cancellationToken = default)
    {
        if (checkOut <= checkIn)
        {
            return false;
        }

        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            return await IsRoomAvailableInternalAsync(connection, null, roomId, checkIn, checkOut, cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<Booking?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT Id, UserId, RoomId, StatusId, CheckIn, CheckOut, GuestCount, TotalPrice, CreatedAt, UpdatedAt
FROM dbo.Bookings
WHERE Id = @Id;";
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

            return MapBooking(reader);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<IReadOnlyList<Booking>> GetByUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT Id, UserId, RoomId, StatusId, CheckIn, CheckOut, GuestCount, TotalPrice, CreatedAt, UpdatedAt
FROM dbo.Bookings
WHERE UserId = @UserId
ORDER BY CreatedAt DESC;";
        var result = new List<Booking>();
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(MapBooking(reader));
            }

            return result;
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT Id, UserId, RoomId, StatusId, CheckIn, CheckOut, GuestCount, TotalPrice, CreatedAt, UpdatedAt
FROM dbo.Bookings
ORDER BY CreatedAt DESC;";
        var result = new List<Booking>();
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(MapBooking(reader));
            }

            return result;
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task CancelAsync(int bookingId, int userId, CancellationToken cancellationToken = default)
    {
        const string selectSql = @"SELECT UserId, CheckIn, StatusId FROM dbo.Bookings WHERE Id = @Id;";
        const string cancelSql = @"
UPDATE dbo.Bookings
SET StatusId = 2, UpdatedAt = @UpdatedAt
WHERE Id = @Id;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);

            int ownerId;
            DateOnly checkIn;
            int statusId;
            await using (SqlCommand select = new SqlCommand(selectSql, connection))
            {
                select.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = bookingId });
                await using SqlDataReader reader = await select.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    throw new InvalidOperationException("Booking not found.");
                }

                ownerId = reader.GetInt32(reader.GetOrdinal("UserId"));
                checkIn = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("CheckIn")));
                statusId = reader.GetInt32(reader.GetOrdinal("StatusId"));
            }

            if (ownerId != userId)
            {
                throw new InvalidOperationException("Booking does not belong to the specified user.");
            }

            if (checkIn <= DateOnly.FromDateTime(DateTime.UtcNow))
            {
                throw new InvalidOperationException("Cannot cancel a booking on or after its check-in date.");
            }

            if (statusId == 2)
            {
                return;
            }

            await using SqlCommand cancel = new SqlCommand(cancelSql, connection);
            cancel.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = bookingId });
            cancel.Parameters.Add(new SqlParameter("@UpdatedAt", SqlDbType.DateTime2) { Value = DateTime.UtcNow });
            await cancel.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task UpdateStatusAsync(int bookingId, int statusId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
UPDATE dbo.Bookings
SET StatusId = @StatusId, UpdatedAt = @UpdatedAt
WHERE Id = @Id;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = bookingId });
            command.Parameters.Add(new SqlParameter("@StatusId", SqlDbType.Int) { Value = statusId });
            command.Parameters.Add(new SqlParameter("@UpdatedAt", SqlDbType.DateTime2) { Value = DateTime.UtcNow });
            int affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (affected == 0)
            {
                throw new InvalidOperationException("Booking not found.");
            }
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    private static async Task<bool> IsRoomAvailableInternalAsync(SqlConnection connection, SqlTransaction? transaction, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken cancellationToken)
    {
        const string sql = @"
SELECT CASE WHEN EXISTS (
    SELECT 1
    FROM dbo.Bookings
    WHERE RoomId = @RoomId
      AND StatusId IN (1, 3)
      AND CheckIn < @CheckOut
      AND CheckOut > @CheckIn
) THEN 1 ELSE 0 END;";
        await using SqlCommand command = transaction is null ? new SqlCommand(sql, connection) : new SqlCommand(sql, connection, transaction);
        command.Parameters.Add(new SqlParameter("@RoomId", SqlDbType.Int) { Value = roomId });
        command.Parameters.Add(new SqlParameter("@CheckIn", SqlDbType.Date) { Value = checkIn.ToDateTime(TimeOnly.MinValue) });
        command.Parameters.Add(new SqlParameter("@CheckOut", SqlDbType.Date) { Value = checkOut.ToDateTime(TimeOnly.MinValue) });
        object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        int exists = scalar is null or DBNull ? 0 : Convert.ToInt32(scalar);
        return exists == 0;
    }

    private static async Task<decimal> GetRoomBasePriceAsync(SqlConnection connection, SqlTransaction transaction, int roomId, CancellationToken cancellationToken)
    {
        const string sql = @"
SELECT rt.BasePrice
FROM dbo.Rooms r
INNER JOIN dbo.RoomTypes rt ON rt.Id = r.RoomTypeId
WHERE r.Id = @RoomId;";
        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add(new SqlParameter("@RoomId", SqlDbType.Int) { Value = roomId });
        object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (scalar is null || scalar is DBNull)
        {
            throw new InvalidOperationException("Room or room type not found.");
        }

        return Convert.ToDecimal(scalar);
    }

    private static async Task<int> GetRoomTypeIdAsync(SqlConnection connection, SqlTransaction transaction, int roomId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT RoomTypeId FROM dbo.Rooms WHERE Id = @RoomId;";
        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add(new SqlParameter("@RoomId", SqlDbType.Int) { Value = roomId });
        object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (scalar is null || scalar is DBNull)
        {
            throw new InvalidOperationException("Room not found.");
        }

        return Convert.ToInt32(scalar);
    }

    private static async Task<decimal> GetEffectiveMultiplierInternalAsync(SqlConnection connection, SqlTransaction transaction, int roomTypeId, DateOnly date, CancellationToken cancellationToken)
    {
        const string sql = @"
SELECT TOP 1 Multiplier
FROM dbo.SeasonalPrices
WHERE @Date >= StartDate AND @Date <= EndDate
  AND (RoomTypeId = @RoomTypeId OR RoomTypeId IS NULL)
ORDER BY CASE WHEN RoomTypeId = @RoomTypeId THEN 0 ELSE 1 END, Id DESC;";
        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add(new SqlParameter("@RoomTypeId", SqlDbType.Int) { Value = roomTypeId });
        command.Parameters.Add(new SqlParameter("@Date", SqlDbType.Date) { Value = date.ToDateTime(TimeOnly.MinValue) });
        object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (scalar is null || scalar is DBNull)
        {
            return 1.00m;
        }

        return Convert.ToDecimal(scalar);
    }

    private static async Task<decimal> GetServicePriceAsync(SqlConnection connection, SqlTransaction transaction, int serviceId, CancellationToken cancellationToken)
    {
        const string sql = @"SELECT Price FROM dbo.Services WHERE Id = @ServiceId AND IsActive = 1;";
        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add(new SqlParameter("@ServiceId", SqlDbType.Int) { Value = serviceId });
        object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (scalar is null || scalar is DBNull)
        {
            throw new InvalidOperationException("Service not found or inactive.");
        }

        return Convert.ToDecimal(scalar);
    }

    private static Booking MapBooking(SqlDataReader reader)
    {
        int updatedAtOrdinal = reader.GetOrdinal("UpdatedAt");
        return new Booking
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
            RoomId = reader.GetInt32(reader.GetOrdinal("RoomId")),
            StatusId = reader.GetInt32(reader.GetOrdinal("StatusId")),
            CheckIn = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("CheckIn"))),
            CheckOut = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("CheckOut"))),
            GuestCount = reader.GetInt32(reader.GetOrdinal("GuestCount")),
            TotalPrice = reader.GetDecimal(reader.GetOrdinal("TotalPrice")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            UpdatedAt = reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal)
        };
    }
}
