using System.ComponentModel.DataAnnotations;

namespace shopMVC.Models
{
    public class PasswordRecoveryViewModel
    {
        [Display(Name = "Логін")]
        [Required(ErrorMessage = "Введіть логін.")]
        [StringLength(50, ErrorMessage = "Логін має містити до 50 символів.")]
        public string Login { get; set; } = string.Empty;

        [Display(Name = "Ключове слово")]
        [Required(ErrorMessage = "Введіть ключове слово.")]
        [StringLength(100, ErrorMessage = "Ключове слово має містити до 100 символів.")]
        [DataType(DataType.Password)]
        public string SecretWord { get; set; } = string.Empty;

        [Display(Name = "Новий пароль")]
        [Required(ErrorMessage = "Введіть новий пароль.")]
        [MinLength(6, ErrorMessage = "Пароль має містити щонайменше 6 символів.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Display(Name = "Підтвердження нового пароля")]
        [Required(ErrorMessage = "Повторіть новий пароль.")]
        [Compare(nameof(NewPassword), ErrorMessage = "Паролі не збігаються.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}