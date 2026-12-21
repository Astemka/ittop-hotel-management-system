namespace IttopHotel.Data.Models;

public sealed class SeasonalPrice
{
    public int Id { get; set; }
    public int? RoomTypeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Multiplier { get; set; }
}
