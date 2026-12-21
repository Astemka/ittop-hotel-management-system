using Microsoft.Data.SqlClient;

namespace IttopHotel.Data.Tests;

public class SchemaTests : IAsyncLifetime
{
    private string _cs = string.Empty;

    public async Task InitializeAsync()
    {
        _cs = TestDb.GetConnectionString();
        await TestDb.ResetAsync(_cs);
        var factory = new DbConnectionFactory(_cs);
        var initializer = new DatabaseInitializer(factory);
        await initializer.InitializeAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Initialize_CreatesAllRequiredTables()
    {
        string[] required =
        [
            "Users",
            "Roles",
            "UserRoles",
            "RoomTypes",
            "Rooms",
            "BookingStatuses",
            "Bookings",
            "Services",
            "RoomServices",
            "BookingServices",
            "SeasonalPrices",
            "InventoryItems",
            "RoomInventories",
            "Messages"
        ];

        await using var connection = new SqlConnection(_cs);
        await connection.OpenAsync();

        foreach (string table in required)
        {
            await using var cmd = new SqlCommand("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = @Name;", connection);
            cmd.Parameters.Add(new SqlParameter("@Name", System.Data.SqlDbType.NVarChar, 128) { Value = table });
            int count = (int)(await cmd.ExecuteScalarAsync())!;
            Assert.Equal(1, count);
        }

        await using var countCmd = new SqlCommand("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_TYPE = 'BASE TABLE';", connection);
        int total = (int)(await countCmd.ExecuteScalarAsync())!;
        Assert.Equal(required.Length, total);
    }

    [Fact]
    public async Task BookingStatuses_Has4Rows()
    {
        await using var connection = new SqlConnection(_cs);
        await connection.OpenAsync();
        await using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.BookingStatuses;", connection);
        int count = (int)(await cmd.ExecuteScalarAsync())!;
        Assert.Equal(4, count);
    }

    [Fact]
    public async Task ForeignKey_Bookings_RejectsMissingRoom()
    {
        await using var connection = new SqlConnection(_cs);
        await connection.OpenAsync();

        await using var getUser = new SqlCommand("SELECT TOP 1 Id FROM dbo.Users ORDER BY Id;", connection);
        object? userIdObj = await getUser.ExecuteScalarAsync();
        int userId = Convert.ToInt32(userIdObj);

        await using var cmd = new SqlCommand(@"
INSERT INTO dbo.Bookings (UserId, RoomId, StatusId, CheckIn, CheckOut, GuestCount, TotalPrice, CreatedAt)
VALUES (@UserId, 999999, 1, '2026-01-01', '2026-01-02', 1, 100.00, SYSUTCDATETIME());", connection);
        cmd.Parameters.Add(new SqlParameter("@UserId", System.Data.SqlDbType.Int) { Value = userId });

        await Assert.ThrowsAsync<SqlException>(async () => await cmd.ExecuteNonQueryAsync());
    }

    [Fact]
    public async Task Users_Email_IsUnique()
    {
        await using var connection = new SqlConnection(_cs);
        await connection.OpenAsync();

        const string sql = @"
INSERT INTO dbo.Users (Email, PasswordHash, PasswordSalt, FullName, IsActive, CreatedAt)
VALUES (@Email, @Hash, @Salt, N'Test', 1, SYSUTCDATETIME());";

        async Task InsertAsync()
        {
            await using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.Add(new SqlParameter("@Email", System.Data.SqlDbType.NVarChar, 256) { Value = "dup@example.com" });
            cmd.Parameters.Add(new SqlParameter("@Hash", System.Data.SqlDbType.VarBinary, 64) { Value = new byte[64] });
            cmd.Parameters.Add(new SqlParameter("@Salt", System.Data.SqlDbType.VarBinary, 16) { Value = new byte[16] });
            await cmd.ExecuteNonQueryAsync();
        }

        await InsertAsync();
        await Assert.ThrowsAsync<SqlException>(InsertAsync);
    }
}
