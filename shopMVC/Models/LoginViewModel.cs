using System.ComponentModel.DataAnnotations;

namespace shopMVC.Models
{
    public class LoginViewModel
    {
        [Display(Name = "Логін")]
        [Required(ErrorMessage = "Введіть логін.")]
        [StringLength(50, ErrorMessage = "Логін має містити до 50 символів.")]
        public string Login { get; set; } = string.Empty;

        [Display(Name = "Пароль")]
        [Required(ErrorMessage = "Введіть пароль.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Запам’ятати мене")]
        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }
}