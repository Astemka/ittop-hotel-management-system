using IttopHotel.Data.Models;

namespace IttopHotel.Web.Services;

public interface IBookingService
{
    Task<BookingResult> CreateAsync(int userId, int roomId, DateOnly checkIn, DateOnly checkOut, int guestCount, IReadOnlyCollection<int> serviceIds, CancellationToken cancellationToken = default);
    Task<BookingResult> CancelAsync(int bookingId, int userId, CancellationToken cancellationToken = default);
    Task<BookingResult> ChangeStatusAsync(int bookingId, int statusId, CancellationToken cancellationToken = default);
    Task<Booking?> GetByIdAsync(int bookingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Booking>> GetMyAsync(int userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken cancellationToken = default);
}
