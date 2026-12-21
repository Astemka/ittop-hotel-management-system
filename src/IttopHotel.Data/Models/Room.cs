namespace IttopHotel.Data.Models;

public sealed class Room
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int RoomTypeId { get; set; }
    public int Floor { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; }
}
