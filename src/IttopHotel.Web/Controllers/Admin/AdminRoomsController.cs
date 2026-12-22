using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;
using IttopHotel.Web.ViewModels;

namespace IttopHotel.Web.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/AdminRooms")]
public sealed class AdminRoomsController : Controller
{
    private readonly IRoomRepository _roomRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IInventoryRepository _inventoryRepository;

    public AdminRoomsController(
        IRoomRepository roomRepository,
        IRoomTypeRepository roomTypeRepository,
        IServiceRepository serviceRepository,
        IInventoryRepository inventoryRepository)
    {
        _roomRepository = roomRepository ?? throw new ArgumentNullException(nameof(roomRepository));
        _roomTypeRepository = roomTypeRepository ?? throw new ArgumentNullException(nameof(roomTypeRepository));
        _serviceRepository = serviceRepository ?? throw new ArgumentNullException(nameof(serviceRepository));
        _inventoryRepository = inventoryRepository ?? throw new ArgumentNullException(nameof(inventoryRepository));
    }

    [HttpGet]
    [Route("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        IReadOnlyList<Room> rooms = await _roomRepository.GetAllAsync(onlyActive: false, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<RoomType> types = await _roomTypeRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        Dictionary<int, RoomType> typeById = types.ToDictionary(t => t.Id);

        var model = rooms.Select(room =>
        {
            typeById.TryGetValue(room.RoomTypeId, out RoomType? type);
            return new RoomEditViewModel
            {
                Id = room.Id,
                Number = room.Number,
                RoomTypeId = room.RoomTypeId,
                Floor = room.Floor,
                Description = room.Description,
                ImageUrl = room.ImageUrl,
                IsActive = room.IsActive,
                RoomTypeIdForDisplay = type is not null ? type.Id : 0,
                RoomTypeNameForDisplay = type?.Name ?? "—"
            };
        }).ToList();

        return View(model);
    }

    [HttpGet]
    [Route("Details/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        Room? room = await _roomRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (room is null)
        {
            return NotFound();
        }

        var model = await BuildRoomViewModelAsync(room, cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    [HttpGet]
    [Route("Create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new RoomEditViewModel { IsActive = true };
        await PopulateLookupsAsync(model, useExisting: false, cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    [HttpPost]
    [Route("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoomEditViewModel model, CancellationToken cancellationToken)
    {
        model.SelectedServiceIds ??= new List<int>();
        model.Inventory ??= new List<RoomInventoryEntryViewModel>();
        await ValidateRoomAsync(model, cancellationToken).ConfigureAwait(false);

        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model, useExisting: true, cancellationToken).ConfigureAwait(false);
            return View(model);
        }

        var room = new Room
        {
            Number = model.Number.Trim(),
            RoomTypeId = model.RoomTypeId,
            Floor = model.Floor,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim(),
            IsActive = model.IsActive
        };

        int roomId = await _roomRepository.CreateAsync(room, cancellationToken).ConfigureAwait(false);
        await SyncServicesAsync(roomId, model.SelectedServiceIds, cancellationToken).ConfigureAwait(false);
        await SyncInventoryAsync(roomId, model.Inventory, cancellationToken).ConfigureAwait(false);

        TempData["Success"] = "Номер создан.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Route("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        Room? room = await _roomRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (room is null)
        {
            return NotFound();
        }

        var model = await BuildRoomViewModelAsync(room, cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    [HttpPost]
    [Route("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RoomEditViewModel model, CancellationToken cancellationToken)
    {
        Room? existing = await _roomRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            return NotFound();
        }

        model.Id = id;
        model.SelectedServiceIds ??= new List<int>();
        model.Inventory ??= new List<RoomInventoryEntryViewModel>();
        await ValidateRoomAsync(model, cancellationToken).ConfigureAwait(false);

        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model, useExisting: true, cancellationToken).ConfigureAwait(false);
            return View(model);
        }

        existing.Number = model.Number.Trim();
        existing.RoomTypeId = model.RoomTypeId;
        existing.Floor = model.Floor;
        existing.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        existing.ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim();
        existing.IsActive = model.IsActive;

        try
        {
            await _roomRepository.UpdateAsync(existing, cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException)
        {
            ModelState.AddModelError(string.Empty, "Не удалось сохранить номер: проверьте уникальность номера.");
            await PopulateLookupsAsync(model, useExisting: true, cancellationToken).ConfigureAwait(false);
            return View(model);
        }

        await SyncServicesAsync(id, model.SelectedServiceIds, cancellationToken).ConfigureAwait(false);
        await SyncInventoryAsync(id, model.Inventory, cancellationToken).ConfigureAwait(false);

        TempData["Success"] = "Номер обновлён.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Route("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        Room? room = await _roomRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (room is null)
        {
            return NotFound();
        }

        var model = await BuildRoomViewModelAsync(room, cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    [HttpPost]
    [Route("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [ActionName("DeleteConfirmed")]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        Room? room = await _roomRepository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (room is null)
        {
            return NotFound();
        }

        try
        {
            await _roomRepository.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
            TempData["Success"] = "Номер удалён.";
        }
        catch (SqlException)
        {
            TempData["Error"] = "Не удалось удалить номер: возможно, с ним связаны бронирования.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<RoomEditViewModel> BuildRoomViewModelAsync(Room room, CancellationToken cancellationToken)
    {
        IReadOnlyList<Service> attachedServices = await _roomRepository.GetServicesAsync(room.Id, cancellationToken).ConfigureAwait(false);
        var selectedServiceIds = attachedServices.Select(service => service.Id).ToList();

        var model = new RoomEditViewModel
        {
            Id = room.Id,
            Number = room.Number,
            RoomTypeId = room.RoomTypeId,
            Floor = room.Floor,
            Description = room.Description,
            ImageUrl = room.ImageUrl,
            IsActive = room.IsActive,
            SelectedServiceIds = selectedServiceIds
        };
        await PopulateLookupsAsync(model, useExisting: true, cancellationToken).ConfigureAwait(false);
        return model;
    }

    private async Task PopulateLookupsAsync(RoomEditViewModel model, bool useExisting, CancellationToken cancellationToken)
    {
        IReadOnlyList<Service> services = await _serviceRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<RoomType> types = await _roomTypeRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<InventoryItem> inventoryItems = await _inventoryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);

        model.AvailableServices = services.Select(service => new ServiceViewModel
        {
            Id = service.Id,
            Name = service.Name,
            Description = service.Description,
            Price = service.Price,
            IsActive = service.IsActive
        }).ToList();
        model.RoomTypes = types;
        model.SelectedServiceIds ??= new List<int>();

        Dictionary<int, int> postedQuantities = new();
        if (useExisting && model.Inventory is not null)
        {
            foreach (RoomInventoryEntryViewModel entry in model.Inventory)
            {
                postedQuantities[entry.InventoryItemId] = entry.Quantity;
            }
        }

        Dictionary<int, int> existingQuantities = new();
        if (useExisting && model.Id > 0)
        {
            IReadOnlyList<RoomInventoryItem> inventory = await _roomRepository.GetInventoryAsync(model.Id, cancellationToken).ConfigureAwait(false);
            foreach (RoomInventoryItem item in inventory)
            {
                existingQuantities[item.InventoryItemId] = item.Quantity;
            }
        }

        model.Inventory = inventoryItems.Select(item =>
        {
            int quantity;
            if (postedQuantities.TryGetValue(item.Id, out int posted))
            {
                quantity = posted;
            }
            else if (existingQuantities.TryGetValue(item.Id, out int existingQuantity))
            {
                quantity = existingQuantity;
            }
            else
            {
                quantity = 0;
            }

            return new RoomInventoryEntryViewModel
            {
                InventoryItemId = item.Id,
                Name = item.Name,
                Description = item.Description,
                Unit = item.Unit,
                Quantity = quantity
            };
        }).ToList();
    }

    private async Task ValidateRoomAsync(RoomEditViewModel model, CancellationToken cancellationToken)
    {
        IReadOnlyList<RoomType> types = await _roomTypeRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (!types.Any(type => type.Id == model.RoomTypeId))
        {
            ModelState.AddModelError(nameof(model.RoomTypeId), "Выбран несуществующий тип номера.");
        }

        IReadOnlyList<Room> rooms = await _roomRepository.GetAllAsync(onlyActive: false, cancellationToken).ConfigureAwait(false);
        string number = (model.Number ?? string.Empty).Trim();
        bool duplicate = rooms.Any(room => room.Id != model.Id && string.Equals(room.Number, number, StringComparison.OrdinalIgnoreCase));
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.Number), "Номер с таким названием уже существует.");
        }
    }

    private async Task SyncServicesAsync(int roomId, IReadOnlyCollection<int> selectedServiceIds, CancellationToken cancellationToken)
    {
        IReadOnlyList<Service> current = await _roomRepository.GetServicesAsync(roomId, cancellationToken).ConfigureAwait(false);
        HashSet<int> currentIds = current.Select(service => service.Id).ToHashSet();
        HashSet<int> selected = selectedServiceIds.ToHashSet();

        foreach (int serviceId in selected)
        {
            if (!currentIds.Contains(serviceId))
            {
                await _roomRepository.AttachServiceAsync(roomId, serviceId, cancellationToken).ConfigureAwait(false);
            }
        }

        foreach (int serviceId in currentIds)
        {
            if (!selected.Contains(serviceId))
            {
                await _roomRepository.DetachServiceAsync(roomId, serviceId, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task SyncInventoryAsync(int roomId, IReadOnlyCollection<RoomInventoryEntryViewModel> entries, CancellationToken cancellationToken)
    {
        IReadOnlyList<InventoryItem> items = await _inventoryRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        Dictionary<int, int> quantities = entries
            .GroupBy(entry => entry.InventoryItemId)
            .ToDictionary(group => group.Key, group => group.Last().Quantity);

        foreach (InventoryItem item in items)
        {
            int quantity = quantities.TryGetValue(item.Id, out int posted) ? posted : 0;
            if (quantity > 0)
            {
                await _inventoryRepository.SetRoomInventoryAsync(roomId, item.Id, quantity, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await _inventoryRepository.RemoveRoomInventoryAsync(roomId, item.Id, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
