using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;
using IttopHotel.Web.Services;
using IttopHotel.Web.ViewModels;

namespace IttopHotel.Web.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/AdminBookings")]
public sealed class AdminBookingsController : Controller
{
    private static readonly string[] StatusNames = { "Confirmed", "Cancelled", "CheckedIn", "CheckedOut" };

    private readonly IBookingService _bookingService;
    private readonly IUserRepository _userRepository;
    private readonly IRoomRepository _roomRepository;

    public AdminBookingsController(
        IBookingService bookingService,
        IUserRepository userRepository,
        IRoomRepository roomRepository)
    {
        _bookingService = bookingService ?? throw new ArgumentNullException(nameof(bookingService));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _roomRepository = roomRepository ?? throw new ArgumentNullException(nameof(roomRepository));
    }

    [HttpGet]
    [Route("")]
    public async Task<IActionResult> Index(string? status, DateOnly? date, CancellationToken cancellationToken)
    {
        IReadOnlyList<Booking> bookings = await _bookingService.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<User> users = await _userRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<Room> rooms = await _roomRepository.GetAllAsync(onlyActive: false, cancellationToken).ConfigureAwait(false);
        Dictionary<int, User> userById = users.ToDictionary(user => user.Id);
        Dictionary<int, Room> roomById = rooms.ToDictionary(room => room.Id);

        IEnumerable<Booking> filtered = bookings;
        if (!string.IsNullOrWhiteSpace(status))
        {
            string statusFilter = status.Trim();
            filtered = filtered.Where(booking => string.Equals(StatusName(booking.StatusId), statusFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (date.HasValue)
        {
            DateOnly target = date.Value;
            filtered = filtered.Where(booking => booking.CheckIn <= target && booking.CheckOut > target);
        }

        var model = filtered.Select(booking =>
        {
            userById.TryGetValue(booking.UserId, out User? user);
            roomById.TryGetValue(booking.RoomId, out Room? room);
            return new AdminBookingViewModel
            {
                Id = booking.Id,
                UserId = booking.UserId,
                UserEmail = user?.Email ?? "—",
                RoomId = booking.RoomId,
                RoomNumber = room?.Number ?? "—",
                CheckIn = booking.CheckIn,
                CheckOut = booking.CheckOut,
                GuestCount = booking.GuestCount,
                TotalPrice = booking.TotalPrice,
                StatusId = booking.StatusId,
                StatusName = StatusName(booking.StatusId),
                CreatedAt = booking.CreatedAt,
                UpdatedAt = booking.UpdatedAt
            };
        }).ToList();

        ViewData["StatusFilter"] = status;
        ViewData["DateFilter"] = date?.ToString("yyyy-MM-dd");
        ViewData["Statuses"] = StatusNames;
        return View(model);
    }

    [HttpPost]
    [Route("ChangeStatus/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, int statusId, CancellationToken cancellationToken)
    {
        Booking? booking = await _bookingService.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (booking is null)
        {
            return NotFound();
        }

        BookingResult result = await _bookingService.ChangeStatusAsync(id, statusId, cancellationToken).ConfigureAwait(false);
        if (!result.Success)
        {
            TempData["Error"] = result.Error ?? "Не удалось изменить статус бронирования.";
        }
        else
        {
            TempData["Success"] = "Статус бронирования обновлён.";
        }

        return RedirectToAction(nameof(Index));
    }

    private static string StatusName(int statusId)
    {
        return statusId switch
        {
            1 => "Confirmed",
            2 => "Cancelled",
            3 => "CheckedIn",
            4 => "CheckedOut",
            _ => "Unknown"
        };
    }
}
