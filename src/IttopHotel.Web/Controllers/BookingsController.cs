using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;
using IttopHotel.Web.Services;
using IttopHotel.Web.ViewModels;

namespace IttopHotel.Web.Controllers;

[Authorize(Roles = "Customer")]
public sealed class BookingsController : Controller
{
    private readonly IBookingService _bookingService;
    private readonly ICatalogService _catalogService;
    private readonly IPriceCalculator _priceCalculator;
    private readonly ICurrentUser _currentUser;
    private readonly IRoomRepository _roomRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;

    public BookingsController(
        IBookingService bookingService,
        ICatalogService catalogService,
        IPriceCalculator priceCalculator,
        ICurrentUser currentUser,
        IRoomRepository roomRepository,
        IRoomTypeRepository roomTypeRepository)
    {
        _bookingService = bookingService ?? throw new ArgumentNullException(nameof(bookingService));
        _catalogService = catalogService ?? throw new ArgumentNullException(nameof(catalogService));
        _priceCalculator = priceCalculator ?? throw new ArgumentNullException(nameof(priceCalculator));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _roomRepository = roomRepository ?? throw new ArgumentNullException(nameof(roomRepository));
        _roomTypeRepository = roomTypeRepository ?? throw new ArgumentNullException(nameof(roomTypeRepository));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int roomId, CancellationToken cancellationToken)
    {
        var model = await _catalogService.GetBookingFormAsync(roomId, cancellationToken).ConfigureAwait(false);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingCreateViewModel model, CancellationToken cancellationToken)
    {
        int? userId = _currentUser.UserId;
        if (userId is null)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            bool loaded = await ReloadFormAsync(model, cancellationToken).ConfigureAwait(false);
            if (!loaded)
            {
                return NotFound();
            }

            return View(model);
        }

        IReadOnlyCollection<int> serviceIds = model.SelectedServiceIds ?? new List<int>();
        BookingResult result = await _bookingService
            .CreateAsync(userId.Value, model.RoomId, model.CheckIn, model.CheckOut, model.GuestCount, serviceIds, cancellationToken)
            .ConfigureAwait(false);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Не удалось создать бронирование.");
            bool loaded = await ReloadFormAsync(model, cancellationToken).ConfigureAwait(false);
            if (!loaded)
            {
                return NotFound();
            }

            return View(model);
        }

        TempData["Success"] = "Бронирование успешно создано.";
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpGet]
    public async Task<IActionResult> MyBookings(CancellationToken cancellationToken)
    {
        int? userId = _currentUser.UserId;
        if (userId is null)
        {
            return Forbid();
        }

        IReadOnlyList<Booking> bookings = await _bookingService.GetMyAsync(userId.Value, cancellationToken).ConfigureAwait(false);
        var rooms = (await _roomRepository.GetAllAsync(onlyActive: false, cancellationToken).ConfigureAwait(false))
            .ToDictionary(room => room.Id);
        var roomTypes = (await _roomTypeRepository.GetAllAsync(cancellationToken).ConfigureAwait(false))
            .ToDictionary(type => type.Id);

        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        var model = new List<MyBookingViewModel>();
        foreach (Booking booking in bookings)
        {
            rooms.TryGetValue(booking.RoomId, out Room? room);
            RoomType? roomType = null;
            if (room is not null)
            {
                roomTypes.TryGetValue(room.RoomTypeId, out roomType);
            }

            model.Add(new MyBookingViewModel
            {
                Id = booking.Id,
                RoomId = booking.RoomId,
                RoomNumber = room?.Number ?? "—",
                RoomTypeName = roomType?.Name ?? "—",
                CheckIn = booking.CheckIn,
                CheckOut = booking.CheckOut,
                GuestCount = booking.GuestCount,
                TotalPrice = booking.TotalPrice,
                StatusId = booking.StatusId,
                StatusName = StatusName(booking.StatusId),
                CreatedAt = booking.CreatedAt,
                CanCancel = booking.StatusId == 1 && booking.CheckIn > today
            });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        int? userId = _currentUser.UserId;
        if (userId is null)
        {
            return Forbid();
        }

        Booking? booking = await _bookingService.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (booking is null)
        {
            return NotFound();
        }

        if (booking.UserId != userId.Value)
        {
            return Forbid();
        }

        BookingResult result = await _bookingService.CancelAsync(id, userId.Value, cancellationToken).ConfigureAwait(false);
        if (!result.Success)
        {
            TempData["Error"] = result.Error ?? "Не удалось отменить бронирование.";
        }
        else
        {
            TempData["Success"] = "Бронирование отменено.";
        }

        return RedirectToAction(nameof(MyBookings));
    }

    [HttpGet]
    public async Task<IActionResult> Estimate(int roomId, DateOnly? checkIn, DateOnly? checkOut, string? serviceIds, CancellationToken cancellationToken)
    {
        if (checkIn is null || checkOut is null)
        {
            return Json(new { total = 0m });
        }

        var ids = new List<int>();
        if (!string.IsNullOrWhiteSpace(serviceIds))
        {
            foreach (string part in serviceIds.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(part, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int parsed))
                {
                    ids.Add(parsed);
                }
            }
        }

        decimal total = await _priceCalculator
            .CalculateAsync(roomId, checkIn.Value, checkOut.Value, ids, cancellationToken)
            .ConfigureAwait(false);
        return Json(new { total });
    }

    private async Task<bool> ReloadFormAsync(BookingCreateViewModel model, CancellationToken cancellationToken)
    {
        BookingCreateViewModel? fresh = await _catalogService.GetBookingFormAsync(model.RoomId, cancellationToken).ConfigureAwait(false);
        if (fresh is null)
        {
            return false;
        }

        model.RoomNumber = fresh.RoomNumber;
        model.RoomTypeName = fresh.RoomTypeName;
        model.Capacity = fresh.Capacity;
        model.BasePrice = fresh.BasePrice;
        model.Services = fresh.Services;
        model.SelectedServiceIds ??= new List<int>();
        model.EstimatedTotal = await _priceCalculator
            .CalculateAsync(model.RoomId, model.CheckIn, model.CheckOut, model.SelectedServiceIds, cancellationToken)
            .ConfigureAwait(false);
        return true;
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
