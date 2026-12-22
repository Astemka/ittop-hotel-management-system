using IttopHotel.Data.Models;

namespace IttopHotel.Web.ViewModels;

public sealed class RoomCatalogViewModel
{
    public IReadOnlyList<RoomListItemViewModel> Rooms { get; set; } = Array.Empty<RoomListItemViewModel>();
    public IReadOnlyList<RoomType> RoomTypes { get; set; } = Array.Empty<RoomType>();
    public string? SelectedType { get; set; }
}
