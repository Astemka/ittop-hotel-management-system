namespace IttopHotel.Web.ViewModels;

public sealed class RoomDetailsViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string? TypeDescription { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public decimal BasePrice { get; set; }
    public IReadOnlyList<ServiceViewModel> Services { get; set; } = Array.Empty<ServiceViewModel>();
    public IReadOnlyList<InventoryItemViewModel> Inventory { get; set; } = Array.Empty<InventoryItemViewModel>();
    public BookingFormViewModel BookingForm { get; set; } = new();
    public bool CanBook { get; set; }
    public bool IsAuthenticated { get; set; }
}
