using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public interface IBookingRepository
{
    Task<int> CreateAsync(Booking booking, IReadOnlyCollection<BookingServiceItem> services, CancellationToken cancellationToken = default);
    Task<bool> IsRoomAvailableAsync(int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken cancellationToken = default);
    Task<Booking?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Booking>> GetByUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken cancellationToken = default);
    Task CancelAsync(int bookingId, int userId, CancellationToken cancellationToken = default);
    Task UpdateStatusAsync(int bookingId, int statusId, CancellationToken cancellationToken = default);
}
