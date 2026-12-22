using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public interface ISeasonalPriceRepository
{
    Task<int> CreateAsync(SeasonalPrice seasonalPrice, CancellationToken cancellationToken = default);
    Task<SeasonalPrice?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SeasonalPrice>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<decimal> GetEffectiveMultiplierAsync(int roomTypeId, DateOnly date, CancellationToken cancellationToken = default);
    Task UpdateAsync(SeasonalPrice seasonalPrice, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
