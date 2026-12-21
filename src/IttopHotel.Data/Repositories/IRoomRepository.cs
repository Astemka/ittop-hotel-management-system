using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public interface IRoomRepository
{
    Task<int> CreateAsync(Room room, CancellationToken cancellationToken = default);
    Task<Room?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Room>> GetAllAsync(bool onlyActive = false, CancellationToken cancellationToken = default);
    Task UpdateAsync(Room room, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Service>> GetServicesAsync(int roomId, CancellationToken cancellationToken = default);
    Task AttachServiceAsync(int roomId, int serviceId, CancellationToken cancellationToken = default);
    Task DetachServiceAsync(int roomId, int serviceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomInventoryItem>> GetInventoryAsync(int roomId, CancellationToken cancellationToken = default);
}
