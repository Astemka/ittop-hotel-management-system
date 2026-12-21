using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public interface IServiceRepository
{
    Task<int> CreateAsync(Service service, CancellationToken cancellationToken = default);
    Task<Service?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Service>> GetAllAsync(CancellationToken cancellationToken = default);
    Task UpdateAsync(Service service, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
