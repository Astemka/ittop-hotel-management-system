namespace IttopHotel.Web.ViewModels;

public sealed class InventoryItemViewModel
{
    public int InventoryItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int Quantity { get; set; }
}
