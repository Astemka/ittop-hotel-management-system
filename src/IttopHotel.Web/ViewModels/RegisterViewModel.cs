using System.ComponentModel.DataAnnotations;

namespace IttopHotel.Web.ViewModels;

public sealed class RegisterViewModel
{
    [Required(ErrorMessage = "Введите email.")]
    [EmailAddress(ErrorMessage = "Некорректный email.")]
    [StringLength(256, ErrorMessage = "Email не должен превышать 256 символов.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите пароль.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль должен содержать от 6 до 100 символов.")]
    [RegularExpression(@"^(?=.*[A-Za-zА-Яа-я])(?=.*\d).+$", ErrorMessage = "Пароль должен содержать хотя бы одну букву и одну цифру.")]
    [DataType(DataType.Password)]
    [Display(Name = "Пароль")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Подтвердите пароль.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают.")]
    [Display(Name = "Подтверждение пароля")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите ФИО.")]
    [StringLength(200, ErrorMessage = "ФИО не должно превышать 200 символов.")]
    [Display(Name = "ФИО")]
    public string FullName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Некорректный номер телефона.")]
    [StringLength(30, ErrorMessage = "Телефон не должен превышать 30 символов.")]
    [Display(Name = "Телефон")]
    public string? Phone { get; set; }
}
