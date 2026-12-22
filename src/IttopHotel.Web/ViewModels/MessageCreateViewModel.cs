using System.ComponentModel.DataAnnotations;

namespace IttopHotel.Web.ViewModels;

public sealed class MessageCreateViewModel
{
    [Required(ErrorMessage = "Введите текст сообщения.")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "Сообщение должно содержать от 1 до 2000 символов.")]
    [Display(Name = "Сообщение")]
    public string Text { get; set; } = string.Empty;
}
