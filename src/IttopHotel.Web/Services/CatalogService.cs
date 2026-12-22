using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;
using IttopHotel.Web.ViewModels;

namespace IttopHotel.Web.Services;

public interface ICatalogService
{
    Task<RoomCatalogViewModel> GetCatalogAsync(bool onlyActive, string? type, CancellationToken cancellationToken = default);
    Task<RoomDetailsViewModel?> GetRoomDetailsAsync(int roomId, bool onlyActive, bool canBook, CancellationToken cancellationToken = default);
    Task<BookingCreateViewModel?> GetBookingFormAsync(int roomId, CancellationToken cancellationToken = default);
    Task<List<ServiceViewModel>> GetActiveServicesAsync(int roomId, CancellationToken cancellationToken = default);
}

public sealed class CatalogService : ICatalogService
{
    private readonly IRoomRepository _roomRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IPriceCalculator _priceCalculator;

    public CatalogService(
        IRoomRepository roomRepository,
        IRoomTypeRepository roomTypeRepository,
        IPriceCalculator priceCalculator)
    {
        _roomRepository = roomRepository ?? throw new ArgumentNullException(nameof(roomRepository));
        _roomTypeRepository = roomTypeRepository ?? throw new ArgumentNullException(nameof(roomTypeRepository));
        _priceCalculator = priceCalculator ?? throw new ArgumentNullException(nameof(priceCalculator));
    }

    public async Task<RoomCatalogViewModel> GetCatalogAsync(bool onlyActive, string? type, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Room> rooms = await _roomRepository.GetAllAsync(onlyActive, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<RoomType> roomTypes = await _roomTypeRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        Dictionary<int, RoomType> typeById = roomTypes.ToDictionary(t => t.Id);

        var items = new List<RoomListItemViewModel>();
        foreach (Room room in rooms)
        {
            typeById.TryGetValue(room.RoomTypeId, out RoomType? roomType);

            if (!string.IsNullOrWhiteSpace(type))
            {
                bool matches = roomType is not null
                    && (string.Equals(roomType.Name, type, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(roomType.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), type, StringComparison.Ordinal));
                if (!matches)
                {
                    continue;
                }
            }

            List<ServiceViewModel> services = await GetActiveServicesAsync(room.Id, cancellationToken).ConfigureAwait(false);
            items.Add(new RoomListItemViewModel
            {
                Id = room.Id,
                Number = room.Number,
                RoomTypeId = room.RoomTypeId,
                RoomTypeName = roomType?.Name ?? "Без типа",
                Description = room.Description,
                ImageUrl = room.ImageUrl,
                Floor = room.Floor,
                Capacity = roomType?.BaseCapacity ?? 0,
                BasePrice = roomType?.BasePrice ?? 0m,
                IsActive = room.IsActive,
                Services = services
            });
        }

        return new RoomCatalogViewModel
        {
            Rooms = items,
            RoomTypes = roomTypes,
            SelectedType = type
        };
    }

    public async Task<RoomDetailsViewModel?> GetRoomDetailsAsync(int roomId, bool onlyActive, bool canBook, CancellationToken cancellationToken = default)
    {
        Room? room = await _roomRepository.GetByIdAsync(roomId, cancellationToken).ConfigureAwait(false);
        if (room is null || (onlyActive && !room.IsActive))
        {
            return null;
        }

        RoomType? roomType = await _roomTypeRepository.GetByIdAsync(room.RoomTypeId, cancellationToken).ConfigureAwait(false);
        List<ServiceViewModel> services = await GetActiveServicesAsync(room.Id, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<RoomInventoryItem> inventory = await _roomRepository.GetInventoryAsync(room.Id, cancellationToken).ConfigureAwait(false);
        var inventoryViewModels = inventory
            .Select(item => new InventoryItemViewModel
            {
                InventoryItemId = item.InventoryItemId,
                Name = item.Name,
                Description = item.Description,
                Unit = item.Unit,
                Quantity = item.Quantity
            })
            .ToList();

        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        DateOnly checkIn = today.AddDays(1);
        DateOnly checkOut = today.AddDays(2);
        decimal estimated = await _priceCalculator
            .CalculateAsync(room.Id, checkIn, checkOut, Array.Empty<int>(), cancellationToken)
            .ConfigureAwait(false);

        return new RoomDetailsViewModel
        {
            Id = room.Id,
            Number = room.Number,
            RoomTypeId = room.RoomTypeId,
            RoomTypeName = roomType?.Name ?? "Без типа",
            TypeDescription = roomType?.Description,
            Description = room.Description,
            ImageUrl = room.ImageUrl,
            Floor = room.Floor,
            Capacity = roomType?.BaseCapacity ?? 0,
            BasePrice = roomType?.BasePrice ?? 0m,
            Services = services,
            Inventory = inventoryViewModels,
            CanBook = canBook,
            IsAuthenticated = canBook,
            BookingForm = new BookingFormViewModel
            {
                RoomId = room.Id,
                CheckIn = checkIn,
                CheckOut = checkOut,
                GuestCount = 1,
                EstimatedTotal = estimated,
                Services = services
            }
        };
    }

    public async Task<BookingCreateViewModel?> GetBookingFormAsync(int roomId, CancellationToken cancellationToken = default)
    {
        Room? room = await _roomRepository.GetByIdAsync(roomId, cancellationToken).ConfigureAwait(false);
        if (room is null || !room.IsActive)
        {
            return null;
        }

        RoomType? roomType = await _roomTypeRepository.GetByIdAsync(room.RoomTypeId, cancellationToken).ConfigureAwait(false);
        List<ServiceViewModel> services = await GetActiveServicesAsync(room.Id, cancellationToken).ConfigureAwait(false);

        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        DateOnly checkIn = today.AddDays(1);
        DateOnly checkOut = today.AddDays(2);
        decimal estimated = await _priceCalculator
            .CalculateAsync(room.Id, checkIn, checkOut, Array.Empty<int>(), cancellationToken)
            .ConfigureAwait(false);

        return new BookingCreateViewModel
        {
            RoomId = room.Id,
            RoomNumber = room.Number,
            RoomTypeName = roomType?.Name ?? "Без типа",
            Capacity = roomType?.BaseCapacity ?? 0,
            BasePrice = roomType?.BasePrice ?? 0m,
            CheckIn = checkIn,
            CheckOut = checkOut,
            GuestCount = 1,
            EstimatedTotal = estimated,
            Services = services
        };
    }

    public async Task<List<ServiceViewModel>> GetActiveServicesAsync(int roomId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Service> services = await _roomRepository.GetServicesAsync(roomId, cancellationToken).ConfigureAwait(false);
        return services
            .Where(service => service.IsActive)
            .Select(service => new ServiceViewModel
            {
                Id = service.Id,
                Name = service.Name,
                Description = service.Description,
                Price = service.Price,
                IsActive = service.IsActive
            })
            .ToList();
    }
}
