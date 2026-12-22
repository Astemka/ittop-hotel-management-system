using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public interface IRoomTypeRepository
{
    Task<RoomType?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomType>> GetAllAsync(CancellationToken cancellationToken = default);
}
