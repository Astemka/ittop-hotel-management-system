namespace IttopHotel.Web.ViewModels;

public sealed class SeasonalPriceListItemViewModel
{
    public int Id { get; set; }
    public int? RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = "Все типы";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Multiplier { get; set; }
}
