using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;

namespace IttopHotel.Data.Tests;

public class SeasonalPriceRepositoryTests : IAsyncLifetime
{
    private string _cs = string.Empty;
    private DbConnectionFactory _factory = null!;
    private SeasonalPriceRepository _repo = null!;

    public async Task InitializeAsync()
    {
        _cs = TestDb.GetConnectionString();
        await TestDb.ResetAsync(_cs);
        _factory = new DbConnectionFactory(_cs);
        var initializer = new DatabaseInitializer(_factory);
        await initializer.InitializeAsync();
        _repo = new SeasonalPriceRepository(_factory);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<int> GetRoomTypeIdAsync(string name)
    {
        await using var connection = new Microsoft.Data.SqlClient.SqlConnection(_cs);
        await connection.OpenAsync();
        await using var cmd = new Microsoft.Data.SqlClient.SqlCommand("SELECT Id FROM dbo.RoomTypes WHERE Name = @Name;", connection);
        cmd.Parameters.Add(new Microsoft.Data.SqlClient.SqlParameter("@Name", System.Data.SqlDbType.NVarChar, 100) { Value = name });
        object? scalar = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(scalar);
    }

    [Fact]
    public async Task GlobalSeason_AppliesToAllTypes()
    {
        int standardId = await GetRoomTypeIdAsync("Standard Double");
        int suiteId = await GetRoomTypeIdAsync("Suite");

        await _repo.CreateAsync(new SeasonalPrice
        {
            RoomTypeId = null,
            StartDate = new DateOnly(2026, 7, 1),
            EndDate = new DateOnly(2026, 7, 31),
            Multiplier = 1.20m
        });

        decimal standard = await _repo.GetEffectiveMultiplierAsync(standardId, new DateOnly(2026, 7, 10));
        decimal suite = await _repo.GetEffectiveMultiplierAsync(suiteId, new DateOnly(2026, 7, 10));

        Assert.Equal(1.20m, standard);
        Assert.Equal(1.20m, suite);
    }

    [Fact]
    public async Task SpecificSeason_TakesPriorityOverGlobal()
    {
        int standardId = await GetRoomTypeIdAsync("Standard Double");
        int suiteId = await GetRoomTypeIdAsync("Suite");

        await _repo.CreateAsync(new SeasonalPrice
        {
            RoomTypeId = null,
            StartDate = new DateOnly(2026, 8, 1),
            EndDate = new DateOnly(2026, 8, 31),
            Multiplier = 1.10m
        });
        await _repo.CreateAsync(new SeasonalPrice
        {
            RoomTypeId = standardId,
            StartDate = new DateOnly(2026, 8, 1),
            EndDate = new DateOnly(2026, 8, 31),
            Multiplier = 1.50m
        });

        decimal standard = await _repo.GetEffectiveMultiplierAsync(standardId, new DateOnly(2026, 8, 15));
        decimal suite = await _repo.GetEffectiveMultiplierAsync(suiteId, new DateOnly(2026, 8, 15));

        Assert.Equal(1.50m, standard);
        Assert.Equal(1.10m, suite);
    }

    [Fact]
    public async Task NoSeason_ReturnsOne()
    {
        int standardId = await GetRoomTypeIdAsync("Standard Double");

        decimal multiplier = await _repo.GetEffectiveMultiplierAsync(standardId, new DateOnly(2026, 9, 15));

        Assert.Equal(1.00m, multiplier);
    }
}
