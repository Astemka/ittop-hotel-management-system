using System.ComponentModel.DataAnnotations;
using IttopHotel.Data.Models;

namespace IttopHotel.Web.ViewModels;

public sealed class SeasonalPriceEditViewModel
{
    public int Id { get; set; }

    [Display(Name = "Тип номера (все, если не выбрано)")]
    public int? RoomTypeId { get; set; }

    [Required(ErrorMessage = "Укажите дату начала.")]
    [DataType(DataType.Date)]
    [Display(Name = "Начало")]
    public DateOnly StartDate { get; set; }

    [Required(ErrorMessage = "Укажите дату окончания.")]
    [DataType(DataType.Date)]
    [Display(Name = "Окончание")]
    public DateOnly EndDate { get; set; }

    [Range(0.01, 100, ErrorMessage = "Множитель должен быть от 0.01 до 100.")]
    [Display(Name = "Множитель")]
    public decimal Multiplier { get; set; } = 1.00m;

    public IReadOnlyList<RoomType> RoomTypes { get; set; } = Array.Empty<RoomType>();
}
