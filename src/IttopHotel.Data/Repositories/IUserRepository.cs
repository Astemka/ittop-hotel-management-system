using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public interface IUserRepository
{
    Task<int> CreateAsync(User user, string plainPassword, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> VerifyPasswordAsync(string email, string password, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetRolesAsync(int userId, CancellationToken cancellationToken = default);
    Task AddToRoleAsync(int userId, string roleName, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);
}
