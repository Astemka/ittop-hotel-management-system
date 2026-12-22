using System.ComponentModel.DataAnnotations;
using IttopHotel.Data.Models;

namespace IttopHotel.Web.ViewModels;

public sealed class RoomInventoryEntryViewModel
{
    public int InventoryItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Unit { get; set; } = string.Empty;

    [Range(0, 1000, ErrorMessage = "Количество должно быть от 0 до 1000.")]
    public int Quantity { get; set; }
}

public sealed class RoomEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите номер комнаты.")]
    [StringLength(10, ErrorMessage = "Номер не должен превышать 10 символов.")]
    [Display(Name = "Номер")]
    public string Number { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Выберите тип номера.")]
    [Display(Name = "Тип номера")]
    public int RoomTypeId { get; set; }

    [Range(0, 200, ErrorMessage = "Этаж должен быть от 0 до 200.")]
    [Display(Name = "Этаж")]
    public int Floor { get; set; }

    [StringLength(1000, ErrorMessage = "Описание не должно превышать 1000 символов.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [StringLength(500, ErrorMessage = "Ссылка на изображение не должна превышать 500 символов.")]
    [Display(Name = "Ссылка на изображение")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Активен")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Услуги")]
    public List<int> SelectedServiceIds { get; set; } = new();

    [Display(Name = "Инвентарь")]
    public List<RoomInventoryEntryViewModel> Inventory { get; set; } = new();

    public IReadOnlyList<ServiceViewModel> AvailableServices { get; set; } = Array.Empty<ServiceViewModel>();
    public IReadOnlyList<RoomType> RoomTypes { get; set; } = Array.Empty<RoomType>();

    public int RoomTypeIdForDisplay { get; set; }
    public string RoomTypeNameForDisplay { get; set; } = string.Empty;
}
