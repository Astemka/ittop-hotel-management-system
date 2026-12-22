using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public interface IInventoryRepository
{
    Task<int> CreateAsync(InventoryItem item, CancellationToken cancellationToken = default);
    Task<InventoryItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryItem>> GetAllAsync(CancellationToken cancellationToken = default);
    Task UpdateAsync(InventoryItem item, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomInventoryItem>> GetRoomInventoryAsync(int roomId, CancellationToken cancellationToken = default);
    Task SetRoomInventoryAsync(int roomId, int itemId, int quantity, CancellationToken cancellationToken = default);
    Task RemoveRoomInventoryAsync(int roomId, int itemId, CancellationToken cancellationToken = default);
}
