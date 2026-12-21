using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;
using Microsoft.Data.SqlClient;

namespace IttopHotel.Data.Tests;

public class BookingRepositoryTests : IAsyncLifetime
{
    private string _cs = string.Empty;
    private DbConnectionFactory _factory = null!;
    private BookingRepository _bookings = null!;
    private UserRepository _users = null!;

    public async Task InitializeAsync()
    {
        _cs = TestDb.GetConnectionString();
        await TestDb.ResetAsync(_cs);
        _factory = new DbConnectionFactory(_cs);
        var initializer = new DatabaseInitializer(_factory);
        await initializer.InitializeAsync();
        _bookings = new BookingRepository(_factory);
        _users = new UserRepository(_factory);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<int> CreateCustomerAsync(string email = "customer@test.local")
    {
        var user = new User { Email = email, FullName = "Test Customer", IsActive = true, CreatedAt = DateTime.UtcNow };
        int id = await _users.CreateAsync(user, "Password123!");
        await _users.AddToRoleAsync(id, "Customer");
        return id;
    }

    private async Task<int> GetRoomIdByNumberAsync(string number)
    {
        await using var connection = new SqlConnection(_cs);
        await connection.OpenAsync();
        await using var cmd = new SqlCommand("SELECT Id FROM dbo.Rooms WHERE Number = @Number;", connection);
        cmd.Parameters.Add(new SqlParameter("@Number", System.Data.SqlDbType.NVarChar, 10) { Value = number });
        object? scalar = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(scalar);
    }

    private async Task<int> GetServiceIdByNameAsync(string name)
    {
        await using var connection = new SqlConnection(_cs);
        await connection.OpenAsync();
        await using var cmd = new SqlCommand("SELECT Id FROM dbo.Services WHERE Name = @Name;", connection);
        cmd.Parameters.Add(new SqlParameter("@Name", System.Data.SqlDbType.NVarChar, 100) { Value = name });
        object? scalar = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(scalar);
    }

    private async Task<decimal> GetRoomBasePriceAsync(int roomId)
    {
        await using var connection = new SqlConnection(_cs);
        await connection.OpenAsync();
        await using var cmd = new SqlCommand(@"SELECT rt.BasePrice FROM dbo.Rooms r JOIN dbo.RoomTypes rt ON rt.Id = r.RoomTypeId WHERE r.Id = @RoomId;", connection);
        cmd.Parameters.Add(new SqlParameter("@RoomId", System.Data.SqlDbType.Int) { Value = roomId });
        object? scalar = await cmd.ExecuteScalarAsync();
        return Convert.ToDecimal(scalar);
    }

    [Fact]
    public async Task IsRoomAvailable_OnEmptyDb_ReturnsTrue()
    {
        int roomId = await GetRoomIdByNumberAsync("101");
        bool available = await _bookings.IsRoomAvailableAsync(roomId, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 5));
        Assert.True(available);
    }

    [Fact]
    public async Task Availability_RespectsOverlapRules()
    {
        int userId = await CreateCustomerAsync();
        int roomId = await GetRoomIdByNumberAsync("101");

        var booking = new Booking
        {
            UserId = userId,
            RoomId = roomId,
            StatusId = 1,
            CheckIn = new DateOnly(2026, 1, 1),
            CheckOut = new DateOnly(2026, 1, 5),
            GuestCount = 1,
            CreatedAt = DateTime.UtcNow
        };
        await _bookings.CreateAsync(booking, Array.Empty<BookingServiceItem>());

        bool fullOverlap = await _bookings.IsRoomAvailableAsync(roomId, new DateOnly(2026, 1, 2), new DateOnly(2026, 1, 4));
        bool touching = await _bookings.IsRoomAvailableAsync(roomId, new DateOnly(2026, 1, 5), new DateOnly(2026, 1, 7));
        bool partialOverlap = await _bookings.IsRoomAvailableAsync(roomId, new DateOnly(2026, 1, 3), new DateOnly(2026, 1, 6));

        Assert.False(fullOverlap);
        Assert.True(touching);
        Assert.False(partialOverlap);
    }

    [Fact]
    public async Task Cancel_MakesDatesAvailableAgain()
    {
        int userId = await CreateCustomerAsync("cancel@test.local");
        int roomId = await GetRoomIdByNumberAsync("102");
        var booking = new Booking
        {
            UserId = userId,
            RoomId = roomId,
            StatusId = 1,
            CheckIn = new DateOnly(2027, 2, 1),
            CheckOut = new DateOnly(2027, 2, 5),
            GuestCount = 1,
            CreatedAt = DateTime.UtcNow
        };
        int bookingId = await _bookings.CreateAsync(booking, Array.Empty<BookingServiceItem>());

        bool before = await _bookings.IsRoomAvailableAsync(roomId, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5));
        await _bookings.CancelAsync(bookingId, userId);
        bool after = await _bookings.IsRoomAvailableAsync(roomId, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5));

        Assert.False(before);
        Assert.True(after);
    }

    [Fact]
    public async Task CreateAsync_OnOccupiedDates_ThrowsInvalidOperationException()
    {
        int userId = await CreateCustomerAsync("occ@test.local");
        int roomId = await GetRoomIdByNumberAsync("101");
        var booking = new Booking
        {
            UserId = userId,
            RoomId = roomId,
            StatusId = 1,
            CheckIn = new DateOnly(2026, 3, 1),
            CheckOut = new DateOnly(2026, 3, 5),
            GuestCount = 1,
            CreatedAt = DateTime.UtcNow
        };
        await _bookings.CreateAsync(booking, Array.Empty<BookingServiceItem>());

        var conflict = new Booking
        {
            UserId = userId,
            RoomId = roomId,
            StatusId = 1,
            CheckIn = new DateOnly(2026, 3, 2),
            CheckOut = new DateOnly(2026, 3, 4),
            GuestCount = 1,
            CreatedAt = DateTime.UtcNow
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => _bookings.CreateAsync(conflict, Array.Empty<BookingServiceItem>()));
    }

    [Fact]
    public async Task CreateAsync_CalculatesTotal_WithSeasonalMultiplierAndServices()
    {
        int userId = await CreateCustomerAsync("price@test.local");
        int roomId = await GetRoomIdByNumberAsync("101"); // Standard Double 3500.00
        decimal basePrice = await GetRoomBasePriceAsync(roomId);
        int breakfastId = await GetServiceIdByNameAsync("Breakfast"); // 500
        int parkingId = await GetServiceIdByNameAsync("Parking"); // 300

        // global seasonal multiplier 1.5 for the period
        await using (var connection = new SqlConnection(_cs))
        {
            await connection.OpenAsync();
            await using var cmd = new SqlCommand(@"
INSERT INTO dbo.SeasonalPrices (RoomTypeId, StartDate, EndDate, Multiplier)
VALUES (NULL, @Start, @End, @Multiplier);", connection);
            cmd.Parameters.Add(new SqlParameter("@Start", System.Data.SqlDbType.Date) { Value = new DateTime(2026, 6, 1) });
            cmd.Parameters.Add(new SqlParameter("@End", System.Data.SqlDbType.Date) { Value = new DateTime(2026, 6, 30) });
            cmd.Parameters.Add(new SqlParameter("@Multiplier", System.Data.SqlDbType.Decimal) { Precision = 5, Scale = 2, Value = 1.5m });
            await cmd.ExecuteNonQueryAsync();
        }

        var booking = new Booking
        {
            UserId = userId,
            RoomId = roomId,
            StatusId = 1,
            CheckIn = new DateOnly(2026, 6, 10),
            CheckOut = new DateOnly(2026, 6, 14), // 4 nights
            GuestCount = 2,
            CreatedAt = DateTime.UtcNow
        };
        var services = new List<BookingServiceItem>
        {
            new() { ServiceId = breakfastId, Quantity = 2 }, // 1000
            new() { ServiceId = parkingId, Quantity = 1 }    // 300
        };

        int bookingId = await _bookings.CreateAsync(booking, services);
        Booking? saved = await _bookings.GetByIdAsync(bookingId);

        decimal expected = (basePrice * 1.5m * 4) + (500m * 2) + (300m * 1);
        Assert.NotNull(saved);
        Assert.Equal(expected, saved!.TotalPrice);
    }

    [Fact]
    public async Task CancelAsync_WithWrongUser_ThrowsInvalidOperationException()
    {
        int ownerId = await CreateCustomerAsync("owner@test.local");
        int otherId = await CreateCustomerAsync("other@test.local");
        int roomId = await GetRoomIdByNumberAsync("201");

        var booking = new Booking
        {
            UserId = ownerId,
            RoomId = roomId,
            StatusId = 1,
            CheckIn = new DateOnly(2027, 5, 1),
            CheckOut = new DateOnly(2027, 5, 3),
            GuestCount = 1,
            CreatedAt = DateTime.UtcNow
        };
        int bookingId = await _bookings.CreateAsync(booking, Array.Empty<BookingServiceItem>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => _bookings.CancelAsync(bookingId, otherId));
    }

    [Fact]
    public async Task CancelAsync_PastCheckIn_ThrowsInvalidOperationException()
    {
        int userId = await CreateCustomerAsync("past@test.local");
        int roomId = await GetRoomIdByNumberAsync("201");

        // Insert a past booking directly to bypass availability/business rules for setup
        int bookingId;
        await using (var connection = new SqlConnection(_cs))
        {
            await connection.OpenAsync();
            await using var cmd = new SqlCommand(@"
INSERT INTO dbo.Bookings (UserId, RoomId, StatusId, CheckIn, CheckOut, GuestCount, TotalPrice, CreatedAt)
VALUES (@UserId, @RoomId, 1, @CheckIn, @CheckOut, 1, 100.00, SYSUTCDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);", connection);
            cmd.Parameters.Add(new SqlParameter("@UserId", System.Data.SqlDbType.Int) { Value = userId });
            cmd.Parameters.Add(new SqlParameter("@RoomId", System.Data.SqlDbType.Int) { Value = roomId });
            cmd.Parameters.Add(new SqlParameter("@CheckIn", System.Data.SqlDbType.Date) { Value = new DateTime(2020, 1, 1) });
            cmd.Parameters.Add(new SqlParameter("@CheckOut", System.Data.SqlDbType.Date) { Value = new DateTime(2020, 1, 2) });
            bookingId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => _bookings.CancelAsync(bookingId, userId));
    }
}
