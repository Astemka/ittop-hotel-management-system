using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;

namespace IttopHotel.Web.Services;

public sealed class BookingService : IBookingService
{
    private static readonly int[] ValidStatuses = { 1, 2, 3, 4 };

    private readonly IBookingRepository _bookingRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly IServiceRepository _serviceRepository;

    public BookingService(
        IBookingRepository bookingRepository,
        IRoomRepository roomRepository,
        IServiceRepository serviceRepository)
    {
        _bookingRepository = bookingRepository ?? throw new ArgumentNullException(nameof(bookingRepository));
        _roomRepository = roomRepository ?? throw new ArgumentNullException(nameof(roomRepository));
        _serviceRepository = serviceRepository ?? throw new ArgumentNullException(nameof(serviceRepository));
    }

    public async Task<BookingResult> CreateAsync(int userId, int roomId, DateOnly checkIn, DateOnly checkOut, int guestCount, IReadOnlyCollection<int> serviceIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceIds);

        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (checkOut <= checkIn)
        {
            return BookingResult.Fail("Дата выезда должна быть позже даты заезда.");
        }

        if (checkIn < today)
        {
            return BookingResult.Fail("Дата заезда не может быть в прошлом.");
        }

        if (guestCount < 1)
        {
            return BookingResult.Fail("Количество гостей должно быть не меньше 1.");
        }

        Room? room = await _roomRepository.GetByIdAsync(roomId, cancellationToken).ConfigureAwait(false);
        if (room is null || !room.IsActive)
        {
            return BookingResult.Fail("Номер не найден или недоступен для бронирования.");
        }

        var distinctServiceIds = new List<int>();
        foreach (int serviceId in serviceIds)
        {
            if (!distinctServiceIds.Contains(serviceId))
            {
                distinctServiceIds.Add(serviceId);
            }
        }

        var serviceItems = new List<BookingServiceItem>(distinctServiceIds.Count);
        foreach (int serviceId in distinctServiceIds)
        {
            Service? service = await _serviceRepository.GetByIdAsync(serviceId, cancellationToken).ConfigureAwait(false);
            if (service is null || !service.IsActive)
            {
                return BookingResult.Fail("Выбранная услуга недоступна.");
            }

            serviceItems.Add(new BookingServiceItem { ServiceId = serviceId, Quantity = 1 });
        }

        bool available = await _bookingRepository.IsRoomAvailableAsync(roomId, checkIn, checkOut, cancellationToken).ConfigureAwait(false);
        if (!available)
        {
            return BookingResult.Fail("Номер занят на выбранные даты. Выберите другой период.");
        }

        var booking = new Booking
        {
            UserId = userId,
            RoomId = roomId,
            StatusId = 1,
            CheckIn = checkIn,
            CheckOut = checkOut,
            GuestCount = guestCount,
            TotalPrice = 0m,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            int bookingId = await _bookingRepository.CreateAsync(booking, serviceItems, cancellationToken).ConfigureAwait(false);
            return BookingResult.Ok(bookingId);
        }
        catch (InvalidOperationException ex)
        {
            return BookingResult.Fail(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BookingResult.Fail(ex.Message);
        }
    }

    public async Task<BookingResult> CancelAsync(int bookingId, int userId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _bookingRepository.CancelAsync(bookingId, userId, cancellationToken).ConfigureAwait(false);
            return BookingResult.Ok(bookingId);
        }
        catch (InvalidOperationException ex)
        {
            return BookingResult.Fail(ex.Message);
        }
    }

    public async Task<BookingResult> ChangeStatusAsync(int bookingId, int statusId, CancellationToken cancellationToken = default)
    {
        if (!ValidStatuses.Contains(statusId))
        {
            return BookingResult.Fail("Недопустимый статус бронирования.");
        }

        Booking? booking = await _bookingRepository.GetByIdAsync(bookingId, cancellationToken).ConfigureAwait(false);
        if (booking is null)
        {
            return BookingResult.Fail("Бронирование не найдено.");
        }

        try
        {
            await _bookingRepository.UpdateStatusAsync(bookingId, statusId, cancellationToken).ConfigureAwait(false);
            return BookingResult.Ok(bookingId);
        }
        catch (InvalidOperationException ex)
        {
            return BookingResult.Fail(ex.Message);
        }
    }

    public Task<Booking?> GetByIdAsync(int bookingId, CancellationToken cancellationToken = default)
    {
        return _bookingRepository.GetByIdAsync(bookingId, cancellationToken);
    }

    public Task<IReadOnlyList<Booking>> GetMyAsync(int userId, CancellationToken cancellationToken = default)
    {
        return _bookingRepository.GetByUserAsync(userId, cancellationToken);
    }

    public Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return _bookingRepository.GetAllAsync(cancellationToken);
    }
}
