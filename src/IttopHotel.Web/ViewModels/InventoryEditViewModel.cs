using System.ComponentModel.DataAnnotations;

namespace IttopHotel.Web.ViewModels;

public sealed class RoomQuantityViewModel
{
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;

    [Range(0, 1000, ErrorMessage = "Количество должно быть от 0 до 1000.")]
    public int Quantity { get; set; }
}

public sealed class InventoryEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите название позиции.")]
    [StringLength(100, ErrorMessage = "Название не должно превышать 100 символов.")]
    [Display(Name = "Название")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Описание не должно превышать 500 символов.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Укажите единицу измерения.")]
    [StringLength(50, ErrorMessage = "Единица измерения не должна превышать 50 символов.")]
    [Display(Name = "Единица измерения")]
    public string Unit { get; set; } = string.Empty;

    [Display(Name = "Количество по номерам")]
    public List<RoomQuantityViewModel> Rooms { get; set; } = new();
}
