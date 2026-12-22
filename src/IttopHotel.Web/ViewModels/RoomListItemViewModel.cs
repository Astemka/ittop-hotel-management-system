namespace IttopHotel.Web.ViewModels;

public sealed class RoomListItemViewModel
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
    public IReadOnlyList<ServiceViewModel> Services { get; set; } = Array.Empty<ServiceViewModel>();
}
