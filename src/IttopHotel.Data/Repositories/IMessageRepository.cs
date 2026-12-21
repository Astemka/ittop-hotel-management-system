using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public interface IMessageRepository
{
    Task<int> CreateAsync(Message message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Message>> GetAllAsync(bool onlyUnread = false, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(int messageId, CancellationToken cancellationToken = default);
}
