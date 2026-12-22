using System.ComponentModel.DataAnnotations;

namespace IttopHotel.Web.ViewModels;

public sealed class ServiceEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите название услуги.")]
    [StringLength(100, ErrorMessage = "Название не должно превышать 100 символов.")]
    [Display(Name = "Название")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Описание не должно превышать 500 символов.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Range(0, 1_000_000, ErrorMessage = "Цена должна быть неотрицательной.")]
    [Display(Name = "Цена")]
    public decimal Price { get; set; }

    [Display(Name = "Активна")]
    public bool IsActive { get; set; } = true;
}
