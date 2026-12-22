using System.ComponentModel.DataAnnotations;

namespace IttopHotel.Web.ViewModels;

public sealed class BookingCreateViewModel
{
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Укажите дату заезда.")]
    [DataType(DataType.Date)]
    [Display(Name = "Дата заезда")]
    public DateOnly CheckIn { get; set; }

    [Required(ErrorMessage = "Укажите дату выезда.")]
    [DataType(DataType.Date)]
    [Display(Name = "Дата выезда")]
    public DateOnly CheckOut { get; set; }

    [Range(1, 20, ErrorMessage = "Количество гостей должно быть от 1 до 20.")]
    [Display(Name = "Гостей")]
    public int GuestCount { get; set; } = 1;

    [Display(Name = "Дополнительные услуги")]
    public List<int> SelectedServiceIds { get; set; } = new();

    [Display(Name = "Предварительная стоимость")]
    public decimal EstimatedTotal { get; set; }

    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public decimal BasePrice { get; set; }
    public IReadOnlyList<ServiceViewModel> Services { get; set; } = Array.Empty<ServiceViewModel>();
}
