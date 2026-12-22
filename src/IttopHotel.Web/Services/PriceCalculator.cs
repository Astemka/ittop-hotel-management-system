using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;

namespace IttopHotel.Web.Services;

public interface IPriceCalculator
{
    Task<decimal> CalculateAsync(int roomId, DateOnly checkIn, DateOnly checkOut, IReadOnlyCollection<int> serviceIds, CancellationToken cancellationToken = default);
}

public sealed class PriceCalculator : IPriceCalculator
{
    private readonly IRoomRepository _roomRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly ISeasonalPriceRepository _seasonalPriceRepository;
    private readonly IServiceRepository _serviceRepository;

    public PriceCalculator(
        IRoomRepository roomRepository,
        IRoomTypeRepository roomTypeRepository,
        ISeasonalPriceRepository seasonalPriceRepository,
        IServiceRepository serviceRepository)
    {
        _roomRepository = roomRepository ?? throw new ArgumentNullException(nameof(roomRepository));
        _roomTypeRepository = roomTypeRepository ?? throw new ArgumentNullException(nameof(roomTypeRepository));
        _seasonalPriceRepository = seasonalPriceRepository ?? throw new ArgumentNullException(nameof(seasonalPriceRepository));
        _serviceRepository = serviceRepository ?? throw new ArgumentNullException(nameof(serviceRepository));
    }

    public async Task<decimal> CalculateAsync(int roomId, DateOnly checkIn, DateOnly checkOut, IReadOnlyCollection<int> serviceIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceIds);

        if (checkOut <= checkIn)
        {
            return 0m;
        }

        Room? room = await _roomRepository.GetByIdAsync(roomId, cancellationToken).ConfigureAwait(false);
        if (room is null)
        {
            return 0m;
        }

        RoomType? roomType = await _roomTypeRepository.GetByIdAsync(room.RoomTypeId, cancellationToken).ConfigureAwait(false);
        if (roomType is null)
        {
            return 0m;
        }

        decimal total = 0m;
        for (DateOnly date = checkIn; date < checkOut; date = date.AddDays(1))
        {
            decimal multiplier = await _seasonalPriceRepository
                .GetEffectiveMultiplierAsync(room.RoomTypeId, date, cancellationToken)
                .ConfigureAwait(false);
            total += roomType.BasePrice * multiplier;
        }

        var processed = new HashSet<int>();
        foreach (int serviceId in serviceIds)
        {
            if (!processed.Add(serviceId))
            {
                continue;
            }

            Service? service = await _serviceRepository.GetByIdAsync(serviceId, cancellationToken).ConfigureAwait(false);
            if (service is not null && service.IsActive)
            {
                total += service.Price;
            }
        }

        return total;
    }
}
