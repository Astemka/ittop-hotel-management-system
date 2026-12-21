namespace IttopHotel.Data.Models;

public sealed class RoomType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int BaseCapacity { get; set; }
    public decimal BasePrice { get; set; }
}
