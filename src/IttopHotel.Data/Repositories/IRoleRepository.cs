using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public interface IRoleRepository
{
    Task EnsureRoleAsync(string name, CancellationToken cancellationToken = default);
    Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default);
}
